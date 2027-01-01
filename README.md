# Secure Digital Wallet Architecture (Güvenli Dijital Cüzdan Mimarisi)

![.NET 10](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Event--Driven-FF6600?logo=rabbitmq&logoColor=white)
![Python FastAPI](https://img.shields.io/badge/ML%20Service-FastAPI%20%7C%20XGBoost-009688?logo=fastapi&logoColor=white)
![React TypeScript](https://img.shields.io/badge/Frontend-React%2018%20%7C%20TypeScript-61DAFB?logo=react&logoColor=black)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Status](https://img.shields.io/badge/Status-Active%20Development%20(W04)-2ea44f)

Dağıtık sistemlerde **güçlü veri tutarlılığı (Strong Consistency)** sağlayan, çift taraflı değiştirilemez muhasebe defteri (**Immutable Double-Entry Ledger**) ile para transferi gerçekleştiren ve makine öğrenmesi tabanlı gerçek zamanlı **Fraud Detection** uygulayan modern bir dijital cüzdan mimarisidir.

Bu proje, temel CRUD işlemlerinin ötesine geçerek üretim seviyesinde finansal mühendislik problemlerini (**double-spending, deadlock, dual-write, idempotency, fail-safe fallback ve uçtan uca gözlemlenebilirlik**) çözmek üzere 12 haftalık disiplinli bir yol haritasıyla geliştirilmektedir.

---

## Sistem Mimarisi

```mermaid
flowchart TB
    Client["React + TypeScript Frontend"] -->|REST API + JWT + Idempotency-Key + X-Correlation-ID| API["ASP.NET Core Web API (.NET 10)"]

    subgraph Core["Finansal Çekirdek & Tutarlılık"]
        API -->|1. Senkron Ön-Kontrol\nPolly Circuit Breaker + Fallback| ML["Python FastAPI ML Service\n(Fraud Scoring)"]
        API -->|2. ACID Transaction\nFOR UPDATE + Double-Entry Ledger + Outbox| DB[("PostgreSQL 16")]
    end

    subgraph Async["Olay Yönelimli Asenkron Altyapı"]
        Worker["OutboxProcessorWorker\n(FOR UPDATE SKIP LOCKED)"] -->|Okuma| DB
        Worker -->|Publisher Confirms| RMQ["RabbitMQ\n(Topic Exchange + Retry + DLQ)"]
        RMQ --> Audit["AuditLogConsumer\n(Idempotent)"]
        RMQ --> Notif["NotificationConsumer\n(Idempotent)"]
    end

    subgraph Obs["Gözlemlenebilirlik"]
        API -.->|Serilog + PII Masking| Seq["Seq Log Server"]
        Worker -.->|Correlation ID| Seq
        ML -.->|Structured JSON| Seq
    end
```

---

## Temel Finansal Mühendislik Özellikleri

- **Değiştirilemez Çift Taraflı Muhasebe (Immutable Double-Entry Ledger):** Her Deposit, Withdraw ve Transfer işlemi `ledger_entries` tablosunda tam olarak **1 `DEBIT` + 1 `CREDIT`** kaydı üretir. Kayıtlar üzerinde `UPDATE` / `DELETE` engellenmiştir; sistem genelinde `SUM(DEBIT) == SUM(CREDIT)` dengesi korunur ve **System Settlement Wallet** ile dış para giriş/çıkışları muhasebeleştirilir.
- **Deadlock Korumalı Eşzamanlılık (Pessimistic Locking):** Transferlerde cüzdan satırları `SELECT ... WHERE id = ANY(...) ORDER BY id ASC FOR UPDATE` ile deterministik sırada kilitlenir; eşzamanlı `A → B` ve `B → A` transferlerinde veritabanı deadlock riski engellenir.
- **Double-Spending Koruması & Idempotency:** Finansal mutasyon uçları zorunlu `Idempotency-Key` (UUID) başlığı ve SHA-256 payload hash doğrulaması ile korunur. Aynı anahtarla tekrarlanan istekler ikinci kez bakiye düşmez; farklı payload ile gönderilirse `422 Unprocessable Entity` döner.
- **Outbox Pattern & Güvenilir Mesajlaşma:** Dual-write problemini ortadan kaldırmak için Domain Event'ler finansal işlemle **aynı ACID transaction** içinde `outbox_messages` tablosuna yazılır. Arka plan işçisi `FOR UPDATE SKIP LOCKED` ile ölçeklenebilir şekilde mesajları okur ve **Publisher Confirms** ile RabbitMQ'ya iletir.
- **Idempotent Consumer'lar & DLQ:** `processed_messages` tablosu üzerinde `Composite PK (message_id, consumer_name)` kullanılarak At-Least-Once teslimatta her consumer'ın mesajı yalnızca bir kez işlemesi garanti edilir. Başarısız mesajlar retry politikasının ardından `wallet.dlq` kuyruğuna yönlendirilir.
- **ML Fraud Detection & Fail-Safe Fallback:** Dış HTTP çağrısı açık DB transaction ve satır kilidi **başlatılmadan önce** yapılır (`< 0.50` Onay, `0.50–0.80` Manuel İnceleme, `> 0.80` Red). ML servisi erişilemezse **Polly Circuit Breaker** devreye girer ve kural tabanlı fallback (düşük tutar onay + asenkron inceleme, yüksek tutar güvenli blok) çalışır.
- **Uçtan Uca Gözlemlenebilirlik & Güvenlik:** Tüm servisler `X-Correlation-ID` ile izlenir; Serilog ve Seq üzerinde şifre, token ve hassas alanlar otomatik olarak `***MASKED***` şeklinde maskelenir.

---

## Clean Architecture & Dizin Yapısı

Bağımlılık yönü daima dıştan içe doğrudur (**Dependency Inversion**). `DigitalWallet.Domain` katmanı **sıfır dış paket bağımlılığına** sahiptir:

```text
[ DigitalWallet.API ] ──────────────┐
        │                           │
        ▼                           ▼
[ DigitalWallet.Application ] ◄── [ DigitalWallet.Infrastructure ]
        │
        ▼
[ DigitalWallet.Domain ]  (Sıfır dış bağımlılık)
```

```text
secure-digital-wallet/
├── src/
│   ├── DigitalWallet.Domain/          # Entity, Value Object (Money), Domain Events, İş Kuralları
│   ├── DigitalWallet.Application/     # CQRS (MediatR), FluentValidation, DTO, Arayüzler
│   ├── DigitalWallet.Infrastructure/  # EF Core 10, PostgreSQL, Outbox, RabbitMQ, JWT, ML Client
│   └── DigitalWallet.API/             # Controller/Endpoints, Middleware, Serilog, Health Checks
├── tests/
│   └── DigitalWallet.Tests/           # Unit, Integration, Concurrency & Testcontainers Testleri
├── ml-service/                        # Python 3.11 + FastAPI + Scikit-learn/XGBoost Fraud Servisi
├── frontend/                          # React 18 + TypeScript + Vite + Tailwind CSS Arayüzü
├── docker/                            # Altyapı ve tam sistem Docker Compose dosyaları
├── docs/                              # Mimari, Veritabanı, API, Test ve ADR Dokümantasyonu
├── Directory.Packages.props           # Central Package Management (CPM)
├── DigitalWallet.sln
├── ROADMAP.md
├── WEEKLY-PLAN.md
└── TASKS.md
```

---

## Teknoloji Yığını

| Katman / Alan | Teknoloji & Araçlar |
| :--- | :--- |
| **Backend** | C#, ASP.NET Core Web API (.NET 10 LTS), Clean Architecture, MediatR (CQRS), FluentValidation |
| **Veritabanı & ORM** | PostgreSQL 16 (`NUMERIC(18,4)`, `TIMESTAMPTZ`, `FOR UPDATE`, `xmin`), Entity Framework Core 10 |
| **Mesajlaşma & Dayanıklılık** | RabbitMQ (`RabbitMQ.Client`), Outbox Pattern, Retry & DLQ, Polly (`Microsoft.Extensions.Http.Resilience`) |
| **Makine Öğrenmesi** | Python 3.11, FastAPI, Scikit-learn, XGBoost, Binary Classification, `pytest` |
| **Frontend** | React 18, TypeScript, Vite, Tailwind CSS |
| **Gözlemlenebilirlik** | Serilog, Seq, Structured Logging, Correlation ID, RFC 7807 `ProblemDetails`, Health Checks |
| **Test & Altyapı** | xUnit, Moq, Testcontainers (PostgreSQL & RabbitMQ), Docker, Docker Compose, Swagger/OpenAPI |

---

## Öne Çıkan Mimari Kararlar (ADR)

| Konu | Uygulanan Karar |
| :--- | :--- |
| **Negatif Bakiye Koruması** | `wallets` tablosunda `CHECK (is_system_wallet = true OR balance >= 0)` kısıtlaması (Deposit işlemlerinde System Settlement Wallet borçlanabilirken kullanıcı cüzdanları DB seviyesinde asla eksiye düşemez). |
| **Fan-Out Consumer Idempotency** | Aynı olay birden fazla consumer tarafından işlendiği için `processed_messages` tablosunda `Composite PK (message_id, consumer_name)` kullanılır. |
| **Kilitsiz Dış Ağ Çağrısı** | Veritabanı bağlantı havuzunu ve satır kilitlerini uzun süre tutmamak için `IFraudDetectionClient` HTTP çağrısı DB transaction açılmadan önce yapılır; onay sonrası kilit altında bakiye/durum yeniden doğrulanır. |
| **Sır ve Ortam Yönetimi** | Tüm hassas bilgiler `.env` (git-ignored) ve .NET User Secrets üzerinden yönetilir; repoda yalnızca `.env.example` şablonu bulunur. |

---

## Yerel Geliştirme Ortamı (Quick Start)

### Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`global.json` ile sabitlenmiştir)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 1. Ortam Değişkenlerini Hazırla
```bash
cp .env.example .env
```
*(Gerekirse `.env` içindeki yerel geliştirme şifrelerini kendi ortamına göre düzenle. `.env` dosyası `.gitignore` tarafından korunur.)*

### 2. Altyapı Servislerini Ayağa Kaldır (PostgreSQL, RabbitMQ, Seq)
```bash
docker compose --env-file .env -f docker/docker-compose.infra.yml up -d
```

### 3. Çözümü Derle ve Testleri Çalıştır
```bash
dotnet build && dotnet test
```

### Yerel Servis Adresleri

| Servis | Adres | Açıklama |
| :--- | :--- | :--- |
| **PostgreSQL 16** | `localhost:5432` | Ana ilişkisel finansal veritabanı |
| **RabbitMQ Management** | `http://localhost:15672` | Mesaj kuyrukları, exchange ve DLQ yönetim paneli |
| **Seq Log Server** | `http://localhost:5341` | Merkezi yapılandırılmış log ve Correlation ID takibi |

---

## Proje Dokümantasyonu

- [ROADMAP.md](ROADMAP.md) — H1 / H2 / H3 tüm geliştirme fazları
- [WEEKLY-PLAN.md](WEEKLY-PLAN.md) — Haftalık ve oturum bazlı detaylı uygulama planı
- [TASKS.md](TASKS.md) — Merkezi görev takip listesi
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Katman kuralları ve dağıtık sistem akışları
- [docs/DATABASE.md](docs/DATABASE.md) — Tablo şemaları, indeksler ve kısıtlamalar
- [docs/API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md) — Endpoint tanımları, örnek payload'lar ve hata kodları
- [docs/TESTING.md](docs/TESTING.md) — Unit, Integration, Concurrency ve yük testi stratejisi
- [docs/DECISIONS.md](docs/DECISIONS.md) — Mimari Karar Kayıtları (ADR)

---

## 12 Haftalık Geliştirme Takibi (GitHub Issues)

| Hafta | Kapsam | Durum | Görev Kartı |
| :--- | :--- | :--- | :--- |
| **W01** | Proje Altyapısı, Clean Architecture & Docker | ✅ Tamamlandı | [#1](https://github.com/ahmetcihan10/secure-digital-wallet/issues/1) |
| **W02** | Observability (Serilog, Seq, Correlation ID, ProblemDetails) | ✅ Tamamlandı | [#2](https://github.com/ahmetcihan10/secure-digital-wallet/issues/2) |
| **W03** | Domain Modelleme, EF Core 10 & PostgreSQL Şeması | ✅ Tamamlandı | [#3](https://github.com/ahmetcihan10/secure-digital-wallet/issues/3) |
| **W04** | JWT Auth, RBAC, Cüzdan Yönetimi & Rate Limiting (`v0.1.0-alpha`) | ✅ Tamamlandı | [#4](https://github.com/ahmetcihan10/secure-digital-wallet/issues/4) |
| **W05** | Deposit/Withdraw, Immutable Ledger & Pessimistic Locking | ⏳ Bekliyor | [#5](https://github.com/ahmetcihan10/secure-digital-wallet/issues/5) |
| **W06** | Idempotency, Double-Spending & Concurrency Testleri | ⏳ Bekliyor | [#6](https://github.com/ahmetcihan10/secure-digital-wallet/issues/6) |
| **W07** | Outbox Pattern & Background Worker | ⏳ Bekliyor | [#7](https://github.com/ahmetcihan10/secure-digital-wallet/issues/7) |
| **W08** | RabbitMQ Topolojisi, DLQ & Idempotent Consumer'lar (`v0.2.0-beta`) | ⏳ Bekliyor | [#8](https://github.com/ahmetcihan10/secure-digital-wallet/issues/8) |
| **W09** | Python ML Fraud Modeli & FastAPI Servisi | ⏳ Bekliyor | [#9](https://github.com/ahmetcihan10/secure-digital-wallet/issues/9) |
| **W10** | .NET Fraud Entegrasyonu & Circuit Breaker Fallback | ⏳ Bekliyor | [#10](https://github.com/ahmetcihan10/secure-digital-wallet/issues/10) |
| **W11** | React + TypeScript Cüzdan Arayüzü | ⏳ Bekliyor | [#11](https://github.com/ahmetcihan10/secure-digital-wallet/issues/11) |
| **W12** | Tam Docker Compose, Yük/Güvenlik Testi & Portföy Finali (`v1.0.0`) | ⏳ Bekliyor | [#12](https://github.com/ahmetcihan10/secure-digital-wallet/issues/12) |