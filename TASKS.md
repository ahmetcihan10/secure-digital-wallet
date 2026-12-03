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

- [ ] **H3.1.2 — Merkezi Dokümantasyon Setinin Oluşturulması** *(Devam Ediyor)*
  - Kök dokümanlar: `README.md`, `ROADMAP.md`, `WEEKLY-PLAN.md`, `TASKS.md`
  - `docs/` dokümanları: `GLOSSARY.md`, `ARCHITECTURE.md`, `DATABASE.md`, `API-DOCUMENTATION.md`, `TESTING.md`, `DECISIONS.md`
  - Tüm belgelerin yeni başlayanlar için sade Türkçe ve ilk geçişte teknik terim karşılıklarıyla hazırlanması

- [ ] **H3.1.3 — Yerel Geliştirme Altyapısı Şablonunun Hazırlanması**
  - `.env.example` örnek ortam değişkenleri dosyasının oluşturulması
  - `docker-compose.yml` içinde PostgreSQL, **RabbitMQ (Mesaj Aracısı)** ve Seq servislerinin tanımlanması

- [ ] **H3.1.4 — .NET 10 Clean Architecture (Temiz Mimari) İskeletinin Kurulması**
  - `Wallet.Domain`, `Wallet.Application`, `Wallet.Infrastructure`, `Wallet.Api` projelerinin oluşturulması
  - `tests/` altında test projelerinin eklenmesi
  - Katman bağımlılık yönünün (`Domain` katmanında sıfır dış bağımlılık) doğrulanması

- [ ] **H3.1.5 — Week 01 Kapanış Kontrolü**
  - Oluşturulan dosyaların ve proje derlemesinin kontrol edilmesi
  - **Commit (Değişiklik Kaydı)** ve dal gözden geçirmesinin tamamlanması

---

## Sonraki Haftalar (Özet Bekleyenler)

Aşağıdaki fazlar Week 01 tamamlandıktan sonra sırayla ayrıntılandırılacaktır:

- [ ] **Week 02:** Domain varlıkları, Docker konteyner doğrulaması, **Correlation ID (İlişkilendirme Kimliği)** ve merkezi hata yönetimi
- [ ] **Week 03–04:** EF Core 10 veritabanı şeması, kimlik doğrulama ve cüzdan yönetimi
- [ ] **Week 05–06:** **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)**, **Pessimistic Locking (Kötümser Kilitleme)** ve **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)**
- [ ] **Week 07–08:** **Outbox Pattern (Giden Kutusu Deseni)**, RabbitMQ tüketicileri ve **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)**
- [ ] **Week 09–10:** Python FastAPI **Fraud Detection (Dolandırıcılık Tespiti)** servisi, **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)**
- [ ] **Week 11–12:** React + TypeScript ön yüzü, Seq izleme ve uçtan uca son doğrulama
