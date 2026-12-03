# Güvenli Dijital Cüzdan Mimarisi

Bu proje; finansal tutarlılığı, veri bütünlüğünü ve yüksek eşzamanlılık güvenliğini merkeze alan, üretim ortamı standartlarında bir **Dijital Cüzdan** uygulaması geliştirmek amacıyla hazırlanmıştır.

Proje boyunca yalnızca çalışan bir uygulama değil; aynı zamanda **ACID (Atomiklik, Tutarlılık, İzolasyon ve Kalıcılık — Veritabanı Güvenilirlik İlkeleri)** uyumlu, **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** destekli, **Immutable Ledger (Sonradan Değiştirilemeyen Muhasebe Defteri)** tabanlı ve yapay zekâ destekli **Fraud Detection (Dolandırıcılık Tespiti)** içeren bir dağıtık sistem mimarisi inşa edilmektedir.

## Proje Özeti

Güvenli Dijital Cüzdan Mimarisi, kullanıcıların hesap oluşturabildiği, cüzdan yönetebildiği, para yatırabildiği, çekebildiği ve diğer kullanıcılara güvenli biçimde para transferi yapabildiği bir finansal sistemdir.

Temel hedefler:

- **Sıfır Bakiye Kaybı ve Çift Harcama Koruması:** Eşzamanlı gelen transfer isteklerinde bakiyenin eksiye düşmesini veya iki kez harcanmasını **Pessimistic Locking (Kötümser Kilitleme)** ile engellemek.
- **Kilitlenme Önleme:** Birden fazla cüzdanın dahil olduğu işlemlerde deterministik (her seferinde aynı sırayı izleyen) kilitleme ile **Deadlock (Kilitlenme)** riskini ortadan kaldırmak.
- **Denetlenebilir Muhasebe:** Her para hareketini **Double-Entry Ledger (Çift Kayıtlı Muhasebe Defteri)** mantığıyla kalıcı ve değiştirilemez biçimde kaydetmek.
- **Güvenilir Olay İletimi:** Veritabanı işlemi ile mesaj kuyruğu arasındaki veri kaybı riskini **Outbox Pattern (Giden Kutusu Deseni)** kullanarak çözmek.
- **Anlık Risk Kontrolü:** Şüpheli işlemleri veritabanı kilidi açılmadan önce makine öğrenmesi servisiyle denetlemek ve servis kesintilerinde **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)** ile sistemi ayakta tutmak.

## Teknoloji Yığını

| Alan | Teknoloji | Kullanım Amacı |
| --- | --- | --- |
| **Backend (Arka Uç)** | .NET 10 (LTS — Uzun Süreli Destek) & ASP.NET Core | Ana **API (Uygulama Programlama Arayüzü)** ve iş mantığı |
| **Veri Erişimi** | Entity Framework Core 10 (**ORM — Nesne-İlişkisel Eşleme**) | Veritabanı modelleme ve **Migration (Veritabanı Şema Geçişi)** yönetimi |
| **Veritabanı** | PostgreSQL | Finansal veriler, muhasebe defteri ve giden kutusu kayıtları |
| **Mesaj Kuyruğu** | **RabbitMQ (Mesaj Aracısı)** | Servisler arası asenkron olay iletimi ve **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** yönetimi |
| **Yapay Zekâ / Risk** | Python + FastAPI (**ML — Makine Öğrenmesi**) | Gerçek zamanlı dolandırıcılık risk skoru hesaplama |
| **Frontend (Ön Yüz)** | React + TypeScript | Kullanıcı dostu web arayüzü |
| **Loglama ve İzleme** | Serilog + Seq | **Correlation ID (İlişkilendirme Kimliği)** destekli merkezi log takibi |
| **Dayanıklılık** | Polly | Tekrar deneme, devre kesici ve zaman aşımı politikaları |
| **Altyapı ve Test** | **Docker (Konteyner Platformu)** & **Testcontainers (Test Konteynerleri)** | Yerel geliştirme ortamı ve gerçekçi entegrasyon testleri |

## Klasör Yapısı

Aşağıdaki yapı, proje tamamlandığında ulaşılacak hedef dizin düzenini göstermektedir:

```text
secure-digital-wallet/
├── docs/                        # Mimari, veritabanı, API, test, karar ve sözlük dokümanları
│   ├── GLOSSARY.md              # Teknik terimler sözlüğü
│   ├── ARCHITECTURE.md          # Temiz mimari ve dağıtık sistem akışı
│   ├── DATABASE.md              # Veritabanı tabloları ve bütünlük kuralları
│   ├── API-DOCUMENTATION.md     # Uç nokta şablonu ve standartlar
│   ├── TESTING.md               # Test stratejisi ve senaryoları
│   └── DECISIONS.md             # Mimari karar defteri (ADR)
├── src/                         # .NET 10 arka uç kaynak kodları (Clean Architecture)
│   ├── Wallet.Domain/           # İş kuralları ve varlıklar (sıfır dış bağımlılık)
│   ├── Wallet.Application/      # Kullanım senaryoları ve arayüzler
│   ├── Wallet.Infrastructure/   # PostgreSQL, RabbitMQ, ML istemcisi, Outbox işçisi
│   └── Wallet.Api/              # HTTP uç noktaları ve ara yazılımlar
├── tests/                       # Birim, entegrasyon ve eşzamanlılık testleri
├── ml-service/                  # Python FastAPI dolandırıcılık tespit servisi
├── frontend/                    # React + TypeScript kullanıcı arayüzü
├── docker-compose.yml           # PostgreSQL, RabbitMQ, Seq ve servis tanımları (planlanan)
├── .editorconfig                # Kod biçimlendirme ve isimlendirme kuralları
├── .gitignore                   # Git takip dışı dosya kuralları
├── global.json                  # .NET 10 SDK sürüm sabitlemesi
├── README.md                    # Proje ana tanıtım belgesi
├── ROADMAP.md                   # 6 fazlı (12 haftalık) yol haritası
├── WEEKLY-PLAN.md               # Haftalık plan özeti
└── TASKS.md                     # Merkezi görev takip listesi
```

## Kurulum

> **Not:** Proje şu anda **Hafta 1 (Proje Kurulumu ve Dokümantasyon)** aşamasındadır. Aşağıdaki kurulum adımları ilerleyen haftalarda kod ve konteyner dosyaları eklendikçe güncellenecektir.

### Ön Koşullar

- .NET 10 SDK (`global.json` içinde `10.0.100` sabitlenmiştir)
- Docker Desktop (PostgreSQL, RabbitMQ ve Seq konteynerleri için)
- Python 3.11+ (ML dolandırıcılık servisi için)
- Node.js 20+ (React + TypeScript ön yüzü için)
- **Git (Sürüm Kontrol Sistemi)**

### Kurulum Adımları (Planlanan)

1. **Repository (Kod Deposu)** klonlanır:
   ```bash
   git clone <depo-adresi>
   cd secure-digital-wallet
   ```
2. Örnek ortam değişkenleri kopyalanır:
   ```bash
   cp .env.example .env
   ```
3. Altyapı servisleri (PostgreSQL, RabbitMQ, Seq) Docker ile ayağa kaldırılır:
   ```bash
   docker compose up -d
   ```
4. .NET 10 API, Python FastAPI ML servisi ve React ön yüzü yerel ortamda başlatılır.

## Dokümantasyon Rehberi

Projedeki teknik kavramları, kararları ve planları aşağıdaki belgelerden takip edebilirsiniz:

- [Terimler Sözlüğü](docs/GLOSSARY.md) — Tüm teknik kavramların günlük hayattan benzetmeli sade açıklamaları
- [Yol Haritası](ROADMAP.md) — 6 fazlı ve 12 haftalık büyük resim
- [Haftalık Plan](WEEKLY-PLAN.md) — Hafta 1–12 özet ilerleme planı
- [Görev Takibi](TASKS.md) — Aktif ve bekleyen görevlerin merkezi listesi
- [Sistem Mimarisi](docs/ARCHITECTURE.md) — Katmanlar, bağımlılık yönü ve sistem akışı
- [Veritabanı Tasarımı](docs/DATABASE.md) — Tablolar ve bütünlük kuralları
- [API Dokümantasyonu](docs/API-DOCUMENTATION.md) — Uç nokta şablonu
- [Test Stratejisi](docs/TESTING.md) — Birim, entegrasyon, eşzamanlılık ve dayanıklılık testleri
- [Mimari Karar Defteri](docs/DECISIONS.md) — Önemli teknik seçimlerin gerekçeleri
