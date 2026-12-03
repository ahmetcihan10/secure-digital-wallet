# API Dokümantasyonu (API-DOCUMENTATION)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinin **API (Uygulama Programlama Arayüzü)** uç noktalarını (**Endpoint**) tanımlamak için hazırlanmış temiz bir şablondur.

> **Durum:** Taslak Şablon — Uç noktaların kesin istek/yanıt gövdeleri ve örnekleri Faz 2 ve Faz 3 geliştirme haftalarında doldurulacaktır.

---

## 1. Genel Kurallar ve Standartlar

- **Temel Adres (Base URL):** `/api/v1`
- **Veri Biçimi:** Tüm istek ve yanıtlar `application/json` (UTF-8) formatındadır.
- **Kimlik Doğrulama:** Korumalı uç noktalar `Authorization: Bearer <token>` başlığında **JWT (JSON Web Token — Dijital Kimlik Kartı)** bekler.
- **İzlenebilirlik Başlığı:** İstemci `X-Correlation-Id` (**Correlation ID — İlişkilendirme Kimliği**) gönderebilir; gönderilmezse sunucu otomatik üretir ve yanıt başlığında geri döner.
- **Tekrarlı İstek Koruması Başlığı:** Para değiştiren işlemlerde (`POST /transactions/...`) `Idempotency-Key` (**Idempotency — Aynı İsteğin Tekrarlanmasına Karşı Koruma**) başlığı zorunludur.

### Standart Hata Yanıtı (`ProblemDetails` — Standart Hata Formatı)

Tüm hatalar tek tip ve anlaşılır bir formatta döndürülür:

```json
{
  "type": "https://wallet.local/errors/insufficient-balance",
  "title": "Yetersiz bakiye",
  "status": 422,
  "detail": "Cüzdan bakiyesi bu işlem için yeterli değil.",
  "correlationId": "00000000-0000-0000-0000-000000000000"
}
```

### Sık Kullanılan HTTP Durum Kodları

| Kod | Anlamı | Kullanım Yeri |
| --- | --- | --- |
| `200 OK` | Başarılı | Sorgulama veya mevcut işlemin sonucunu döndürme |
| `201 Created` | Oluşturuldu | Yeni kullanıcı, cüzdan veya finansal işlem kaydı |
| `400 Bad Request` | Geçersiz İstek | Eksik alan, negatif tutar veya biçim hatası |
| `401 Unauthorized` | Kimlik Doğrulanmadı | Eksik veya süresi dolmuş JWT |
| `403 Forbidden` | Yetkisiz Erişim | Başka bir kullanıcının cüzdanına erişim denemesi |
| `409 Conflict` | Çakışma | Aynı `Idempotency-Key` ile farklı içerik veya mükerrer e-posta |
| `422 Unprocessable Entity` | İş Kuralı İhlali | Yetersiz bakiye veya dolandırıcılık reddi |
| `500 Internal Server Error` | Sunucu Hatası | Beklenmeyen sistem hatası |

---

## 2. Auth (Kimlik Doğrulama) Uç Noktaları

| Yöntem | Yol | Yetki | Açıklama | Durum |
| --- | --- | --- | --- | --- |
| `POST` | `/api/v1/auth/register` | Herkese Açık | Yeni kullanıcı hesabı oluşturur. | Planlandı |
| `POST` | `/api/v1/auth/login` | Herkese Açık | E-posta ve parola doğrulayıp erişim anahtarı (JWT) verir. | Planlandı |
| `POST` | `/api/v1/auth/refresh` | Herkese Açık | Süresi dolan erişim anahtarını yeniler. | Planlandı |
| `GET` | `/api/v1/auth/me` | JWT Gerekli | Oturum açmış kullanıcının profil bilgilerini döner. | Planlandı |

### Örnek Şablon (`POST /api/v1/auth/login`)

- **İstek Gövdesi (Taslak):**
  ```json
  {
    "email": "ornek@eposta.com",
    "password": "********"
  }
  ```
- **Yanıt Gövdesi (Taslak):**
  ```json
  {
    "accessToken": "<jwt-token>",
    "expiresAt": "2026-01-01T12:00:00Z"
  }
  ```

---

## 3. Wallet (Cüzdan) Uç Noktaları

| Yöntem | Yol | Yetki | Açıklama | Durum |
| --- | --- | --- | --- | --- |
| `POST` | `/api/v1/wallets` | JWT Gerekli | Kullanıcı için yeni bir cüzdan oluşturur. | Planlandı |
| `GET` | `/api/v1/wallets` | JWT Gerekli | Kullanıcının sahip olduğu tüm cüzdanları listeler. | Planlandı |
| `GET` | `/api/v1/wallets/{walletId}` | JWT Gerekli | Belirtilen cüzdanın güncel bakiye ve durum detayını döner. | Planlandı |

### Örnek Şablon (`POST /api/v1/wallets`)

- **İstek Gövdesi (Taslak):**
  ```json
  {
    "currency": "TRY"
  }
  ```
- **Yanıt Gövdesi (Taslak):**
  ```json
  {
    "id": "00000000-0000-0000-0000-000000000000",
    "currency": "TRY",
    "balance": 0.00,
    "status": "Active"
  }
  ```

---

## 4. Transaction (Finansal İşlem) Uç Noktaları

> **Önemli:** Para hareketi yaratan tüm `POST` uç noktaları `Idempotency-Key` başlığı gerektirir ve veritabanı kilidi açılmadan önce **Fraud Detection (Dolandırıcılık Tespiti)** kontrolünden geçer.

| Yöntem | Yol | Yetki | Zorunlu Başlık | Açıklama | Durum |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/api/v1/transactions/deposit` | JWT Gerekli | `Idempotency-Key` | Sistem takas cüzdanı karşılığıyla cüzdana para yatırır. | Planlandı |
| `POST` | `/api/v1/transactions/withdraw` | JWT Gerekli | `Idempotency-Key` | Cüzdandan para çeker (bakiye yeterliliği kontrol edilir). | Planlandı |
| `POST` | `/api/v1/transactions/transfer` | JWT Gerekli | `Idempotency-Key` | İki cüzdan arasında atomik ve kilitli para transferi yapar. | Planlandı |
| `GET` | `/api/v1/transactions` | JWT Gerekli | — | Kullanıcının geçmiş işlemlerini sayfalı olarak listeler. | Planlandı |
| `GET` | `/api/v1/transactions/{transactionId}` | JWT Gerekli | — | Tek bir işlemin detayını ve muhasebe özetini döner. | Planlandı |

### Örnek Şablon (`POST /api/v1/transactions/transfer`)

- **Başlıklar:**
  - `Authorization: Bearer <jwt-token>`
  - `Idempotency-Key: <benzersiz-uuid>`
  - `X-Correlation-Id: <istege-bagli-izleme-id>`
- **İstek Gövdesi (Taslak):**
  ```json
  {
    "sourceWalletId": "00000000-0000-0000-0000-000000000001",
    "targetWalletId": "00000000-0000-0000-0000-000000000002",
    "amount": 250.00,
    "currency": "TRY",
    "description": "Kira paylaşımı"
  }
  ```
- **Yanıt Gövdesi (Taslak):**
  ```json
  {
    "transactionId": "00000000-0000-0000-0000-000000000099",
    "status": "Completed",
    "amount": 250.00,
    "currency": "TRY",
    "createdAt": "2026-01-01T12:05:00Z"
  }
  ```
