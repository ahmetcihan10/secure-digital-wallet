# Veritabanı Tasarımı (DATABASE)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinde **EF Core 10 (Entity Framework Core — Nesne-İlişkisel Eşleme Çatısı)** ve **PostgreSQL 16** üzerinde oluşturulan gerçek veritabanı şemasını, kolon tiplerini, kısıtlamaları, indeksleri ve başlangıç verilerini sade Türkçe ile açıklar.

Tüm finansal işlemler **ACID (Atomiklik, Tutarlılık, İzolasyon ve Kalıcılık — Veritabanı Güvenilirlik İlkeleri)** güvencesi altında yürütülür. Tüm tablo ve kolon adları `snake_case` (küçük harf ve alt çizgi) standardına uyar:

- **Birincil Anahtarlar (PK — Primary Key):** Tüm tablolarda `UUID` (`Guid`).
- **Parasal Değerler:** Kayan noktalı yuvarlama hatasını önlemek için `NUMERIC(18,4)` (en fazla 4 ondalık basamak).
- **Risk Skorları:** `0.0000`–`1.0000` aralığı için `NUMERIC(5,4)`.
- **Tarih ve Saatler:** Her zaman UTC (Eşgüdümlü Evrensel Zaman) olarak `TIMESTAMPTZ` (`timestamp with time zone`).
- **Enum (Sabit Değer Listesi) Alanları:** Okunabilirlik için `VARCHAR(32)` metin formatında saklanır.
- **Migration (Şema Göçü) Geçmişi:** EF Core tarafından `__ef_migrations_history` tablosunda tutulur.

---

## Tablo Özeti

| Tablo Adı | Türkçe Karşılığı | Temel Görevi | Durum |
| --- | --- | --- | --- |
| `users` | Kullanıcılar | Sistem kullanıcılarının hesap, rol ve yenileme belirteci bilgilerini saklar. | Aktif (`InitialCreate`) |
| `wallets` | Cüzdanlar | Kullanıcı cüzdanlarını, bakiyelerini ve sistem takas cüzdanını tutar. | Aktif (`InitialCreate`) |
| `transactions` | Finansal İşlemler | Para yatırma, çekme ve transfer işlemlerinin üst kaydını tutar. | Aktif (`InitialCreate`) |
| `ledger_entries` | Muhasebe Defteri Kayıtları | Her işlemin borç/alacak satırlarını sonradan değiştirilemez biçimde saklar. | Aktif (`InitialCreate`) |
| `idempotency_records` | Tekrarlı İstek Kayıtları | Aynı isteğin birden fazla kez işlenmesini engeller ve ilk yanıtı saklar. | Aktif (`InitialCreate`) |
| `outbox_messages` | Giden Kutusu Mesajları | Mesaj kuyruğuna güvenle gönderilecek olayları bekletir. | Aktif (`InitialCreate`) |
| `fraud_logs` | Dolandırıcılık Denetim Kayıtları | Her işlem için makine öğrenmesi risk skorunu, kararını ve yedek plan durumunu kaydeder. | Aktif (`InitialCreate`) |
| `processed_messages` | İşlenmiş Mesajlar | Mesaj tüketicilerinin aynı olayı ikinci kez işlemesini önler. | Planlı (Week 08) |

---

## Detaylı Şema Açıklamaları

### 1. `users` (Kullanıcılar)

Sisteme kayıtlı kullanıcıların ve yöneticilerin kimlik bilgilerini tutar.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_users`) |
| `email` | `VARCHAR(256)` | `NOT NULL`, **UNIQUE (Benzersiz)** indeks (`ux_users_email`), küçük harfe normalize edilir |
| `password_hash` | `VARCHAR(512)` | `NOT NULL`, asla düz metin saklanmaz |
| `full_name` | `VARCHAR(200)` | `NOT NULL` |
| `role` | `VARCHAR(32)` | `NOT NULL` (`User`, `Admin`) |
| `is_active` | `BOOLEAN` | `NOT NULL` |
| `refresh_token` | `VARCHAR(512)` | Nullable (Boş bırakılabilir) |
| `refresh_token_expires_at` | `TIMESTAMPTZ` | Nullable, UTC |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |
| `updated_at` | `TIMESTAMPTZ` | Nullable, UTC |

---

### 2. `wallets` (Cüzdanlar)

Kullanıcıların parasını tutan hesapları ve sistem genelindeki para giriş/çıkışını dengeleyen **System Settlement Wallet (Sistem Takas Cüzdanı)** kaydını barındırır.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_wallets`) |
| `user_id` | `UUID` | `NOT NULL`, **FK (Foreign Key — Yabancı Anahtar)** → `users(id)` (`ON DELETE RESTRICT`) |
| `wallet_number` | `VARCHAR(32)` | `NOT NULL`, UNIQUE indeks (`ux_wallets_wallet_number`) |
| `currency_code` | `VARCHAR(3)` | `NOT NULL`, ISO-4217 kodu (`TRY`, `USD`, `EUR`) |
| `balance` | `NUMERIC(18,4)` | `NOT NULL` |
| `status` | `VARCHAR(32)` | `NOT NULL` (`Active`, `Frozen`, `Closed`) |
| `is_system_wallet` | `BOOLEAN` | `NOT NULL`, varsayılan `false` |
| `xmin` | `xid` (sistem kolonu) | PostgreSQL **Optimistic Concurrency Token (İyimser Eşzamanlılık Belirteci)** — EF Core `RowVersion` alanına eşlenir |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |
| `updated_at` | `TIMESTAMPTZ` | Nullable, UTC |

- **Kritik Bütünlük Kısıtı (`ck_wallets_balance_non_negative`):**
  ```sql
  CHECK (is_system_wallet = true OR balance >= 0)
  ```
- **Neden Bu Kural Var?** Normal kullanıcı cüzdanlarının bakiyesi uygulama hatası olsa bile veritabanı düzeyinde asla sıfırın altına düşemez. Öte yandan dış dünyadan sisteme para yatırıldığında, **Double-Entry Ledger (Çift Kayıtlı Muhasebe Defteri)** dengesini sağlamak için karşılık tutar sistem takas cüzdanından düşülür; bu nedenle yalnızca `is_system_wallet = true` olan cüzdan negatif bakiye taşıyabilir.
- **Eşzamanlılık Koruması (`xmin`):** Aynı cüzdan satırı iki eşzamanlı işlem tarafından güncellenmek istendiğinde PostgreSQL `xmin` değeri uyuşmaz; `ApplicationDbContext` bu durumu `ConcurrencyException` (HTTP `409 Conflict`) olarak üst katmana iletir.

---

### 3. `transactions` (Finansal İşlemler)

Her para yatırma (`Deposit`), para çekme (`Withdraw`) veya transfer (`Transfer`) eyleminin özet kaydıdır.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_transactions`) |
| `idempotency_key` | `UUID` | `NOT NULL`, UNIQUE indeks (`ux_transactions_idempotency_key`) |
| `source_wallet_id` | `UUID` | Nullable, FK → `wallets(id)` (`ON DELETE RESTRICT`) |
| `target_wallet_id` | `UUID` | Nullable, FK → `wallets(id)` (`ON DELETE RESTRICT`) |
| `amount` | `NUMERIC(18,4)` | `NOT NULL`, `> 0` |
| `currency_code` | `VARCHAR(3)` | `NOT NULL` (`TRY`, `USD`, `EUR`) |
| `type` | `VARCHAR(32)` | `NOT NULL` (`Deposit`, `Withdraw`, `Transfer`) |
| `status` | `VARCHAR(32)` | `NOT NULL` (`Pending`, `Completed`, `Failed`, `Rejected`, `PendingReview`) |
| `description` | `VARCHAR(500)` | Nullable |
| `fraud_score` | `NUMERIC(5,4)` | Nullable (`0.0000` – `1.0000`) |
| `correlation_id` | `VARCHAR(64)` | `NOT NULL`, **Correlation ID (İlişkilendirme Kimliği)** |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |
| `updated_at` | `TIMESTAMPTZ` | Nullable, UTC |

---

### 4. `ledger_entries` (Muhasebe Defteri Kayıtları — Değiştirilemez)

Sistemdeki her kuruşun hareketini kanıtlayan **Immutable (Sonradan Değiştirilemeyen)** muhasebe satırlarıdır. Domain sınıfı `BaseEntity` sınıfından türemez ve `updated_at` kolonu içermez.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_ledger_entries`) |
| `transaction_id` | `UUID` | `NOT NULL`, FK → `transactions(id)` (`ON DELETE RESTRICT`) |
| `wallet_id` | `UUID` | `NOT NULL`, FK → `wallets(id)` (`ON DELETE RESTRICT`) |
| `entry_type` | `VARCHAR(32)` | `NOT NULL` (`Debit` — Borç / Çıkış, `Credit` — Alacak / Giriş) |
| `amount` | `NUMERIC(18,4)` | `NOT NULL`, `> 0` |
| `balance_after` | `NUMERIC(18,4)` | `NOT NULL` (işlem sonrası cüzdan bakiyesi) |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |

- **Değiştirilemezlik Kuralı:** Bu tabloda asla `UPDATE` veya `DELETE` yapılmaz. Her finansal işlem için toplam `Debit` tutarı toplam `Credit` tutarına eşit olmalıdır. Hatalı bir işlem düzeltilmek istenirse eski satır silinmez, yeni bir ters kayıt (reversal) eklenir.

---

### 5. `idempotency_records` (Tekrarlı İstek Kayıtları)

**Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** mekanizmasının veri deposudur.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `key` | `UUID` | **PK** (`pk_idempotency_records`) — istemcinin gönderdiği anahtar |
| `user_id` | `UUID` | `NOT NULL`, FK → `users(id)` (`ON DELETE RESTRICT`) |
| `request_hash` | `VARCHAR(64)` | `NOT NULL`, istek gövdesinin özeti |
| `status` | `VARCHAR(32)` | `NOT NULL` (`InProgress`, `Completed`, `Failed`) |
| `response_status_code` | `INTEGER` | Nullable, ilk dönen HTTP durum kodu |
| `response_body` | `TEXT` | Nullable (gövdesiz HTTP yanıtlarını da desteklemek için `TEXT`) |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |
| `expires_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |

---

### 6. `outbox_messages` (Giden Kutusu Mesajları)

**Outbox Pattern (Giden Kutusu Deseni)** kapsamında, **RabbitMQ (Mesaj Aracısı)** sistemine aktarılacak olayların geçici ama güvenli bekleme tablosudur.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_outbox_messages`) |
| `type` | `VARCHAR(256)` | `NOT NULL`, olay türü adı |
| `payload` | `JSONB` | `NOT NULL`, **JSONB (İkili Yapısal Metin Formatı)** olay verisi |
| `correlation_id` | `VARCHAR(64)` | `NOT NULL` |
| `occurred_on` | `TIMESTAMPTZ` | `NOT NULL`, UTC |
| `processed_on` | `TIMESTAMPTZ` | Nullable, UTC (henüz gönderilmediyse `NULL`) |
| `retry_count` | `INTEGER` | `NOT NULL` |
| `next_retry_at` | `TIMESTAMPTZ` | Nullable, UTC |
| `error` | `TEXT` | Nullable, son hata açıklaması |

- **Partial Index (Kısmi İndeks):** Arka plan işçisinin yalnızca işlenmemiş mesajları hızlı taraması için `ix_outbox_messages_unprocessed` indeksi `WHERE processed_on IS NULL` filtresiyle tanımlıdır.

---

### 7. `fraud_logs` (Dolandırıcılık Denetim Kayıtları)

**Fraud Detection (Dolandırıcılık Tespiti)** değerlendirmelerinin şeffaf denetim geçmişini tutar.

| Kolon | Tip | Kısıtlar / Notlar |
| --- | --- | --- |
| `id` | `UUID` | **PK** (`pk_fraud_logs`) |
| `transaction_id` | `UUID` | `NOT NULL`, FK → `transactions(id)` (`ON DELETE RESTRICT`) |
| `risk_score` | `NUMERIC(5,4)` | `NOT NULL` (`0.0000` – `1.0000`) |
| `decision` | `VARCHAR(32)` | `NOT NULL` (`Approve`, `Review`, `Reject`) |
| `model_version` | `VARCHAR(64)` | `NOT NULL` |
| `features_snapshot` | `JSONB` | `NOT NULL`, değerlendirme anındaki öznitelik anlık görüntüsü |
| `is_fallback` | `BOOLEAN` | `NOT NULL`, **Fallback (Yedek Plan)** kullanıldı mı? |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, UTC |

---

### 8. `processed_messages` (İşlenmiş Mesajlar — Planlı, Week 08)

RabbitMQ ağ doğası gereği bir mesajı nadiren iki kez teslim edebilir (**At-Least-Once Delivery — En Az Bir Kez Teslimat**). Week 08'de eklenecek bu tablo, **Composite PK (Birleşik Birincil Anahtar): `(message_id, consumer_name)`** ile her tüketicinin aynı mesajı yalnızca bir kez işlemesini garanti edecektir.

---

## İndeks ve Yabancı Anahtar (Foreign Key) Özeti

### İndeksler

| Tablo | İndeks Adı | Kolon(lar) | Tür / Filtre |
| --- | --- | --- | --- |
| `users` | `ux_users_email` | `email` | UNIQUE |
| `wallets` | `ux_wallets_wallet_number` | `wallet_number` | UNIQUE |
| `wallets` | `ix_wallets_user_id` | `user_id` | B-Tree |
| `transactions` | `ux_transactions_idempotency_key` | `idempotency_key` | UNIQUE |
| `transactions` | `ix_transactions_correlation_id` | `correlation_id` | B-Tree |
| `transactions` | `ix_transactions_source_wallet_id` | `source_wallet_id` | B-Tree |
| `transactions` | `ix_transactions_target_wallet_id` | `target_wallet_id` | B-Tree |
| `ledger_entries` | `ix_ledger_entries_wallet_id_created_at` | `(wallet_id, created_at)` | Composite (Bileşik) B-Tree |
| `ledger_entries` | `ix_ledger_entries_transaction_id` | `transaction_id` | B-Tree |
| `idempotency_records` | `ix_idempotency_records_expires_at` | `expires_at` | B-Tree |
| `idempotency_records` | `ix_idempotency_records_user_id` | `user_id` | B-Tree |
| `outbox_messages` | `ix_outbox_messages_unprocessed` | `processed_on` | **Partial Index** (`WHERE processed_on IS NULL`) |
| `fraud_logs` | `ix_fraud_logs_transaction_id` | `transaction_id` | B-Tree |

### Yabancı Anahtarlar (Tamamı `ON DELETE RESTRICT`)

Finansal kayıtların kazara zincirleme silinmesini önlemek için tüm ilişkilerde `ON DELETE RESTRICT` uygulanır:

- `fk_wallets_users_user_id`: `wallets.user_id` → `users.id`
- `fk_transactions_wallets_source_wallet_id`: `transactions.source_wallet_id` → `wallets.id`
- `fk_transactions_wallets_target_wallet_id`: `transactions.target_wallet_id` → `wallets.id`
- `fk_ledger_entries_transactions_transaction_id`: `ledger_entries.transaction_id` → `transactions.id`
- `fk_ledger_entries_wallets_wallet_id`: `ledger_entries.wallet_id` → `wallets.id`
- `fk_idempotency_records_users_user_id`: `idempotency_records.user_id` → `users.id`
- `fk_fraud_logs_transactions_transaction_id`: `fraud_logs.transaction_id` → `transactions.id`

---

## Seed (Başlangıç) Verileri

`DatabaseSeeder` sınıfı yalnızca `Development` (Geliştirme) ortamında uygulama başlangıcında çalışır ve **Idempotent (Tekrar Çalıştırıldığında Aynı Sonucu Veren)** olarak tasarlanmıştır; mevcut kayıtları yeniden eklemez:

| Kayıt | Tablo | Sabit `UUID` | Temel Değerler |
| --- | --- | --- | --- |
| Varsayılan Yönetici | `users` | `00000000-0000-0000-0000-00000000a001` | `email = admin@digitalwallet.dev`, `role = Admin`, `PBKDF2-SHA256` (600.000 iterasyon) parola özeti |
| Sistem Takas Cüzdanı | `wallets` | `00000000-0000-0000-0000-00000000b001` | `wallet_number = SYS-SETTLEMENT-TRY`, `currency_code = TRY`, `is_system_wallet = true`, `user_id = ...a001` |

---

## Temel İlişki Özeti

```text
users (1) --------< (N) wallets (1) --------< (N) ledger_entries
  |                                                  ^
  |                                                  | (N)
  +----< (N) idempotency_records                transactions (1)
                                                     |
                                                     +----< (0..N) fraud_logs
```

- `outbox_messages` tablosu domain olaylarının RabbitMQ kuyruğuna güvenilir aktarımını destekler; Week 08'de eklenecek `processed_messages` tablosu tüketici tarafındaki tekil işlemeyi tamamlar.
