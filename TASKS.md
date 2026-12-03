# Merkezi Görev Takip Listesi (TASKS)

Bu dosya, projedeki aktif ve yaklaşan görevlerin tek merkezden takip edilmesi için kullanılır.

- **Aktif Hafta:** Week 01 (Proje Kurulumu ve Dokümantasyon)
- **Aktif Branch (Dal):** `feature/w01-project-setup`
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

## Sonraki Haftalar (Özet Bekleyenler)

Aşağıdaki fazlar Week 01 tamamlandıktan sonra sırayla ayrıntılandırılacaktır:

- [ ] **Week 02:** Domain varlıkları, Docker konteyner doğrulaması, **Correlation ID (İlişkilendirme Kimliği)** ve merkezi hata yönetimi
- [ ] **Week 03–04:** EF Core 10 veritabanı şeması, kimlik doğrulama ve cüzdan yönetimi
- [ ] **Week 05–06:** **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)**, **Pessimistic Locking (Kötümser Kilitleme)** ve **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)**
- [ ] **Week 07–08:** **Outbox Pattern (Giden Kutusu Deseni)**, RabbitMQ tüketicileri ve **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)**
- [ ] **Week 09–10:** Python FastAPI **Fraud Detection (Dolandırıcılık Tespiti)** servisi, **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)**
- [ ] **Week 11–12:** React + TypeScript ön yüzü, Seq izleme ve uçtan uca son doğrulama
