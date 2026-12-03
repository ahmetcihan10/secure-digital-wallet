# Sistem Mimarisi (ARCHITECTURE)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinin hem kod içi katman yapısını hem de servisler arası dağıtık çalışma akışını sade bir dille açıklar.

## 1. Clean Architecture (Temiz Mimari) Katmanları

Projenin arka uç tarafı (.NET 10), iş kurallarını veritabanı veya mesaj kuyruğu gibi teknik detaylardan korumak için **Clean Architecture (Temiz Mimari)** yaklaşımıyla 5 ana parçaya ayrılır:

| Katman | Türkçe Rolü | Sorumlulukları |
| --- | --- | --- |
| **Domain** | Çekirdek İş Kuralları Katmanı | Varlıklar (**Entity** — örn. `Wallet`, `Transaction`, `LedgerEntry`), değer nesneleri (**Value Object** — örn. `Money`), temel iş kuralları ve alan hataları. |
| **Application** | Uygulama / Senaryo Katmanı | Kullanım senaryoları (para yatırma, çekme, transfer), giriş doğrulama kuralları, **DTO (Data Transfer Object — Veri Taşıma Nesnesi)** tanımları ve dış dünya için soyut **Interface (Arayüz)** sözleşmeleri. |
| **Infrastructure** | Altyapı Katmanı | PostgreSQL (EF Core 10), **RabbitMQ (Mesaj Aracısı)** bağlantısı, **Outbox Pattern (Giden Kutusu Deseni)** arka plan işçisi, Python **ML (Makine Öğrenmesi)** HTTP istemcisi ve **Polly** dayanıklılık politikalarının somut uygulamaları. |
| **API** | Sunum / Giriş Kapısı Katmanı | **HTTP (Web İletişim Protokolü)** uç noktaları (**Endpoint**), **JWT (JSON Web Token — Dijital Kimlik Kartı)** doğrulaması, **Correlation ID (İlişkilendirme Kimliği)** ekleme ve küresel hata yakalama **Middleware (Ara Yazılım)** bileşenleri. |
| **Tests** | Test Katmanı | Birim, entegrasyon, eşzamanlılık, Outbox, mesaj kuyruğu ve dolandırıcılık senaryolarını doğrulayan tüm otomatik test projeleri. |

## 2. Bağımlılık Yönü (Dependency Rule — Bağımlılık Kuralı)

Temiz Mimari'nin en kritik kuralı şudur: **Bağımlılıklar her zaman dıştan içe doğru akar.**

```text
+-------------------------------------------------------+
|                   Tests (Testler)                     |
+-------------------------------------------------------+
            |                |                 |
            v                v                 v
+-------------------+   +-------------------+   +-------------------+
|   API (Sunum)     |-->|   Application     |-->|     Domain        |
+-------------------+   | (Kullanım Akışı)  |   | (İş Kuralları)    |
          |             +-------------------+   |                   |
          v                      ^              |  SIFIR DIŞ        |
+-------------------+            |              |  BAĞIMLILIK       |
|  Infrastructure   |------------+              +-------------------+
|    (Altyapı)      |
+-------------------+
```

### Neden `Domain` Katmanında Sıfır Dış Bağımlılık Vardır?

- `Domain` projesi ne Entity Framework Core, ne PostgreSQL sürücüsü, ne RabbitMQ, ne de ASP.NET Core paketlerini bilir.
- Böylece ileride veritabanı veya mesajlaşma teknolojisi değişse bile cüzdanın temel finansal kuralları ("bakiye negatif olamaz", "her transferin borç ve alacak kaydı eşittir" vb.) hiç etkilenmeden korunur ve çok hızlı test edilir.

## 3. Dağıtık Sistem Akışı (Distributed System Flow)

Bir kullanıcı web arayüzünden para transferi başlattığında, isteğin sistem içindeki yolculuğu şu şekildedir:

```text
[React + TypeScript]
         |
         | 1. HTTPS İsteği (JWT + Idempotency-Key + X-Correlation-Id)
         v
   [.NET 10 API]  -----------------------------------------------+
      |     |                                                    |
      |     | 2. Senkron Risk Kontrolü (DB işlemi açılmadan önce)|
      |     v                                                    |
      |  [Python FastAPI ML Servisi]                             |
      |  (Circuit Breaker + Fallback korumalı)                   |
      |                                                          |
      | 3. Tek ACID Veritabanı İşlemi                            | 6. Yapısal Loglar
      |    (Pessimistic Locking + Ledger + Outbox + Fraud Log)   |    (Correlation ID ile)
      v                                                          |
[PostgreSQL + Outbox Tablosu]                                    |
      |                                                          |
      | 4. Arka Plan İşçisi (FOR UPDATE SKIP LOCKED)             |
      v                                                          |
  [RabbitMQ]  -------------------------------------------------->+
      |       (Bildirim, denetim, DLQ yönetimi)                  |
      v                                                          v
[Tüketici Servisler]                                           [Seq]
(processed_messages ile tekil tüketim)                 (Merkezi Log Paneli)
```

### Adım Adım Akış Özeti

1. **İstek Başlatma (React -> .NET 10 API):** Ön yüz, kullanıcı kimlik kartı (JWT) ve **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** anahtarı ile transfer isteğini gönderir.
2. **Ön Risk Kontrolü (.NET 10 API -> Python ML):** Veritabanı bağlantısı ve satır kilidi açılmadan **önce** Python FastAPI **Fraud Detection (Dolandırıcılık Tespiti)** servisine sorulur. Böylece yavaş bir ağ çağrısı veritabanı kilitlerini gereksiz yere meşgul etmez. ML servisi çökerse **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)** devreye girer.
3. **Atomik Finansal Kayıt (.NET 10 API -> PostgreSQL / Outbox):** Onaylanan işlem tek bir **ACID (Veritabanı Güvenilirlik İlkeleri)** işlemi içinde yürütülür:
   - Cüzdan satırları **Pessimistic Locking (Kötümser Kilitleme)** ve artan `id` sırasıyla kilitlenir (**Deadlock — Kilitlenme** önlenir).
   - Bakiye güncellenir, **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)** satırları eklenir.
   - `idempotency_records`, `fraud_logs` ve `outbox_messages` kayıtları aynı işlem içinde yazılır.
4. **Güvenilir Olay Yayını (Outbox -> RabbitMQ):** Arka plan işçisi `outbox_messages` tablosundan işlenmemiş olayları `FOR UPDATE SKIP LOCKED` ile çeker ve RabbitMQ'ya gönderir.
5. **Tekil Tüketim ve Hata Yönetimi (RabbitMQ -> Tüketiciler / DLQ):** Tüketici servisler aynı mesajı ikinci kez işlememek için `processed_messages` tablosunu kontrol eder; defalarca hata veren mesajlar **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** içine alınır.
6. **Uçtan Uca İzlenebilirlik (Tüm Servisler -> Seq):** Her bileşen loglarını aynı `Correlation ID` etiketiyle Seq sunucusuna aktarır; böylece tek bir transferin tüm yaşam döngüsü tek ekrandan izlenebilir.
