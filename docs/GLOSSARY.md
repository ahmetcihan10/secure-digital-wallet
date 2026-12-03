# Terimler Sözlüğü (GLOSSARY)

Bu sözlük, **Güvenli Dijital Cüzdan Mimarisi** projesinde sıkça karşılaşacağınız İngilizce teknik terimleri, yeni başlayan birinin kolayca anlayabileceği günlük hayat benzetmeleriyle sade Türkçe olarak açıklar.

| İngilizce Terim | Türkçe Karşılığı | Sade Açıklama ve Günlük Hayat Benzetmesi |
| --- | --- | --- |
| **Repository** | Kod Deposu | Projenin tüm dosyalarını ve geçmiş değişiklik kayıtlarını bir arada saklayan, düzenli bir evrak arşivi dolabı gibi çalışan ana klasördür. |
| **Branch** | Dal | Ana projeyi bozmadan yeni özellikler denemenizi sağlayan, bir taslak defterin ayrı bir sayfası gibi çalışan bağımsız geliştirme koludur. |
| **Commit** | Değişiklik Kaydı | Yaptığınız değişiklikleri kısa bir notla birlikte tarihe mühürleyen, bir oyundaki kayıt noktası (save point) gibi geri dönülebilir anlık fotoğraftır. |
| **Clean Architecture** | Temiz Mimari | İş kurallarını teknoloji detaylarından ayırıp katmanlara bölen, bir evin taşıyıcı kolonlarını duvar boyasından bağımsız tutmaya benzeyen yazılım tasarım yaklaşımıdır. |
| **ACID** | Veritabanı Güvenilirlik İlkeleri (Atomiklik, Tutarlılık, İzolasyon, Kalıcılık) | Bir para transferinin ya eksiksiz tamamlanmasını ya da hiç olmamış gibi geri alınmasını garantileyen, noter huzurunda yapılan kusursuz bir tapu devrine benzeyen kurallar bütünüdür. |
| **Pessimistic Locking** | Kötümser Kilitleme | Başka bir işlemin aynı kaydı değiştirmesini önlemek için veriyi okurken hemen kilitleyen, deneme kabinine girerken kapıyı içeriden kilitlemeye benzeyen güvenlik yöntemidir. |
| **Deadlock** | Kilitlenme | İki işlemin birbirinin elindeki kilidi bırakmasını sonsuza kadar beklemesiyle oluşan, dar bir koridorda karşılaşıp ikisinin de yana çekilmediği iki kişinin durumuna benzeyen tıkanmadır. |
| **Double-Entry Ledger** | Çift Kayıtlı Muhasebe Defteri | Her para hareketinde paranın nereden çıkıp nereye girdiğini iki satırla (borç ve alacak) eşleştiren, kasadaki her kuruşun hesabını veren klasik bakkal veresiye ve kasa defterinin kurallı halidir. |
| **Immutable** | Sonradan Değiştirilemeyen | Bir kez yazıldıktan sonra silinemeyen veya üzeri karalanamayan, yanlışlık olduğunda sadece yeni bir düzeltme satırı eklenen noter onaylı resmi defter kaydı özelliğidir. |
| **Idempotency** | Aynı İsteğin Tekrarlanmasına Karşı Koruma | Aynı isteğin internet kopması veya çift tıklama nedeniyle birden fazla kez gelmesine rağmen işlemin yalnızca bir kez uygulanmasını sağlayan, asansör düğmesine beş kez basılsa da asansörün sadece bir kez çağrılmasına benzeyen özelliktir. |
| **Outbox Pattern** | Giden Kutusu Deseni | Gönderilecek mesajları önce veritabanındaki güvenli bir bekleme tablosuna kaydedip sonra kuyruğa aktaran, mektupları postacı gelene kadar masadaki "gönderilecekler" kutusunda bekletmeye benzeyen yöntemdir. |
| **RabbitMQ** | Mesaj Aracısı (Kuyruk Sistemi) | Servisler arasındaki bildirim ve görev mesajlarını sıraya koyup güvenle ileten, gönderici ile alıcı arasında çalışan düzenli bir postane merkezidir. |
| **DLQ** | Ölü Mektup Kuyruğu (Dead Letter Queue) | Defalarca denenmesine rağmen işlenemeyen hatalı mesajların sistemin akışını tıkamadan inceleme için ayrıldığı, adresi bulunamayan kargoların bekletildiği özel iade rafıdır. |
| **Fraud Detection** | Dolandırıcılık Tespiti | Olağan dışı tutar, sıklık veya davranış gösteren şüpheli işlemleri analiz edip engelleyen, bankanın şüpheli kart harcamasında sizi hemen arayan güvenlik ekibine benzeyen mekanizmadır. |
| **Circuit Breaker** | Devre Kesici | Arızalanan bir dış servise boş yere istek göndermeyi geçici olarak durduran, kısa devre olduğunda evin tesisatını korumak için atan elektrik sigortasına benzeyen koruma desenidir. |
| **Fallback** | Yedek Plan | Ana servis yanıt vermediğinde sistemin tamamen çökmesi yerine güvenli bir alternatif davranış sergilemesini sağlayan, elektrik kesildiğinde devreye giren acil durum jeneratörüdür. |
| **Correlation ID** | İlişkilendirme Kimliği | Bir kullanıcının başlattığı isteğin geçtiği tüm servislerde aynı numarayla izlenmesini sağlayan, bir kargonun tüm şubelerde aynı takip numarasıyla taranmasına benzeyen benzersiz etikettir. |
| **ADR** | Mimari Karar Defteri (Architecture Decision Record) | Projede alınan önemli teknik kararları, nedenlerini ve sonuçlarını kayıt altına alan, bir şirketin yönetim kurulu karar defterine benzeyen yazılı geçmiş kaydıdır. |
