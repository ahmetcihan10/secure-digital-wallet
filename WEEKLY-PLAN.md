# Haftalık Plan Özeti (WEEKLY-PLAN)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinin **Week 01–12** arası haftalık uygulama özetini içerir. Detaylı görev kırılımları ve anlık çalışma durumları [TASKS.md](TASKS.md) dosyasında takip edilir.

> **İşaretler:** `[x]` Tamamlandı · `[ ]` Bekliyor / Planlandı

---

## H1 — Çekirdek Finansal Mimari (Week 01 – Week 06)

### Faz 1: Proje Altyapısı ve Temel Mimari

#### Week 01 — Proje Kurulumu ve Dokümantasyon Merkezi

- [x] **H3.1.1** Kök dizin yapılandırma dosyalarının oluşturulması (`.gitignore`, `.editorconfig`, `global.json`)
- [x] **H3.1.2** Merkezi dokümantasyon setinin (10 Markdown dosyası) hazırlanması
- [x] **H3.1.3** .NET 10 **Solution (Çözüm)** (`DigitalWallet.sln`) ve **Clean Architecture (Temiz Mimari)** proje iskeletinin kurulması
- [x] **H3.1.4** **Central Package Management (Merkezi Paket Yönetimi)** (`Directory.Packages.props`) kurulumu ve derleme/test doğrulaması
- [x] **H3.1.5** **Docker Compose (Çoklu Konteyner Yöneticisi)** altyapı dosyası (`docker/docker-compose.infra.yml`), `.env.example` ve yerel `.env` kurulumu
- [x] **H3.1.6** Week 01 doğrulama ve **Branch (Dal)** kapanış hazırlığı

#### Week 02 — Temel Alan Modeli ve Altyapı Bağlantıları

- [ ] **H3.2.1** `Domain` katmanı temel varlıklarının (Entity) ve değer nesnelerinin (Value Object) tasarlanması
- [ ] **H3.2.2** PostgreSQL, **RabbitMQ (Mesaj Aracısı)** ve Seq konteynerlerinin ayağa kaldırılıp doğrulanması
- [ ] **H3.2.3** Merkezi hata yönetimi ve **Correlation ID (İlişkilendirme Kimliği)** ara yazılımının kurulması

### Faz 2: Veritabanı, Kimlik Doğrulama ve Cüzdan Yönetimi

#### Week 03 — Veritabanı Şeması ve Kimlik Doğrulama

- [ ] **H3.3.1** EF Core 10 ile tablo eşlemeleri, kısıtlamalar ve ilk **Migration (Veritabanı Şema Geçişi)** oluşturulması
- [ ] **H3.3.2** Kullanıcı kayıt, giriş ve **JWT (JSON Web Token — Dijital Kimlik Kartı)** tabanlı kimlik doğrulama uç noktaları
- [ ] **H3.3.3** Parola özetleme (hashing) ve temel güvenlik başlıklarının yapılandırılması

#### Week 04 — Cüzdan Yönetimi ve Bakiye Kuralları

- [ ] **H3.4.1** Cüzdan oluşturma, listeleme ve bakiye sorgulama uç noktalarının yazılması
- [ ] **H3.4.2** **System Settlement Wallet (Sistem Takas Cüzdanı)** başlangıç verisinin (seed) eklenmesi
- [ ] **H3.4.3** Bakiye kısıtları ve giriş doğrulama kuralları için birim testlerinin yazılması

### Faz 3: Muhasebe Defteri, Kilitleme ve Eşzamanlılık

#### Week 05 — Çift Kayıtlı Muhasebe ve Para Hareketleri

- [ ] **H3.5.1** **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)** servisinin geliştirilmesi
- [ ] **H3.5.2** Para yatırma, para çekme ve cüzdanlar arası transfer işlemlerinin uygulanması
- [ ] **H3.5.3** İşlem geçmişi ve muhasebe denklik (toplam borç = toplam alacak) doğrulama testleri

#### Week 06 — Kötümser Kilitleme, Tekrarlı İstek Koruması ve Eşzamanlılık Testleri

- [ ] **H3.6.1** **Pessimistic Locking (Kötümser Kilitleme)** (`SELECT ... FOR UPDATE` + `ORDER BY id ASC`) ile **Deadlock (Kilitlenme)** önleme
- [ ] **H3.6.2** **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** ara yazılımı ve `idempotency_records` entegrasyonu
- [ ] **H3.6.3** **Testcontainers (Test Konteynerleri)** ile çift harcama ve eşzamanlı transfer stres testleri

---

## H2 — Dağıtık Sistemler, Yapay Zekâ ve Arayüz (Week 07 – Week 12)

### Faz 4: Giden Kutusu Deseni ve Güvenilir Mesajlaşma

#### Week 07 — Outbox Deseni ve Arka Plan Yayınlayıcısı

- [ ] **H3.7.1** İşlem anında `outbox_messages` kaydı oluşturan **Outbox Pattern (Giden Kutusu Deseni)** altyapısı
- [ ] **H3.7.2** `FOR UPDATE SKIP LOCKED` ile çalışan arka plan mesaj yayınlayıcı servisinin geliştirilmesi
- [ ] **H3.7.3** Outbox atomiklik ve eşzamanlı işçi entegrasyon testleri

#### Week 08 — RabbitMQ Tüketicileri ve Ölü Mektup Kuyruğu

- [ ] **H3.8.1** RabbitMQ kuyruk/değişim (exchange) topolojisinin ve tüketici servislerin kurulması
- [ ] **H3.8.2** `processed_messages` **Composite PK (Birleşik Birincil Anahtar)** ile tekil tüketim güvencesi
- [ ] **H3.8.3** Yeniden deneme politikaları ve **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** testleri

### Faz 5: Makine Öğrenmesi ile Dolandırıcılık Tespiti

#### Week 09 — Python FastAPI ML Dolandırıcılık Servisi

- [ ] **H3.9.1** Python FastAPI servis iskeleti ve risk skoru döndüren **Fraud Detection (Dolandırıcılık Tespiti)** uç noktası
- [ ] **H3.9.2** Örnek veri kümesi ile makine öğrenmesi modelinin eğitilmesi ve servis içine alınması
- [ ] **H3.9.3** ML servisi için birim testleri ve Docker imajının hazırlanması

#### Week 10 — Senkron Risk Kontrolü ve Dayanıklılık

- [ ] **H3.10.1** Veritabanı işlemi açılmadan önce .NET API üzerinden ML servisine senkron çağrı yapılması
- [ ] **H3.10.2** Polly ile **Circuit Breaker (Devre Kesici)**, zaman aşımı ve **Fallback (Yedek Plan)** yapılandırması
- [ ] **H3.10.3** `fraud_logs` denetim kaydı ve devre kesici simülasyon testleri

### Faz 6: Kullanıcı Arayüzü, Gözlemlenebilirlik ve Teslim

#### Week 11 — React + TypeScript Kullanıcı Arayüzü

- [ ] **H3.11.1** React + TypeScript proje kurulumu, giriş/kayıt ekranları ve oturum yönetimi
- [ ] **H3.11.2** Cüzdan bakiyesi, para yatırma/çekme/transfer formları ve işlem geçmişi ekranı
- [ ] **H3.11.3** Arayüz hata yönetimi ve otomatik `Idempotency-Key` gönderimi

#### Week 12 — Gözlemlenebilirlik, Son Testler ve Proje Teslimi

- [ ] **H3.12.1** Seq üzerinde uçtan uca `Correlation ID` izleme ve yapısal log doğrulaması
- [ ] **H3.12.2** Tüm birim, entegrasyon, eşzamanlılık, Outbox, DLQ ve Fraud testlerinin eksiksiz çalıştırılması
- [ ] **H3.12.3** Dokümantasyonun son güncellemeleri ve sürüm teslim kontrolü
