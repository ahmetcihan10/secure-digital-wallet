# Mimari Karar Defteri (DECISIONS — ADR)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinde alınan kritik teknik kararları **ADR (Architecture Decision Record — Mimari Karar Defteri)** formatında kayıt altına alır. Amaç, "neden başka bir yol değil de bu yol seçildi?" sorusuna herkesin anlayabileceği net ve sade yanıtlar vermektir.

---

## ADR-001: .NET 10 (LTS), EF Core 10 ve Clean Architecture Seçimi

- **Durum:** Kabul Edildi
- **Tarih:** Hafta 01

### Bağlam

Finansal bir dijital cüzdan uygulaması; yüksek performans, güçlü tip güvenliği, uzun vadeli bakım kolaylığı ve iş kurallarının altyapı teknolojilerinden bağımsız biçimde test edilebilmesini gerektirir.

### Karar

Arka uç geliştirmede **.NET 10 (LTS — Uzun Süreli Destek)**, veri erişim katmanında **Entity Framework Core 10** (**ORM — Nesne-İlişkisel Eşleme**) ve kod organizasyonunda **Clean Architecture (Temiz Mimari)** kullanılmasına karar verilmiştir.

### Gerekçe

- **Uzun Süreli Kararlılık (.NET 10 LTS):** Finansal yazılımlarda sık sürüm kırılmaları istenmez. LTS sürümü uzun süre güvenlik güncellemesi ve kararlı çalışma garantisi sunar.
- **Güçlü Veri Erişimi (EF Core 10):** PostgreSQL kısıtlamaları, **Migration (Veritabanı Şema Geçişi)** yönetimi ve gerektiğinde ham **SQL (Veritabanı Sorgu Dili)** (`SELECT ... FOR UPDATE` gibi) çalıştırma esnekliğini bir arada verir.
- **Bağımsız İş Kuralları (Clean Architecture):** `Domain` katmanında sıfır dış bağımlılık kuralı sayesinde cüzdan ve muhasebe kuralları veritabanı veya mesaj kuyruğu olmadan kolayca anlaşılır, korunur ve hızlı test edilir.

### Sonuçlar ve Ödünleşimler

- **Artıları:** Yüksek okunabilirlik, kolay test edilebilirlik ve temiz katman sınırları.
- **Dikkat Edilmesi Gerekenler:** Küçük projelere göre başlangıçta biraz daha fazla klasör ve arayüz tanımı gerektirir; ancak proje büyüdükçe karmaşıklığı kontrol altında tutar.

---

## ADR-002: Pessimistic Locking ve Immutable Double-Entry Ledger Tasarımı

- **Durum:** Kabul Edildi
- **Tarih:** Hafta 01

### Bağlam

Dijital cüzdanlarda iki büyük finansal risk vardır:
1. Aynı anda gelen paralel transfer isteklerinin bakiyeyi iki kez harcaması (**Double-Spend — Çift Harcama**) veya ters yönlü iki transferin birbirini kilitlemesi (**Deadlock — Kilitlenme**).
2. Sadece tek bir `balance` sütununun güncellenmesi durumunda geçmişte bir tutarsızlık olduğunda paranın nereden gelip nereye gittiğinin kanıtlanamaması.

### Karar

1. Bakiye değiştiren tüm işlemlerde **Pessimistic Locking (Kötümser Kilitleme)** (`SELECT ... FOR UPDATE`) kullanılacak ve birden fazla cüzdan kilitlenirken her zaman deterministik `ORDER BY id ASC` (kimlik numarasına göre küçükten büyüğe) sırası izlenecektir.
2. Tüm para hareketleri **Immutable Double-Entry Ledger (Sonradan Değiştirilemeyen Çift Kayıtlı Muhasebe Defteri)** yapısıyla `ledger_entries` tablosuna yazılacak; bu tabloda hiçbir satır güncellenmeyecek veya silinmeyecektir.
3. Para yatırma ve çekme işlemlerinin muhasebe karşılığını sağlamak için bir **System Settlement Wallet (Sistem Takas Cüzdanı)** tanımlanacak ve `wallets` tablosunda şu kısıt uygulanacaktır:
   ```sql
   CHECK (is_system_wallet = true OR balance >= 0)
   ```

### Gerekçe

- **Neden Pessimistic Locking?** Yüksek çekişmeli aynı cüzdan işlemlerinde iyimser kilitleme (**Optimistic Locking**) çok sayıda yeniden deneme hatasına yol açar. Kötümser kilitleme satırı işlem bitene kadar güvenle korur ve çift harcamayı kesin olarak önler.
- **Neden `ORDER BY id ASC`?** A->B ve B->A transferleri aynı anda geldiğinde her iki işlem de önce küçük `id`'li cüzdanı kilitler. Böylece iki işlemin birbirinin kilidini beklemesi (Deadlock) matematiksel olarak engellenir.
- **Neden Immutable Double-Entry Ledger ve `CHECK` Kısıtı?** Her transferde çıkan tutar (borç) ile giren tutar (alacak) eşleşir; tam denetim izi oluşur. Sistem takas cüzdanına negatif bakiye izni verilmesi, dış dünyadan sisteme giren paranın muhasebe denkliğini bozmadan kaydedilmesini sağlarken, tüm kullanıcı cüzdanlarının negatif bakiyeye düşmesini veritabanı düzeyinde kesin olarak yasaklar.

### Sonuçlar ve Ödünleşimler

- **Artıları:** Finansal doğruluk en üst düzeydedir; çift harcama ve kilitlenme riski ortadan kalkar; her kuruş geriye dönük kanıtlanabilir.
- **Dikkat Edilmesi Gerekenler:** Kilitleme süresini kısa tutmak için veritabanı işlemi içinde dış ağ çağrısı yapılmamalıdır (bkz. ADR-003).

---

## ADR-003: Outbox Pattern, RabbitMQ Tekil Tüketim ve Senkron Fraud Detection

- **Durum:** Kabul Edildi
- **Tarih:** Hafta 01

### Bağlam

Dağıtık bir cüzdan mimarisinde üç kritik zorluk ortaya çıkar:
1. Veritabanı işlemi başarılı olup **RabbitMQ (Mesaj Aracısı)** bağlantısı o anda koparsa olay kaybolur (çift yazma sorunu — Dual Write).
2. Mesaj kuyruğu aynı olayı nadiren iki kez teslim ederse tüketici servis aynı bildirimi veya işlemi tekrarlayabilir.
3. Şüpheli işlemleri engellemek için Python **ML (Makine Öğrenmesi)** servisine sorulması gerekir; ancak bu çağrı veritabanı kilidi açıkken yapılırsa sistem yavaşlar ve ML servisi çökerse tüm cüzdan durabilir.

### Karar

1. **Outbox Pattern (Giden Kutusu Deseni):** Olaylar doğrudan RabbitMQ'ya değil, finansal işlemle aynı **ACID (Veritabanı Güvenilirlik İlkeleri)** işlemi içinde `outbox_messages` tablosuna yazılacaktır. Arka plan işçisi bu kayıtları `FOR UPDATE SKIP LOCKED` sorgusuyla okuyup RabbitMQ'ya yayınlayacaktır.
2. **Tekil Tüketim (`processed_messages`):** RabbitMQ tüketicileri işledikleri her mesajı `processed_messages` tablosuna **Composite PK (Birleşik Birincil Anahtar: `message_id, consumer_name`)** ile kaydedecek; kalıcı hatalı mesajlar **DLQ (Dead Letter Queue — Ölü Mektup Kuyruğu)** kuyruğuna yönlendirilecektir.
3. **Senkron Fraud Detection (Dolandırıcılık Tespiti) + Polly Dayanıklılık:** Python FastAPI ML servisine yapılan senkron **HTTP (Web İletişim Protokolü)** çağrısı **veritabanı işlemi ve satır kilidi açılmadan önce** yapılacaktır. Bu çağrı **Polly** kütüphanesinin zaman aşımı, **Circuit Breaker (Devre Kesici)** ve **Fallback (Yedek Plan)** politikalarıyla korunacaktır.

### Gerekçe

- **`FOR UPDATE SKIP LOCKED` ile Outbox:** Birden fazla arka plan işçisi paralel çalışsa bile her işçi başka bir işçinin kilitlediği satırı beklemeden atlayıp sıradaki boş mesajı alır. Olay kaybı yaşanmaz ve darboğaz oluşmaz.
- **Composite PK ile Tekil Tüketim:** Aynı olayı farklı tüketiciler (örn. bildirim ve raporlama) bağımsız olarak işleyebilirken, aynı tüketicinin aynı mesajı ikinci kez işlemesi veritabanı garantisiyle engellenir.
- **DB İşlemi Öncesi Senkron Fraud + Circuit Breaker / Fallback:** Dolandırıcılık kontrolünün işlem tamamlanmadan önce yapılması şüpheli para çıkışını anında durdurur. Çağrının veritabanı işlemi açılmadan önce yapılması PostgreSQL satır kilitlerinin ağ gecikmesi yüzünden uzun süre tutulmasını önler. ML servisi arızalanırsa devre kesici gereksiz beklemeleri keser ve yedek plan (örn. düşük tutarlarda kontrollü izin veya güvenli kural tabanlı karar + `fraud_logs` kaydı) sayesinde sistem tamamen kilitlenmez.

### Sonuçlar ve Ödünleşimler

- **Artıları:** Veri kaybı olmadan olay iletimi, yüksek veritabanı performansı ve dış servis arızalarına karşı dirençli çalışma.
- **Dikkat Edilmesi Gerekenler:** Olayların RabbitMQ'ya aktarılması milisaniyeler/saniyeler düzeyinde **Eventual Consistency (Nihai Tutarlılık)** ile gerçekleşir; çekirdek bakiye ve muhasebe ise her zaman anında ve kesin olarak tutarlıdır.
