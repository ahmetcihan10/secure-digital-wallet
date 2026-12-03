# Test Stratejisi (TESTING)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinde finansal doğruluğu, eşzamanlılık güvenliğini ve dağıtık sistem dayanıklılığını kanıtlamak için uygulanacak test stratejisini özetler.

> **Durum:** Strateji Şablonu — Test projeleri ve somut test komutları ilgili geliştirme fazlarında eklenecektir.

---

## Test Piramidi ve Genel Yaklaşım

Finansal bir uygulamada "çalışıyor gibi görünmesi" yeterli değildir; özellikle aynı anda gelen istekler, ağ kopmaları ve servis kesintileri altında sistemin nasıl davrandığı otomatik testlerle kanıtlanmalıdır.

| Test Türü | Türkçe Karşılığı | Kullanılan Araçlar | Temel Amaç |
| --- | --- | --- | --- |
| **Unit** | Birim Testleri | xUnit, FluentAssertions, NSubstitute | İş kurallarını dış bağımlılık olmadan milisaniyeler içinde doğrulamak |
| **Integration** | Entegrasyon Testleri | **Testcontainers (Test Konteynerleri)**, WebApplicationFactory | Gerçek PostgreSQL ve **RabbitMQ (Mesaj Aracısı)** ile uçtan uca akışı doğrulamak |
| **Concurrency** | Eşzamanlılık Testleri | Paralel `Task.WhenAll`, Gerçek PostgreSQL | Çift harcama ve **Deadlock (Kilitlenme)** engellemesini kanıtlamak |
| **Outbox** | Giden Kutusu Testleri | Testcontainers (PostgreSQL + RabbitMQ) | Veritabanı işlemi ile olay yayını arasındaki atomikliği doğrulamak |
| **RabbitMQ DLQ** | Ölü Mektup Kuyruğu Testleri | Testcontainers (RabbitMQ + PostgreSQL) | Yeniden deneme, tekil tüketim ve hatalı mesaj izolasyonunu doğrulamak |
| **Fraud** | Dolandırıcılık Testleri | Mock / Test HTTP Sunucusu, Polly, pytest | Risk reddi, **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)** doğrulamak |

---

## 1. Unit (Birim) Testleri

`Domain` ve `Application` katmanlarındaki saf iş kurallarını veritabanına veya ağa bağlanmadan test eder.

- **Örnek Senaryolar:**
  - Sıfır veya negatif tutarla transfer oluşturulamaması.
  - Farklı para birimlerine sahip iki cüzdan arasında transferin reddedilmesi.
  - Bir cüzdanın kendisine para transfer etmesinin engellenmesi.
  - **Double-Entry Ledger (Çift Kayıtlı Muhasebe Defteri)** kurallarında toplam borç ve alacak tutarının her zaman eşit olması.

## 2. Integration (Entegrasyon — Testcontainers) Testleri

Sahte bellek içi veritabanı (InMemory DB) yerine **Testcontainers** ile gerçek PostgreSQL ve RabbitMQ konteynerleri ayağa kaldırılır. Böylece PostgreSQL'e özgü `CHECK` kısıtları ve satır kilitleme sorguları birebir üretim ortamındaki gibi test edilir.

- **Örnek Senaryolar:**
  - Kullanıcı kaydı, giriş (**JWT — Dijital Kimlik Kartı**) ve cüzdan oluşturma akışının uçtan uca çalışması.
  - Normal bir kullanıcı cüzdanında `balance < 0` yapmaya çalışan bir sorgunun `CHECK (is_system_wallet = true OR balance >= 0)` kısıtıyla reddedilmesi.
  - Aynı `Idempotency-Key` (**Idempotency — Aynı İsteğin Tekrarlanmasına Karşı Koruma**) ile tekrarlanan bir transfer isteğinin ikinci kez para çekmeden ilk yanıtı döndürmesi.

## 3. Concurrency (Eşzamanlılık — Çift Harcama ve Kilitlenme) Testleri

Finansal sistemlerdeki en tehlikeli iki hatayı özel olarak hedefleyen gerçek paralel yük testleridir:

- **Çift Harcama (Double-Spend) Senaryosu:**
  - 100 TL bakiyeli bir cüzdandan aynı milisaniyede 10 adet 100 TL'lik paralel çekim/transfer isteği gönderilir.
  - **Beklenen Sonuç:** Yalnızca **1** istek başarılı olur, diğer **9** istek yetersiz bakiye ile reddedilir ve son bakiye tam olarak `0.00` kalır.
- **Kilitlenme (Deadlock) Senaryosu:**
  - A cüzdanından B cüzdanına ve aynı anda B cüzdanından A cüzdanına onlarca paralel transfer gönderilir.
  - **Beklenen Sonuç:** **Pessimistic Locking (Kötümser Kilitleme)** sırasında cüzdanlar deterministik olarak `ORDER BY id ASC` sırasıyla kilitlendiği için **sıfır Deadlock** oluşur ve tüm geçerli transferler toplam para miktarını koruyarak tamamlanır.

## 4. Outbox (Giden Kutusu) Testleri

**Outbox Pattern (Giden Kutusu Deseni)** akışının veri kaybı yaşatmadığını kanıtlar.

- **Örnek Senaryolar:**
  - Finansal işlem başarısız olup geri alındığında (`ROLLBACK`), `outbox_messages` tablosunda sahipsiz olay kaydı kalmaması.
  - İşlem başarılı olduğunda hem `ledger_entries` hem de `outbox_messages` kayıtlarının aynı **ACID (Veritabanı Güvenilirlik İlkeleri)** işleminde yazılması.
  - Birden fazla arka plan işçisi aynı anda çalıştığında `FOR UPDATE SKIP LOCKED` sayesinde aynı mesajın çakışmadan işlenip kuyruğa gönderilmesi.

## 5. RabbitMQ DLQ (Ölü Mektup Kuyruğu) ve Tekil Tüketim Testleri

Mesajlaşma katmanının hatalı veya tekrarlı mesajlar karşısındaki direncini doğrular.

- **Örnek Senaryolar:**
  - Aynı `message_id` değerine sahip bir mesaj aynı tüketiciye iki kez teslim edildiğinde, `processed_messages` tablosundaki **Composite PK (Birleşik Birincil Anahtar: `message_id, consumer_name`)** sayesinde ikinci teslimatın güvenle atlanması.
  - Geçici hata veren bir mesajın belirlenen sayıda yeniden denenmesi.
  - Kalıcı olarak bozuk bir mesajın yeniden deneme limitini aştıktan sonra **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** içine aktarılması ve ana kuyruğu tıkamaması.

## 6. Fraud (Dolandırıcılık Tespiti) Testleri

Hem Python FastAPI **ML (Makine Öğrenmesi)** servisinin kendi doğruluğunu hem de .NET API ile kurduğu dayanıklı iletişimi test eder.

- **Örnek Senaryolar:**
  - Olağan tutar ve davranışta ML servisinin düşük risk skoru döndürüp işleme izin vermesi (`ALLOW`) ve `fraud_logs` kaydı oluşturulması.
  - Yüksek riskli bir işlemin veritabanı kilidi hiç açılmadan engellenmesi (`BLOCK`) ve bakiyenin değişmemesi.
  - ML servisi kapatıldığında veya zaman aşımına uğradığında Polly **Circuit Breaker** mekanizmasının devreyi açması, **Fallback** politikasının devreye girmesi ve kararın `is_fallback = true` olarak `fraud_logs` tablosuna işlenmesi.

---

## Test Çalıştırma Şablonu (İleride Doldurulacak)

```bash
# .NET birim ve entegrasyon testleri (planlanan)
dotnet test

# Python ML servisi birim testleri (planlanan)
pytest ml-service/tests
```
