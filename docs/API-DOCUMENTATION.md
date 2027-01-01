# API Dokümantasyonu (API-DOCUMENTATION)

Bu belge, **Güvenli Dijital Cüzdan Mimarisi** projesinin **API (Uygulama Programlama Arayüzü)** uç noktalarını (**Endpoint**), kimlik doğrulama ve yetkilendirme kurallarını, hız sınırlarını ve örnek istek/yanıt gövdelerini sade Türkçe ile açıklar.

> **Durum:** Week 04 itibarıyla Kimlik Doğrulama (`Auth`) ve Cüzdan (`Wallets`) uç noktaları aktiftir; Finansal İşlem (`Transactions`) uç noktaları Week 05–06 kapsamında geliştirilecektir.

---

## 1. Genel Kurallar, Güvenlik ve Standartlar

- **Temel Adres (Base URL):** `/api/v1`
- **Veri Biçimi:** Tüm istek ve yanıtlar `application/json` (UTF-8), hata yanıtları ise RFC 7807 uyumlu `application/problem+json` formatındadır.
- **Kimlik Doğrulama (Authentication):** Korumalı uç noktalar `Authorization: Bearer <token>` başlığında **JWT (JSON Web Token — Dijital Kimlik Kartı)** bekler.
- **Rol Tabanlı Yetkilendirme (RBAC — Role-Based Access Control):**
  - `ActiveUser`: Kimliği doğrulanmış `User` veya `Admin` rollerini gerektirir.
  - `AdminOnly`: Yalnızca `Admin` rolünü gerektirir.
- **İzlenebilirlik Başlığı:** İstemci `X-Correlation-ID` (**Correlation ID — İlişkilendirme Kimliği**) gönderebilir; gönderilmezse sunucu otomatik üretir ve yanıt başlığında geri döner.
- **İstek Hız Sınırlama (Rate Limiting):**
  - `auth` politikası: IP bazlı, sabit pencere (**Fixed Window**) — varsayılan **60 saniyede 10 istek**.
  - `api` politikası: Oturum açıksa `UserId`, aksi halde IP bazlı — varsayılan **60 saniyede 100 istek**.
  - `/health` uç noktası hız sınırı dışındadır.
  - Limit aşıldığında `429 Too Many Requests` durum kodu, saniye cinsinden `Retry-After` başlığı ve `application/problem+json` gövdesi döner.
- **CORS (Cross-Origin Resource Sharing — Kökenler Arası Kaynak Paylaşımı):** Yalnızca yapılandırılmış izinli kökenlere (`http://localhost:5173`, `http://localhost:3000`) ve belirli HTTP metot/başlıklarına izin verilir.
- **HTTP Güvenlik Başlıkları (Security Headers):** Tüm yanıtlara `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy: geolocation=(), microphone=(), camera=()` eklenir; `/swagger` ve `/openapi` dışındaki tüm yanıtlara ayrıca `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` uygulanır.
- **Tekrarlı İstek Koruması (Idempotency):** Para hareketi yapan işlemlerde (`POST /api/v1/transactions/...`) `Idempotency-Key` başlığı zorunlu olacaktır (Week 05–06).

### Standart Hata Yanıtı (`ProblemDetails` — Standart Hata Kartı)

```json
{
  "title": "Yetkisiz Erişim",
  "status": 403,
  "detail": "Bu cüzdana erişim yetkiniz bulunmamaktadır.",
  "instance": "/api/v1/wallets/00000000-0000-0000-0000-000000000000",
  "correlationId": "85ef8c37-2f6b-463b-821b-c49b88e70e21",
  "timestamp": "2026-01-01T12:00:00Z"
}
```

### HTTP Durum Kodları

| Kod | Anlamı | Kullanım Yeri |
| --- | --- | --- |
| `200 OK` | Başarılı | Giriş, token yenileme, cüzdan sorgulama ve dondurma/aktifleştirme |
| `201 Created` | Oluşturuldu | Yeni kullanıcı kaydı veya yeni cüzdan oluşturma |
| `204 No Content` | İçerik Yok | Refresh token iptali (`/auth/revoke`) |
| `400 Bad Request` | Geçersiz İstek | Doğrulama (`FluentValidation`) veya iş kuralı (`DomainException`) hatası |
| `401 Unauthorized` | Kimlik Doğrulanmadı | Eksik/geçersiz JWT, hatalı şifre veya süresi dolmuş refresh token |
| `403 Forbidden` | Yetkisiz Erişim | **IDOR (Insecure Direct Object Reference — Yetkisiz Nesne Erişimi)** veya `AdminOnly` rol ihlali |
| `404 Not Found` | Kayıt Bulunamadı | İstenen cüzdan veya kaynak mevcut değil |
| `409 Conflict` | Çakışma | Mükerrer e-posta kaydı, aynı para biriminde ikinci cüzdan veya eşzamanlı güncelleme çakışması |
| `429 Too Many Requests` | Çok Fazla İstek | Hız sınırı aşımı (`Retry-After` başlığı ile) |
| `500 Internal Server Error` | Sunucu Hatası | Beklenmeyen sistem hatası |

---

## 2. Auth (Kimlik Doğrulama) Uç Noktaları

Tüm `/api/v1/auth` uç noktaları `auth` **Rate Limit** politikasına tabidir.

| Yöntem | Yol | Yetki | Rate Limit | Başarılı Kod | Hata Kodları | Durum |
| --- | --- | --- | --- | --- | --- | --- |
| `POST` | `/api/v1/auth/register` | Herkese Açık (`AllowAnonymous`) | `auth` | `201 Created` | `400`, `409`, `429` | Aktif |
| `POST` | `/api/v1/auth/login` | Herkese Açık (`AllowAnonymous`) | `auth` | `200 OK` | `400`, `401`, `429` | Aktif |
| `POST` | `/api/v1/auth/refresh` | Herkese Açık (`AllowAnonymous`) | `auth` | `200 OK` | `400`, `401`, `429` | Aktif |
| `POST` | `/api/v1/auth/revoke` | JWT Gerekli (`Authorize`) | `auth` | `204 No Content` | `401`, `429` | Aktif |

### `POST /api/v1/auth/register`

Yeni bir `User` rolünde kullanıcı oluşturur. Parola en az 8 karakter, 1 büyük harf, 1 küçük harf, 1 rakam ve 1 özel karakter içermelidir; `PBKDF2-SHA256` (600.000 iterasyon) ile özetlenir.

- **İstek Gövdesi:**
  ```json
  {
    "email": "kullanici@digitalwallet.dev",
    "password": "Str0ng!Password",
    "fullName": "Ayşe Yılmaz"
  }
  ```
- **Yanıt (`201 Created`):**
  ```json
  {
    "userId": "01950000-0000-7000-8000-000000000001",
    "email": "kullanici@digitalwallet.dev",
    "fullName": "Ayşe Yılmaz",
    "role": "User",
    "createdAt": "2026-01-01T12:00:00Z"
  }
  ```

### `POST /api/v1/auth/login`

Kimlik bilgilerini doğrular; HS256 imzalı **Access Token (Erişim Belirteci)** ve tek kullanımlık **Refresh Token (Yenileme Belirteci)** döner. Veritabanında ham refresh token yerine SHA-256 özeti saklanır.

- **İstek Gövdesi:**
  ```json
  {
    "email": "kullanici@digitalwallet.dev",
    "password": "Str0ng!Password"
  }
  ```
- **Yanıt (`200 OK`):**
  ```json
  {
    "accessToken": "<jwt-access-token>",
    "accessTokenExpiresAt": "2026-01-01T12:15:00Z",
    "refreshToken": "<base64url-refresh-token>",
    "refreshTokenExpiresAt": "2026-01-08T12:00:00Z",
    "userId": "01950000-0000-7000-8000-000000000001",
    "email": "kullanici@digitalwallet.dev",
    "fullName": "Ayşe Yılmaz",
    "role": "User"
  }
  ```

### `POST /api/v1/auth/refresh`

**Refresh Token Rotation (Yenileme Belirteci Döndürme)** uygular: geçerli refresh token karşılığında yeni bir erişim + yenileme çifti üretir ve eski refresh token'ı geçersiz kılar.

- **İstek Gövdesi:**
  ```json
  {
    "refreshToken": "<base64url-refresh-token>"
  }
  ```
- **Yanıt (`200 OK`):** `login` ucuyla aynı `AuthTokenResponse` gövdesi.

### `POST /api/v1/auth/revoke`

Oturum açmış kullanıcının aktif refresh token'ını iptal eder (`204 No Content`).

- **Başlıklar:** `Authorization: Bearer <jwt-access-token>`

---

## 3. Wallet (Cüzdan) Uç Noktaları

Tüm `/api/v1/wallets` uç noktaları `ActiveUser` politikasını ve `api` **Rate Limit** politikasını uygular.

| Yöntem | Yol | Yetki / RBAC | Rate Limit | Başarılı Kod | Hata Kodları | Durum |
| --- | --- | --- | --- | --- | --- | --- |
| `POST` | `/api/v1/wallets` | `ActiveUser` | `api` | `201 Created` | `400`, `401`, `409`, `429` | Aktif |
| `GET` | `/api/v1/wallets` | `ActiveUser` | `api` | `200 OK` | `401`, `429` | Aktif |
| `GET` | `/api/v1/wallets/{id}` | `ActiveUser` + IDOR Kontrolü | `api` | `200 OK` | `401`, `403`, `404`, `429` | Aktif |
| `POST` | `/api/v1/wallets/{id}/freeze` | `AdminOnly` | `api` | `200 OK` | `400`, `401`, `403`, `404`, `429` | Aktif |
| `POST` | `/api/v1/wallets/{id}/activate` | `AdminOnly` | `api` | `200 OK` | `400`, `401`, `403`, `404`, `429` | Aktif |

### `POST /api/v1/wallets`

Oturum açmış kullanıcı için belirtilen para biriminde (`TRY`, `USD`, `EUR`) yeni bir cüzdan oluşturur. Aynı para biriminde ikinci cüzdan oluşturma girişimi `409 Conflict` döner.

- **İstek Gövdesi:**
  ```json
  {
    "currency": "TRY"
  }
  ```
- **Yanıt (`201 Created` + `Location` başlığı):**
  ```json
  {
    "id": "01950000-0000-7000-8000-000000000010",
    "userId": "01950000-0000-7000-8000-000000000001",
    "walletNumber": "DW-TRY-7K9M2P4Q8R1Z",
    "currency": "TRY",
    "balance": 0.0,
    "status": "Active",
    "isSystemWallet": false,
    "createdAt": "2026-01-01T12:01:00Z",
    "updatedAt": null
  }
  ```

### `GET /api/v1/wallets`

Kullanıcının kendisine ait normal (`isSystemWallet = false`) cüzdanlarını oluşturulma zamanına göre artan sırada listeler (`200 OK`).

### `GET /api/v1/wallets/{id}`

Tekil cüzdan detayını döner. **IDOR Koruması:** İstek yapan kullanıcı cüzdanın sahibi değilse ve `Admin` rolüne sahip değilse `403 Forbidden` döner. Cüzdan bulunamazsa `404 Not Found` döner.

### `POST /api/v1/wallets/{id}/freeze` ve `POST /api/v1/wallets/{id}/activate`

Yalnızca `Admin` rolündeki kullanıcılar çağırabilir (`User` rolü için `403 Forbidden`). Sistem takas cüzdanı (`isSystemWallet = true`) veya kapatılmış cüzdan dondurulmak istendiğinde `400 Bad Request` (`DomainException`) döner. Başarılı olduğunda güncellenmiş `WalletResponse` gövdesi (`200 OK`) döner.

---

## 4. Transaction (Finansal İşlem) Uç Noktaları *(Planlandı — Week 05–06)*

> **Önemli:** Para hareketi yaratan tüm `POST` uç noktaları `Idempotency-Key` başlığı gerektirecek ve veritabanı kilidi açılmadan önce **Fraud Detection (Dolandırıcılık Tespiti)** kontrolünden geçecektir.

| Yöntem | Yol | Yetki | Zorunlu Başlık | Açıklama | Durum |
| --- | --- | --- | --- | --- | --- |
| `POST` | `/api/v1/transactions/deposit` | `ActiveUser` | `Idempotency-Key` | Sistem takas cüzdanı karşılığıyla cüzdana para yatırır. | Planlandı |
| `POST` | `/api/v1/transactions/withdraw` | `ActiveUser` | `Idempotency-Key` | Cüzdandan para çeker (bakiye yeterliliği kontrol edilir). | Planlandı |
| `POST` | `/api/v1/transactions/transfer` | `ActiveUser` | `Idempotency-Key` | İki cüzdan arasında atomik ve kilitli para transferi yapar. | Planlandı |
| `GET` | `/api/v1/transactions` | `ActiveUser` | — | Kullanıcının geçmiş işlemlerini sayfalı olarak listeler. | Planlandı |
| `GET` | `/api/v1/transactions/{transactionId}` | `ActiveUser` | — | Tek bir işlemin detayını ve muhasebe özetini döner. | Planlandı |
