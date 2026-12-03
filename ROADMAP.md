# Yol Haritası (ROADMAP)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinin 12 haftalık geliştirme sürecini **6 Faz** ve **2 Ana Dönem (H1 ve H2)** altında özetler.

Her faz, bir önceki fazın sağlam temeli üzerine kurulur. Amaç; önce hatasız çalışan çekirdek finansal motoru inşa etmek, ardından dağıtık mesajlaşma, yapay zekâ destekli güvenlik ve kullanıcı arayüzü ile sistemi uçtan uca tamamlamaktır.

## Genel Zaman Çizelgesi

| Dönem | Faz | Hafta | Odak Alanı |
| --- | --- | --- | --- |
| **H1 (1. Yarı Dönem)** | Faz 1 | Hafta 1 – 2 | Proje Altyapısı, Dokümantasyon ve Temel Mimari |
| **H1 (1. Yarı Dönem)** | Faz 2 | Hafta 3 – 4 | Veritabanı, Kimlik Doğrulama ve Cüzdan Yönetimi |
| **H1 (1. Yarı Dönem)** | Faz 3 | Hafta 5 – 6 | Çift Kayıtlı Muhasebe, Kilitleme ve Eşzamanlılık |
| **H2 (2. Yarı Dönem)** | Faz 4 | Hafta 7 – 8 | Giden Kutusu Deseni ve Güvenilir Mesajlaşma |
| **H2 (2. Yarı Dönem)** | Faz 5 | Hafta 9 – 10 | Makine Öğrenmesi ile Dolandırıcılık Tespiti ve Dayanıklılık |
| **H2 (2. Yarı Dönem)** | Faz 6 | Hafta 11 – 12 | Kullanıcı Arayüzü, Gözlemlenebilirlik ve Son Doğrulama |

---

## H1 — Çekirdek Finansal Mimari ve Güvenli Cüzdan (Hafta 1–6)

İlk yarı dönemde, sistemin kalbi olan finansal doğruluk ve veri tutarlılığı mekanizmaları eksiksiz biçimde kurulur.

### Faz 1: Proje Altyapısı, Dokümantasyon ve Temel Mimari (Hafta 1–2)

- **Hedef:** Standartlara uygun **Repository (Kod Deposu)** düzeni, anlaşılır dokümantasyon merkezi ve **Clean Architecture (Temiz Mimari)** katman iskeletini kurmak.
- **Ana Çıktılar:**
  - `.gitignore`, `.editorconfig`, `global.json` kök yapılandırmaları
  - Proje dokümantasyon seti (sözlük, mimari, veritabanı, API, test, karar defteri)
  - .NET 10 **Solution (Çözüm)** yapısı (`Domain`, `Application`, `Infrastructure`, `API`, `Tests`)
  - **Docker Compose (Çoklu Konteyner Yöneticisi)** ile PostgreSQL, **RabbitMQ (Mesaj Aracısı)** ve Seq yerel ortamı

### Faz 2: Veritabanı, Kimlik Doğrulama ve Cüzdan Yönetimi (Hafta 3–4)

- **Hedef:** Güvenli kullanıcı kaydı/girişi ve kısıtlamalarla korunan cüzdan yönetimini hayata geçirmek.
- **Ana Çıktılar:**
  - Entity Framework Core 10 ile veritabanı şeması ve **Migration (Veritabanı Şema Geçişi)** dosyaları
  - **JWT (JSON Web Token — Dijital Kimlik Kartı)** tabanlı kimlik doğrulama ve yetkilendirme
  - Cüzdan oluşturma, bakiye sorgulama ve **System Settlement Wallet (Sistem Takas Cüzdanı)** tanımı
  - Veritabanı düzeyinde negatif bakiye engelleyen `CHECK` kısıtı

### Faz 3: Çift Kayıtlı Muhasebe, Kilitleme ve Eşzamanlılık (Hafta 5–6)

- **Hedef:** Aynı anda yüzlerce istek gelse dahi tek kuruş hata yapmayan para hareketi motorunu geliştirmek.
- **Ana Çıktılar:**
  - **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)** ile para yatırma, çekme ve transfer işlemleri
  - **Pessimistic Locking (Kötümser Kilitleme)** ve deterministik sıralama ile **Deadlock (Kilitlenme)** önleme
  - **Idempotency (Aynı İsteğin Tekrarlanmasına Karşı Koruma)** mekanizması
  - **Testcontainers (Test Konteynerleri)** ile çift harcama ve eşzamanlılık testleri

---

## H2 — Dağıtık Sistemler, Yapay Zekâ ve Kullanıcı Arayüzü (Hafta 7–12)

İkinci yarı dönemde, güvenli finansal çekirdek diğer servislerle asenkron olarak konuşan, şüpheli işlemleri yakalayan ve modern bir arayüze sahip uçtan uca bir ürüne dönüştürülür.

### Faz 4: Giden Kutusu Deseni ve Güvenilir Mesajlaşma (Hafta 7–8)

- **Hedef:** Finansal işlem gerçekleştiğinde oluşan olayların mesaj kuyruğuna kayıpsız ve tekil biçimde iletilmesini sağlamak.
- **Ana Çıktılar:**
  - **Outbox Pattern (Giden Kutusu Deseni)** tablosu ve `FOR UPDATE SKIP LOCKED` kullanan arka plan yayınlayıcısı
  - RabbitMQ üzerinden olay yayını ve tüketici servisleri
  - `processed_messages` tablosu ile tekrarlı mesaj işlemenin önlenmesi
  - Hatalı mesajlar için **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** yönetimi

### Faz 5: Makine Öğrenmesi ile Dolandırıcılık Tespiti ve Dayanıklılık (Hafta 9–10)

- **Hedef:** Şüpheli işlemleri gerçekleşmeden önce tespit etmek ve dış servis arızalarında sistemin çökmesini engellemek.
- **Ana Çıktılar:**
  - Python FastAPI tabanlı **Fraud Detection (Dolandırıcılık Tespiti)** servisi ve risk puanlama modeli
  - Veritabanı işlemi açılmadan önce senkron **HTTP (Web İletişim Protokolü)** risk kontrolü
  - Polly ile **Circuit Breaker (Devre Kesici)**, zaman aşımı ve **Fallback (Yedek Plan)** kuralları
  - `fraud_logs` tablosunda tüm risk değerlendirmelerinin denetim kaydı

### Faz 6: Kullanıcı Arayüzü, Gözlemlenebilirlik ve Son Doğrulama (Hafta 11–12)

- **Hedef:** Son kullanıcının tüm akışları kolayca kullanabileceği web arayüzünü sunmak ve sistemin tamamını izlenebilir hale getirmek.
- **Ana Çıktılar:**
  - React + TypeScript ile giriş, cüzdan özeti, para transferi ve işlem geçmişi ekranları
  - **Correlation ID (İlişkilendirme Kimliği)** ile uçtan uca Seq merkezi log takibi
  - Kapsamlı uçtan uca doğrulama, performans gözden geçirmesi ve proje teslimi
