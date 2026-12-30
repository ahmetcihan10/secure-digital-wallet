# Haftalık Geliştirme Planı (WEEKLY-PLAN)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi (`secure-digital-wallet`)** projesinin 6 Fazlı (12 Haftalık) gerçek uygulama planını ve GitHub Issues (`#1`–`#12`) ile birebir uyumlu görev hiyerarşisini (`H3`) içerir.

---

## Faz 1: Proje Altyapısı, Mimari Kurulum ve Gözlemlenebilirlik

### Week 01 — Proje Altyapısı, Clean Architecture Kurulumu ve Docker Ortamı (`#1`)
- **Çalışma Dalı:** `feature/w01-project-setup` *(develop dalına birleştirildi)*
- [x] **H3.1.1:** Git yapısı (`main`, `develop`, `feature/w01-project-setup`), `.gitignore`, `.editorconfig` ve `.NET 10` `global.json`
- [x] **H3.1.2:** Merkezi dokümantasyon (`README.md`, `ROADMAP.md`, `WEEKLY-PLAN.md`, `TASKS.md`, `docs/*`) ve ADR (Mimari Karar Kayıtları)
- [x] **H3.1.3:** `DigitalWallet.sln` ve 5 katmanlı Clean Architecture (Temiz Mimari) çözümü + `frontend/`, `ml-service/`, `docker/`
- [x] **H3.1.4:** `Directory.Packages.props` ile Central Package Management (Merkezi Paket Yönetimi)
- [x] **H3.1.5:** `docker/docker-compose.infra.yml` (PostgreSQL 16, RabbitMQ, Seq) ve `.env` / `.env.example` gizlilik ayrımı
- [x] **H3.1.6:** Build/test doğrulaması, `Domain` sıfır bağımlılık kontrolü ve `develop` birleştirmesi

### Week 02 — Gözlemlenebilirlik (Observability), Hata Yönetimi ve API İskeleti (`#2`)
- **Çalışma Dalı:** `feature/w02-observability` *(Aktif)*
- [x] **H3.2.1:** Serilog yapılandırması, Seq log sunucusu bağlantısı ve hassas veri maskeleme (`SensitiveDataMaskingEnricher`)
- [x] **H3.2.2:** Uçtan uca işlem takibi için `CorrelationIdMiddleware` (İlişkilendirme Kimliği) ve `ICorrelationContextAccessor`
- [ ] **H3.2.3:** `IExceptionHandler` ile merkezi hata yönetimi ve RFC 7807 `ProblemDetails` (Standart Hata Kartı + `correlationId`)
- [ ] **H3.2.4:** MediatR `ValidationBehavior` (Doğrulama) ve `LoggingBehavior` (Süre/Loglama) CQRS pipeline'ları
- [ ] **H3.2.5:** Swagger/OpenAPI dokümantasyonu ve PostgreSQL + RabbitMQ `/health` (Sistem Sağlığı) kontrolleri
- [ ] **H3.2.6:** Unit (Birim) testler, Seq doğrulaması, `TASKS.md` güncellemesi ve `develop` birleştirmesi

---

## Faz 2: Veritabanı, Kimlik Doğrulama ve Güvenlik

### Week 03 — Domain Modelleme, EF Core 10 Konfigürasyonu ve Veritabanı Şeması (`#3`)
- **Çalışma Dalı:** `feature/w03-domain-database`
- [ ] **H3.3.1:** Temel Domain soyutlamaları (`BaseEntity`, `IAggregateRoot`, `IDomainEvent`) ve `Money` / `Currency` Value Object'leri
- [ ] **H3.3.2:** `User` ve `Wallet` entity'lerinin iş kurallarıyla (`Credit`, `Debit`, `Freeze`, `Activate`) kodlanması
- [ ] **H3.3.3:** `Transaction`, değiştirilemez (immutable) `LedgerEntry`, `IdempotencyRecord`, `OutboxMessage` ve `FraudLog` entity'leri
- [ ] **H3.3.4:** EF Core 10 `ApplicationDbContext` ve Fluent API yapılandırması (`NUMERIC(18,4)`, `CHECK (is_system_wallet = true OR balance >= 0)`, `xmin`)
- [ ] **H3.3.5:** İlk Code-First Migration (`InitialCreate`) ve System Settlement Wallet (Sistem Takas Cüzdanı) seed verisi
- [ ] **H3.3.6:** Domain birim testleri, `docs/DATABASE.md` güncellemesi ve `develop` birleştirmesi

### Week 04 — Kimlik Doğrulama (JWT & RBAC), Cüzdan Yönetimi ve API Güvenliği (`#4`)
- **Çalışma Dalı:** `feature/w04-auth-wallet-security`
- [ ] **H3.4.1:** Güvenli parola özetleme (BCrypt/Argon2) ve kullanıcı kayıt (`POST /api/v1/auth/register`) akışı
- [ ] **H3.4.2:** JWT Access Token, Refresh Token rotasyonu ve RBAC (Rol Tabanlı Yetkilendirme) politikaları
- [ ] **H3.4.3:** Cüzdan oluşturma, listeleme (IDOR korumalı) ve Admin cüzdan dondurma/aktifleştirme uçları
- [ ] **H3.4.4:** Rate Limiting (İstek Hız Sınırlama — `429`), CORS ve temel HTTP güvenlik başlıkları
- [ ] **H3.4.5:** Testcontainers PostgreSQL ile gerçek veritabanı üzerinde Auth, Wallet ve Yetkilendirme entegrasyon testleri
- [ ] **H3.4.6:** `docs/API-DOCUMENTATION.md` güncellemesi, `main` birleştirmesi ve `v0.1.0-alpha` sürüm etiketi

---

## Faz 3: Finansal Çekirdek, Muhasebe Defteri ve Eşzamanlılık

### Week 05 — Para Yatırma/Çekme, Immutable Ledger ve ACID Transfer Motoru (`#5`)
- **Çalışma Dalı:** `feature/w05-financial-core`
- [ ] **H3.5.1:** Çift taraflı muhasebe (`ILedgerService`: 1 DEBIT + 1 CREDIT) ve `LedgerEntry` değiştirilemezlik koruması
- [ ] **H3.5.2:** System Settlement Wallet destekli Para Yatırma (`Deposit`) ve Para Çekme (`Withdraw`) akışları
- [ ] **H3.5.3:** Deadlock (Kilitlenme) korumalı Pessimistic Locking (`ORDER BY id ASC FOR UPDATE`) repository metodu
- [ ] **H3.5.4:** ACID Transaction içinde `TransferMoneyCommand` ve `POST /api/v1/transactions/transfer` ucu
- [ ] **H3.5.5:** Sayfalamalı işlem geçmişi ve Admin bakiye mutabakat (`ReconcileWalletBalance`) sorgusu
- [ ] **H3.5.6:** Finansal işlem entegrasyon testleri (`SUM(DEBIT) == SUM(CREDIT)`) ve `develop` birleştirmesi

### Week 06 — Idempotency, Double-Spending Koruması ve Eşzamanlılık Testleri (`#6`)
- **Çalışma Dalı:** `feature/w06-idempotency-concurrency`
- [ ] **H3.6.1:** `Idempotency-Key` (Aynı İsteğin Tekrarına Karşı Koruma) servisi ve SHA-256 payload hash doğrulaması (`422`)
- [ ] **H3.6.2:** Finansal uçlar için zorunlu `Idempotency-Key` pipeline/filter katmanı ve kayıtlı yanıt dönüşü
- [ ] **H3.6.3:** Eşzamanlı aynı anahtar (`23505` → `409 Conflict`) koruması ve süresi dolmuş kayıt temizlik servisi
- [ ] **H3.6.4:** Gerçek PostgreSQL üzerinde `Task.WhenAll` ile Double-Spending (Çift Harcama), Deadlock ve Idempotency testleri
- [ ] **H3.6.5:** `docs/API-DOCUMENTATION.md`, `docs/TESTING.md` güncellemeleri ve `develop` birleştirmesi

---

## Faz 4: Güvenilir Mesajlaşma (Outbox Pattern & RabbitMQ)

### Week 07 — Outbox Pattern ve Güvenilir Olay Yayınlama (`#7`)
- **Çalışma Dalı:** `feature/w07-outbox-pattern`
- [ ] **H3.7.1:** EF Core interceptor ile aynı ACID transaction içinde `outbox_messages` kaydı oluşturma
- [ ] **H3.7.2:** `FOR UPDATE SKIP LOCKED` kullanan arka plan işçisi (`OutboxProcessorWorker`)
- [ ] **H3.7.3:** Geçici hatalar için Exponential Backoff (Üstel Bekleme) tekrar deneme ve hata kayıt mekanizması
- [ ] **H3.7.4:** Outbox dayanıklılık ve başarısızlık senaryosu entegrasyon testleri
- [ ] **H3.7.5:** Dokümantasyon güncellemesi ve `develop` birleştirmesi

### Week 08 — RabbitMQ Topolojisi, DLQ ve Idempotent Consumer'lar (`#8`)
- **Çalışma Dalı:** `feature/w08-rabbitmq-consumers`
- [ ] **H3.8.1:** `RabbitMQ.Client` bağlantı yönetimi ve topoloji kurulumu (`wallet.events`, Retry Queue, `wallet.dlq`)
- [ ] **H3.8.2:** `Publisher Confirms` destekli kalıcı `RabbitMqMessagePublisher` (mesaj kaybı koruması)
- [ ] **H3.8.3:** Composite PK `(message_id, consumer_name)` kullanan `processed_messages` tablosu ile Idempotent `Audit` ve `Notification` consumer'ları
- [ ] **H3.8.4:** Manual `ACK/NACK`, retry sayacı (`x-retry-count`) ve DLQ (Ölü Mektup Kuyruğu) yönlendirmesi
- [ ] **H3.8.5:** Testcontainers RabbitMQ ile uçtan uca Outbox → RabbitMQ → Consumer, Idempotency ve DLQ testleri
- [ ] **H3.8.6:** `docs/ARCHITECTURE.md` güncellemesi, `main` birleştirmesi ve `v0.2.0-beta` sürüm etiketi

---

## Faz 5: Makine Öğrenmesi ile Fraud Detection (Dolandırıcılık Tespiti)

### Week 09 — Makine Öğrenmesi Modeli ve Python FastAPI Mikroservisi (`#9`)
- **Çalışma Dalı:** `feature/w09-ml-fraud-service`
- [ ] **H3.9.1:** `ml-service/` Python ortamı, veri hazırlama (`src/data_prep.py`) ve sınıf dengesizliği analizi
- [ ] **H3.9.2:** Özellik mühendisliği (Feature Engineering) ve sınıflandırma modellerinin eğitimi (Logistic Regression, Random Forest, XGBoost)
- [ ] **H3.9.3:** Precision, Recall, F1, ROC-AUC, PR-AUC karşılaştırması ve en iyi modelin `joblib` ile versiyonlu kaydı
- [ ] **H3.9.4:** FastAPI `POST /api/v1/predict`, `GET /health` uçları ve `X-Correlation-ID` loglaması
- [ ] **H3.9.5:** `pytest` doğrulama testleri, `ml-service/Dockerfile` ve `develop` birleştirmesi

### Week 10 — .NET Fraud Entegrasyonu, Karar Mekanizması ve Circuit Breaker Fallback (`#10`)
- **Çalışma Dalı:** `feature/w10-fraud-integration`
- [ ] **H3.10.1:** `IFraudFeatureExtractor` ve `IFraudDetectionClient` (`X-Correlation-ID` ile HTTP istemcisi)
- [ ] **H3.10.2:** Polly Timeout/Retry/Circuit Breaker (Devre Kesici) ve kural tabanlı yedek mekanizma (`RuleBasedFraudFallback`)
- [ ] **H3.10.3:** DB transaction ve `FOR UPDATE` kilidi açılmadan hemen önce Fraud skorlama, `< 0.50` / `0.50–0.80` / `> 0.80` karar matrisi, `fraud_logs` kaydı ve Admin Onay/Red uçları
- [ ] **H3.10.4:** Risk eşikleri ve ML servis kesintisi (Circuit Breaker + Fallback) entegrasyon testleri
- [ ] **H3.10.5:** `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` güncellemeleri ve `develop` birleştirmesi

---

## Faz 6: Frontend, Uçtan Uca Entegrasyon ve Prodüksiyon Hazırlığı

### Week 11 — React + TypeScript Kullanıcı Arayüzü (`#11`)
- **Çalışma Dalı:** `feature/w11-react-frontend`
- [ ] **H3.11.1:** Vite + React 18 + TypeScript + Tailwind kurulumu, `apiClient` (`Authorization`, `X-Correlation-ID`, `401` yenileme) ve otomatik `Idempotency-Key`
- [ ] **H3.11.2:** `AuthContext`, `LoginPage`, `RegisterPage`, `ProtectedRoute` ve `ProblemDetails` hata gösterimi
- [ ] **H3.11.3:** `DashboardPage`, cüzdan oluşturma, para yatırma/çekme ve Fraud durum bildirimli transfer ekranı
- [ ] **H3.11.4:** Filtreli `TransactionsPage` (`CorrelationId` gösterimli) ve Admin `AdminPanelPage`
- [ ] **H3.11.5:** `npm run build` doğrulaması, multi-stage `frontend/Dockerfile` ve `develop` birleştirmesi

### Week 12 — Tam Sistem Dockerizasyonu, Güvenlik/Yük Testi ve Portföy Finalizasyonu (`#12`)
- **Çalışma Dalı:** `feature/w12-production-release`
- [ ] **H3.12.1:** `src/DigitalWallet.API/Dockerfile` ve tüm servisleri tek komutla ayağa kaldıran tam `docker-compose.yml`
- [ ] **H3.12.2:** Uçtan uca (E2E) senaryolar, eşzamanlı transfer yük/stres testi ve muhasebe mutabakat kontrolü
- [ ] **H3.12.3:** Kapsamlı güvenlik denetimi (gizli anahtar taraması, log maskeleme, Rate Limiting, IDOR, RBAC, Ledger immutability)
- [ ] **H3.12.4:** Final `README.md` + `docs/*` tamamlama, `develop` → `main` birleştirmesi ve `v1.0.0` sürüm etiketi
```[cite: 11, 12]

---

### Adım 2: GitHub Desktop'tan Kaydet (Commit) ve GitHub'a Gönder (Push)

1. **GitHub Desktop**'ı aç (`Current branch: feature/w02-observability` seçili olmalı).
   * *(Eğer önceki oturum olan **H3.2.2**'nin 4 dosyasını henüz commit'lemediysen, önce onları sol listeden seçili bırakıp `WEEKLY-PLAN.md` kutucuğunun işaretini kaldırarak H3.2.2'yi commit'le; sonra sadece `WEEKLY-PLAN.md` için aşağıdaki commit'i at. H3.2.2'yi zaten commit'lediysen listede sadece `WEEKLY-PLAN.md` görünecektir.)*
2. **`WEEKLY-PLAN.md`** için commit bilgilerini gir:
   * **Summary:**
     `docs(plan): align weekly plan with 12-week roadmap and github issues`
   * **Description:**
     `[Özet: Haftalık plan 12 haftalık yol haritası ve GitHub Issues ile hizalandı]`
     `WEEKLY-PLAN.md dosyasındaki eski taslak maddeler kaldırılarak Week 01–12 H3 görevleri (#1–#12) işlendi; H3.2.1 ve H3.2.2 tamamlandı olarak işaretlendi.`
3. **`Commit to feature/w02-observability`** butonuna bas.
4. Üstteki **`Publish branch`** (veya **`Push origin`**) butonuna basarak değişiklikleri GitHub'a gönder.
   * *Küçük not:* GitHub'da tarayıcıdan bakarken sol üstteki dal (branch) seçicisinden **`feature/w02-observability`** dalını seçtiğinde güncel `WEEKLY-PLAN.md` dosyasını anında göreceksin (`develop` ve `main` dalları Week 02 sonunda birleştirilince güncellenecek).

---

GitHub'a gönderdiğinde haber ver; hemen kaldığımız yerden **Oturum 3 (`H3.2.3`: Merkezi Hata Yönetimi — `Domain/Exceptions` ve `GlobalExceptionHandler`)** ile devam edelim!