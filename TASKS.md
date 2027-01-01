# Merkezi Görev Takip Listesi (TASKS)

Bu dosya, projedeki aktif ve yaklaşan görevlerin tek merkezden takip edilmesi için kullanılır.

- **Aktif Hafta:** Week 04 (Kimlik Doğrulama, Cüzdan Yönetimi ve API Güvenliği)
- **Aktif Branch (Dal):** `feature/w04-auth-wallet-security`
- **Genel Plan:** [WEEKLY-PLAN.md](WEEKLY-PLAN.md) · [ROADMAP.md](ROADMAP.md)

## Durum İşaretleri

- `[x]` Tamamlandı
- `[ ]` *(Devam Ediyor)* — Üzerinde aktif olarak çalışılıyor
- `[ ]` Bekliyor

---

## Week 01 — Proje Kurulumu ve Dokümantasyon

- [x] **H3.1.1 — Kök Dizin Yapılandırma Dosyalarının Oluşturulması**
  - `.gitignore` (.NET, Python, Node/React, IDE/OS, Secrets kuralları)
  - `.editorconfig` (UTF-8, LF, girinti kuralları, C# file-scoped namespace ve `_camelCase` private alan kuralı)
  - `global.json` (.NET 10 SDK `10.0.100`, `latestFeature`, `allowPrerelease: false`)

- [x] **H3.1.2 — Merkezi Dokümantasyon Setinin Oluşturulması**
  - Kök dokümanlar: `README.md`, `ROADMAP.md`, `WEEKLY-PLAN.md`, `TASKS.md`
  - `docs/` dokümanları: `GLOSSARY.md`, `ARCHITECTURE.md`, `DATABASE.md`, `API-DOCUMENTATION.md`, `TESTING.md`, `DECISIONS.md`
  - Tüm belgelerin yeni başlayanlar için sade Türkçe ve ilk geçişte teknik terim karşılıklarıyla hazırlanması

- [x] **H3.1.3 — .NET 10 Clean Architecture (Temiz Mimari) İskeletinin Kurulması**
  - `DigitalWallet.sln` çözüm dosyasının ve `src/` altında `DigitalWallet.Domain`, `DigitalWallet.Application`, `DigitalWallet.Infrastructure`, `DigitalWallet.API` projelerinin oluşturulması
  - `tests/` altında `DigitalWallet.Tests` (xUnit) projesinin eklenmesi
  - `frontend/`, `ml-service/` ve `docker/` klasörlerinin `.gitkeep` ile hazırlanması ve katman bağımlılık yönünün (`DigitalWallet.Domain` sıfır bağımlılık) doğrulanması

- [x] **H3.1.4 — Central Package Management (Merkezi Paket Yönetimi) Kurulumu**
  - Kök dizinde `Directory.Packages.props` (`ManagePackageVersionsCentrally=true`) dosyasının oluşturulması
  - Tüm mevcut ve yeni paket sürümlerinin (`MediatR`, `FluentValidation`, `EF Core 10`, `Npgsql`, `Moq`, `FluentAssertions`, `xUnit`) merkezi hale getirilmesi
  - `dotnet restore`, `dotnet build` ve `dotnet test` komutlarının sıfır hata ile doğrulanması

- [x] **H3.1.5 — Yerel Geliştirme Altyapısı (Docker & Ortam Dosyaları) Kurulumu**
  - `docker/docker-compose.infra.yml` içinde `wallet-network` ağı ve kalıcı volume'lar ile PostgreSQL 16, **RabbitMQ (Mesaj Aracısı)** ve Seq servislerinin tanımlanması
  - `.env.example` ve yerel `.env` dosyalarının hazırlanması ve `.env` dosyasının `.gitignore` ile korunduğunun doğrulanması

- [x] **H3.1.6 — Week 01 Doğrulama ve Kapanış Kontrolü**
  - Oluşturulan tüm dosyaların, derlemenin ve testlerin eksiksiz geçtiğinin doğrulanması
  - **Commit (Değişiklik Kaydı)** ve dal gözden geçirmesi için hazırlığın tamamlanması

---

## Week 03 — Domain Modelleme, EF Core 10 Konfigürasyonu ve Veritabanı Şeması

- [x] **H3.3.1 — Temel Domain Soyutlamaları ve Value Object (Değer Nesnesi) Sınıfları**
  - `BaseEntity`, `IAggregateRoot`, `IDomainEvent` ve domain olayları (`TransactionCompletedDomainEvent`, `TransactionRejectedDomainEvent`)
  - Desteklenen para birimleri (`TRY`, `USD`, `EUR`) için `Currency` ve `NUMERIC(18,4)` hassasiyet kurallı `Money`
- [x] **H3.3.2 — `User` ve `Wallet` Entity (Varlık) Sınıfları**
  - `User` yaşam döngüsü ve yenileme belirteci metotları; `Wallet` üzerinde `Credit`, `Debit`, `Freeze`, `Activate` ve sistem cüzdanı eksi bakiye izni
- [x] **H3.3.3 — Finansal İşlem ve Altyapı Domain Varlıkları**
  - `Transaction` durum makinesi, sonradan değiştirilemeyen (`Immutable`) `LedgerEntry`, `IdempotencyRecord`, `OutboxMessage` ve `FraudLog`
- [x] **H3.3.4 — EF Core 10 `ApplicationDbContext` ve Fluent API Yapılandırması**
  - `IApplicationDbContext`, `IUnitOfWork`, tüm `snake_case` tablo yapılandırmaları, `NUMERIC(18,4)`, `TIMESTAMPTZ`, `ck_wallets_balance_non_negative`, `xmin` concurrency token (iyimser eşzamanlılık belirteci) ve partial index (kısmi indeks)
- [x] **H3.3.5 — İlk Code-First Migration (`InitialCreate`) ve Seed (Başlangıç) Verisi**
  - `InitialCreate` göçünün oluşturulup PostgreSQL 16'ya uygulanması
  - Idempotent `DatabaseSeeder` ile varsayılan `admin@digitalwallet.dev` ve `SYS-SETTLEMENT-TRY` System Settlement Wallet (Sistem Takas Cüzdanı) kaydı
- [x] **H3.3.6 — Domain Unit (Birim) Testleri ve Dokümantasyon Güncellemeleri**
  - `MoneyAndCurrencyTests`, `WalletDomainTests`, `TransactionAndLedgerTests` birim testleri
  - `docs/DATABASE.md`, `TASKS.md` ve `WEEKLY-PLAN.md` güncellemeleri

---

## Week 04 — Kimlik Doğrulama (JWT & RBAC), Cüzdan Yönetimi ve API Güvenliği

- [x] **H3.4.1 — Güvenli Parola Özetleme (`PBKDF2-SHA256`) ve Kullanıcı Kayıt Akışı**
  - `IPasswordHasher` / `Pbkdf2PasswordHasher` (`PBKDF2-SHA256$600000$...`, `FixedTimeEquals`) ve `DatabaseSeeder` uyumu
  - `RegisterUserCommand` (`POST /api/v1/auth/register`), `ConflictException` (`409 Conflict`)
- [x] **H3.4.2 — JWT Access Token, Refresh Token Rotasyonu ve RBAC (Rol Tabanlı Yetkilendirme)**
  - `ITokenService` / `JwtTokenService`, `ICurrentUserService`, `LoginCommand`, `RefreshTokenCommand`, `RevokeTokenCommand`
  - `AuthorizationPolicies` (`AdminOnly`, `ActiveUser`) ve `AuthController`
- [x] **H3.4.3 — IDOR Korumalı Cüzdan Yönetimi ve Admin Dondurma/Aktifleştirme**
  - `CreateWalletCommand`, `GetMyWalletsQuery`, `GetWalletByIdQuery` (IDOR → `403 Forbidden`), `FreezeWalletCommand`, `ActivateWalletCommand` ve `WalletsController`
- [x] **H3.4.4 — Rate Limiting (`429`), CORS, HTTP Güvenlik Başlıkları ve Middleware Sırası**
  - `RateLimitingExtensions` (`auth` ve `api` politikaları, `429` + `Retry-After` + `ProblemDetails`), `SecurityExtensions` (`DefaultCors`) ve `SecurityHeadersMiddleware`
- [x] **H3.4.5 — Testcontainers PostgreSQL Integration (Entegrasyon) Testleri**
  - `CustomWebApplicationFactory` (`postgres:16-alpine`), `AuthIntegrationTests`, `WalletSecurityIntegrationTests` (IDOR & RBAC), `RateLimitingAndHeadersIntegrationTests`
- [x] **H3.4.6 — API ve Proje Dokümantasyonu Güncellemesi**
  - `docs/API-DOCUMENTATION.md`, `TASKS.md`, `WEEKLY-PLAN.md` ve `README.md` güncellemeleri

---

## Sonraki Haftalar (Özet Bekleyenler)

Aşağıdaki fazlar sırayla ayrıntılandırılacaktır:

- [x] **Week 02:** Gözlemlenebilirlik, Docker konteyner doğrulaması, **Correlation ID (İlişkilendirme Kimliği)** ve merkezi hata yönetimi
- [x] **Week 03:** Saf Domain katmanı, EF Core 10 veritabanı şeması, `InitialCreate` ve System Settlement Wallet başlangıç verisi
- [x] **Week 04:** Kimlik doğrulama (JWT & RBAC), IDOR korumalı cüzdan yönetimi, Rate Limiting (`429`), CORS, güvenlik başlıkları ve Testcontainers entegrasyon testleri
- [ ] **Week 05–06:** **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)**, **Pessimistic Locking (Kötümser Kilitleme)** ve **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)**
- [ ] **Week 07–08:** **Outbox Pattern (Giden Kutusu Deseni)**, RabbitMQ tüketicileri ve **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)**
- [ ] **Week 09–10:** Python FastAPI **Fraud Detection (Dolandırıcılık Tespiti)** servisi, **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)**
- [ ] **Week 11–12:** React + TypeScript ön yüzü, Seq izleme ve uçtan uca son doğrulama
