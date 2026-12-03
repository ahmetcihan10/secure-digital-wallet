# Veritabanı Tasarımı (DATABASE)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinde kullanılan PostgreSQL tablolarını, aralarındaki ilişkileri ve finansal veriyi koruyan temel veritabanı kurallarını sade Türkçe ile özetler.

Tüm finansal işlemler **ACID (Atomiklik, Tutarlılık, İzolasyon ve Kalıcılık — Veritabanı Güvenilirlik İlkeleri)** güvencesi altında yürütülür ve tutarlar kayan noktalı yuvarlama hatasını önlemek için yüksek hassasiyetli `DECIMAL / NUMERIC` tipinde saklanır.

---

## Tablo Özeti

| Tablo Adı | Türkçe Karşılığı | Temel Görevi |
| --- | --- | --- |
| `users` | Kullanıcılar | Sistem kullanıcılarının hesap ve kimlik bilgilerini saklar. |
| `wallets` | Cüzdanlar | Kullanıcı cüzdanlarını, bakiyelerini ve sistem takas cüzdanını tutar. |
| `transactions` | Finansal İşlemler | Para yatırma, çekme ve transfer işlemlerinin üst kaydını tutar. |
| `ledger_entries` | Muhasebe Defteri Kayıtları | Her işlemin borç/alacak satırlarını sonradan değiştirilemez biçimde saklar. |
| `idempotency_records` | Tekrarlı İstek Kayıtları | Aynı isteğin birden fazla kez işlenmesini engeller ve ilk yanıtı saklar. |
| `outbox_messages` | Giden Kutusu Mesajları | Mesaj kuyruğuna güvenle gönderilecek olayları bekletir. |
| `processed_messages` | İşlenmiş Mesajlar | Mesaj tüketicilerinin aynı olayı ikinci kez işlemesini önler. |
| `fraud_logs` | Dolandırıcılık Denetim Kayıtları | Her işlem için ML risk skorunu, kararını ve yedek plan durumunu kaydeder. |

---

## Detaylı Şema Açıklamaları

### 1. `users` (Kullanıcılar)

Sisteme kayıtlı gerçek kullanıcıların temel bilgilerini tutar.

- **Temel Alanlar:** `id` (**PK — Primary Key / Birincil Anahtar**), `email` (benzersiz), `password_hash` (şifrelenmiş parola özeti), `full_name`, `is_active`, `created_at`, `updated_at`.
- **Kural:** Parolalar asla düz metin olarak saklanmaz; güçlü bir özetleme algoritmasıyla korunur.

### 2. `wallets` (Cüzdanlar)

Kullanıcıların parasını tutan hesapları ve sistem genelindeki para giriş/çıkışını dengeleyen **System Settlement Wallet (Sistem Takas Cüzdanı)** kaydını barındırır.

- **Temel Alanlar:** `id` (PK), `user_id` (**FK — Foreign Key / Yabancı Anahtar**, sistem cüzdanı için boş olabilir), `currency` (para birimi, örn. `TRY`), `balance` (güncel bakiye), `is_system_wallet` (sistem takas cüzdanı mı?), `status`, `created_at`, `updated_at`.
- **Kritik Bütünlük Kısıtı:**
  ```sql
  CHECK (is_system_wallet = true OR balance >= 0)
  ```
- **Neden Bu Kural Var?** Normal kullanıcı cüzdanlarının bakiyesi uygulama hatası olsa bile veritabanı düzeyinde asla sıfırın altına düşemez. Öte yandan dış dünyadan sisteme para yatırıldığında (örneğin banka havalesiyle cüzdana +100 TL eklendiğinde), **Double-Entry Ledger (Çift Kayıtlı Muhasebe Defteri)** dengesini sağlamak için karşılık tutar sistem takas cüzdanından düşülür; bu nedenle yalnızca `is_system_wallet = true` olan cüzdan negatif bakiye taşıyabilir.

### 3. `transactions` (Finansal İşlemler)

Her para yatırma (`Deposit`), para çekme (`Withdraw`) veya transfer (`Transfer`) eyleminin özet kaydıdır.

- **Temel Alanlar:** `id` (PK), `reference_code` (benzersiz işlem numarası), `type` (işlem türü), `source_wallet_id` (kaynak cüzdan), `target_wallet_id` (hedef cüzdan), `amount` (tutar, `> 0`), `currency`, `status` (durum: beklemede, tamamlandı, reddedildi), `description`, `correlation_id`, `created_at`.

### 4. `ledger_entries` (Muhasebe Defteri Kayıtları — Değiştirilemez)

Sistemdeki her kuruşun hareketini kanıtlayan **Immutable (Sonradan Değiştirilemeyen)** muhasebe satırlarıdır.

- **Temel Alanlar:** `id` (PK), `transaction_id` (FK -> `transactions`), `wallet_id` (FK -> `wallets`), `entry_type` (`DEBIT` — Borç / Çıkış veya `CREDIT` — Alacak / Giriş), `amount` (`> 0`), `balance_after` (işlem sonrası cüzdan bakiyesi), `created_at`.
- **Değiştirilemezlik Kuralı:** Bu tabloda asla `UPDATE` veya `DELETE` yapılmaz. Her finansal işlem için toplam `DEBIT` tutarı toplam `CREDIT` tutarına eşit olmalıdır. Hatalı bir işlem düzeltilmek istenirse eski satır silinmez, yeni bir ters kayıt (reversal) eklenir.

### 5. `idempotency_records` (Tekrarlı İstek Kayıtları)

**Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** mekanizmasının veri deposudur.

- **Temel Alanlar:** `id` (PK), `idempotency_key` (istemcinin gönderdiği benzersiz anahtar), `user_id` (isteği yapan kullanıcı), `request_hash` (istek gövdesinin özeti), `status_code` (ilk dönen HTTP durum kodu), `response_body` (ilk dönen yanıt), `created_at`, `expires_at`.
- **Kural:** Aynı kullanıcı aynı `idempotency_key` ile isteği tekrarlarsa işlem yeniden yürütülmez; daha önce saklanan yanıt doğrudan geri döndürülür. Aynı anahtar farklı bir içerikle (`request_hash` uyuşmazlığı) gönderilirse çakışma hatası verilir.

### 6. `outbox_messages` (Giden Kutusu Mesajları)

**Outbox Pattern (Giden Kutusu Deseni)** kapsamında, **RabbitMQ (Mesaj Aracısı)** sistemine aktarılacak olayların geçici ama güvenli bekleme tablosudur.

- **Temel Alanlar:** `id` (PK — mesaj kimliği), `event_type` (olay türü, örn. `TransferCompleted`), `payload` (**JSONB — Yapısal Metin Formatı** mesaj içeriği), `correlation_id`, `occurred_at` (oluşma zamanı), `processed_at` (kuyruğa gönderilme zamanı, gönderilmediyse `NULL`), `retry_count`, `last_error`.
- **Çalışma Şekli:** Arka plan işçisi gönderilmemiş kayıtları `FOR UPDATE SKIP LOCKED` sorgusuyla okuyarak birden fazla işçi çalışsa bile aynı mesajın çakışmadan yayınlanmasını sağlar.

### 7. `processed_messages` (İşlenmiş Mesajlar)

RabbitMQ ağ doğası gereği bir mesajı nadiren iki kez teslim edebilir (**At-Least-Once Delivery — En Az Bir Kez Teslimat**). Bu tablo, her tüketicinin aynı mesajı yalnızca bir kez işlemesini sağlar.

- **Temel Alanlar:** `message_id` (olayın benzersiz kimliği), `consumer_name` (tüketici servis adı), `processed_at` (işlenme zamanı).
- **Kritik Anahtar Kuralı:** **Composite PK (Birleşik Birincil Anahtar): `(message_id, consumer_name)`**.
- **Neden Birleşik Anahtar?** Aynı olay hem "Bildirim Tüketicisi" hem de "Denetim Tüketicisi" tarafından ayrı ayrı işlenebilir; ancak aynı tüketici aynı `message_id` değerini ikinci kez kaydetmeye kalktığında veritabanı anahtar çakışmasıyla bunu anında engeller.

### 8. `fraud_logs` (Dolandırıcılık Denetim Kayıtları)

**Fraud Detection (Dolandırıcılık Tespiti)** değerlendirmelerinin şeffaf denetim geçmişini tutar.

- **Temel Alanlar:** `id` (PK), `transaction_id` (FK -> `transactions`, reddedilen işlemler için boş olabilir), `user_id`, `risk_score` (0.00 – 1.00 arası risk puanı), `decision` (`ALLOW` — İzin Ver, `BLOCK` — Engelle, `FALLBACK_ALLOW` / `FALLBACK_REVIEW` — Yedek Plan Kararı), `is_fallback` (**Fallback — Yedek Plan** kullanıldı mı?), `model_version`, `latency_ms` (yanıt süresi), `correlation_id`, `created_at`.

---

## Temel İlişki Özeti

```text
users (1) --------< (N) wallets (1) --------< (N) ledger_entries
                                                      ^
                                                      | (N)
                                                 transactions (1)
                                                      |
                                                      +----< (0..N) fraud_logs
```

- `idempotency_records`, `outbox_messages` ve `processed_messages` tabloları sistemin tekrarlı istek koruması ve güvenilir dağıtık mesajlaşma omurgasını destekler.
