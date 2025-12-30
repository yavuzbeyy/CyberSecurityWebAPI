# ??? Siber Güvenlik Web API - Güvenlik Katmanlarý

## ?? Ýçindekiler
- [Hýzlý Baþlangýç](#hýzlý-baþlangýç)
- [Test Konsolu](#test-konsolu)
- [Güvenlik Özellikleri](#güvenlik-özellikleri)
- [Saldýrý Senaryolarý ve Koruma](#saldýrý-senaryolarý-ve-koruma)
- [Test Senaryolarý](#test-senaryolarý)
- [Kurulum](#kurulum)

---

## ?? Hýzlý Baþlangýç

### Projeyi Çalýþtýrýn
```bash
cd SiberGuvenlikWebAPI
dotnet run
```

### Test Konsolunu Açýn
Tarayýcýnýzda þu adrese gidin:
```
https://localhost:5001
```

veya doðrudan test konsolu:
```
https://localhost:5001/test-console.html
```

**?? Artýk tüm güvenlik testlerini tarayýcýdan yapabilirsiniz!**

---

## ??? Test Konsolu

Test konsolu þu özellikleri sunar:

### ?? Authentication Testleri
- ? Login (JWT token alma)
- ? Register (yeni kullanýcý kaydý)
- ? Brute force testi (rate limiting)
- ? Zayýf þifre testi (input validation)

### ?? SQL Injection Testleri
- ? Hazýr saldýrý pattern'leri
- ? Özel pattern testi
- ? Canlý sonuç görüntüleme

### ?? XSS Testleri
- ? Script tag testleri
- ? Event handler testleri
- ? Iframe testleri

### ?? MITM Testleri
- ? HTTPS kontrolü
- ? Security header görüntüleme
- ? Certificate validation

### ?? Rate Limiting Testleri
- ? Otomatik istek gönderme
- ? Canlý ilerleme takibi
- ? 429 hatasý kontrolü

### ??? Secure Data Testleri
- ? Role-based authorization
- ? Admin/User endpoint testleri
- ? Güvenli veri yükleme

---

## ?? Güvenlik Özellikleri

### 1. **Man-in-the-Middle (MITM) Korumasý**
**Neler Eklendi:**
- ? HTTPS zorunluluðu (Production)
- ? HSTS header (`Strict-Transport-Security`)
- ? Certificate Transparency (`Expect-CT`)
- ? Host header validation
- ? Protocol downgrade attack korumasý
- ? Þüpheli User-Agent tespiti

**Middleware:** `AntiMitmMiddleware.cs`

**Nasýl Çalýþýr:**
```
Client ? [HTTPS Zorla] ? [Sertifika Doðrula] ? [Protocol Kontrol] ? API
```

**Test:**
```bash
# HTTP ile baðlanmayý deneyin (reddedilecek)
curl http://localhost:5000/api/auth/health

# HTTPS ile baðlanýn (baþarýlý)
curl https://localhost:5001/api/auth/health
```

---

### 2. **SQL Injection Korumasý**
**Neler Eklendi:**
- ? Pattern-based SQL injection tespiti
- ? Query string kontrolü
- ? Request body kontrolü
- ? URL decode kontrolü
- ? Zararlý SQL keyword tespiti (`union`, `select`, `drop`, `1=1`, vb.)

**Middleware:** `AntiSqlInjectionMiddleware.cs`

**Engellenen Pattern'ler:**
- `' OR '1'='1`
- `; DROP TABLE users--`
- `UNION SELECT * FROM`
- `1=1`
- `admin'--`

**Test:**
```bash
# SQL Injection denemesi (ENGELLENECEK)
curl "https://localhost:5001/api/securitydemo/sql-test?query=' OR '1'='1"

# Normal sorgu (BAÞARILI)
curl "https://localhost:5001/api/securitydemo/sql-test?query=normaluser"
```

**Not:** Gerçek uygulamada **Entity Framework Core** kullanýrken parametrize sorgular otomatik koruma saðlar. Bu middleware ek güvenlik katmanýdýr.

---

### 3. **XSS (Cross-Site Scripting) Korumasý**
**Neler Eklendi:**
- ? Script tag tespiti
- ? JavaScript event handler tespiti (`onclick`, `onerror`, vb.)
- ? Iframe/Object/Embed tag kontrolü
- ? Query string ve body kontrolü

**Middleware:** `AntiXssMiddleware.cs`

**Engellenen Pattern'ler:**
- `<script>alert('XSS')</script>`
- `<img src=x onerror=alert(1)>`
- `javascript:alert(1)`
- `<iframe src="evil.com">`

**Test:**
```bash
# XSS denemesi (ENGELLENECEK)
curl "https://localhost:5001/api/securitydemo/xss-test?input=<script>alert('XSS')</script>"

# Normal input (BAÞARILI)
curl "https://localhost:5001/api/securitydemo/xss-test?input=NormalText"
```

---

### 4. **Rate Limiting (DDoS/Brute Force Korumasý)**
**Neler Eklendi:**
- ? IP-based rate limiting
- ? Endpoint-specific limitler
- ? Login brute-force korumasý (5 req/min)
- ? Register spam korumasý (3 req/saat)

**Konfigürasyon:**
```json
{
  "GeneralRules": [
    { "Endpoint": "*", "Period": "1m", "Limit": 30 },
    { "Endpoint": "POST:/api/auth/login", "Period": "1m", "Limit": 5 }
  ]
}
```

**Test:**
```bash
# 6. istekte 429 hatasý alacaksýnýz
for i in {1..6}; do
  curl -X POST https://localhost:5001/api/auth/login \
    -H "Content-Type: application/json" \
    -d '{"username":"admin","password":"wrong"}'
done
```

---

### 5. **JWT Authentication**
**Neler Eklendi:**
- ? Bearer token authentication
- ? HMAC-SHA256 imzalama
- ? Token expiration (60 dakika)
- ? Refresh token desteði
- ? Role-based authorization

**Test:**
```bash
# 1. Login yapýn
TOKEN=$(curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin123"}' \
  | jq -r '.token')

# 2. Token ile korumalý endpoint'e eriþin
curl https://localhost:5001/api/securedata/admin-data \
  -H "Authorization: Bearer $TOKEN"
```

---

### 6. **BCrypt Password Hashing**
**Neler Eklendi:**
- ? BCrypt.Net ile güvenli hashing
- ? Salt otomatik eklenir
- ? Rainbow table attack korumasý

**Kod Örneði:**
```csharp
// Þifre hashleme
var hashedPassword = BCrypt.Net.BCrypt.HashPassword("UserPassword123");

// Þifre doðrulama
bool isValid = BCrypt.Net.BCrypt.Verify("UserPassword123", hashedPassword);
```

---

### 7. **Security Headers**
**Eklenen Header'lar:**
```http
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
X-XSS-Protection: 1; mode=block
Strict-Transport-Security: max-age=31536000; includeSubDomains
Content-Security-Policy: default-src 'self'; ...
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: camera=(), microphone=(), ...
Expect-CT: max-age=86400, enforce
```

**Test:**
```bash
curl -I https://localhost:5001/api/auth/health
```

---

## ?? Saldýrý Senaryolarý ve Koruma

### Senaryo 1: Brute Force Login Attack
**Saldýrý:**
```bash
# Saldýrgan farklý þifreler denemeye çalýþýyor
for pwd in password123 admin123 12345678; do
  curl -X POST https://localhost:5001/api/auth/login \
    -d "{\"username\":\"admin\",\"password\":\"$pwd\"}"
done
```

**Koruma:**
- ? Rate limiting: 5 deneme/dakika
- ? 429 HTTP kodu döner
- ? Log'larda kaydedilir

---

### Senaryo 2: SQL Injection
**Saldýrý:**
```bash
# Saldýrgan SQL sorgusu enjekte etmeye çalýþýyor
curl "https://localhost:5001/api/users?id=1' OR '1'='1"
```

**Koruma:**
- ? `AntiSqlInjectionMiddleware` devreye girer
- ? 400 Bad Request döner
- ? Pattern engellenir ve loglanýr
- ? EF Core parametrize sorgu kullanýr

---

### Senaryo 3: XSS Attack
**Saldýrý:**
```bash
# Saldýrgan zararlý script enjekte etmeye çalýþýyor
curl -X POST https://localhost:5001/api/securedata/secure-upload \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"title":"<script>alert(document.cookie)</script>"}'
```

**Koruma:**
- ? `AntiXssMiddleware` devreye girer
- ? 400 Bad Request döner
- ? Zararlý içerik engellenir

---

### Senaryo 4: Man-in-the-Middle
**Saldýrý:**
- Saldýrgan HTTP trafiðini dinlemeye çalýþýyor
- Sahte sertifika kullanmaya çalýþýyor

**Koruma:**
- ? HTTPS zorunlu (HTTP istekleri reddedilir)
- ? HSTS header tarayýcýya HTTPS zorunluluðunu hatýrlatýr
- ? Certificate Transparency kontrolü
- ? Protocol downgrade attack korumasý

---

## ?? Test Senaryolarý

### Test 1: Güvenlik Önlemlerinin Özeti
```bash
curl https://localhost:5001/api/securitydemo/security-summary
```

### Test 2: Rate Limiting
```bash
# Döngü ile çok sayýda istek gönderin
for i in {1..35}; do
  echo "Request $i"
  curl https://localhost:5001/api/securitydemo/rate-limit-test
  sleep 0.5
done
```

### Test 3: SQL Injection Testleri
```bash
# Test 1: UNION attack
curl "https://localhost:5001/api/securitydemo/sql-test?query=1 UNION SELECT * FROM users"

# Test 2: OR 1=1 attack
curl "https://localhost:5001/api/securitydemo/sql-test?query=admin' OR '1'='1"

# Test 3: Comment attack
curl "https://localhost:5001/api/securitydemo/sql-test?query=admin'--"
```

### Test 4: XSS Testleri
```bash
# Test 1: Script tag
curl "https://localhost:5001/api/securitydemo/xss-test?input=<script>alert('XSS')</script>"

# Test 2: Event handler
curl "https://localhost:5001/api/securitydemo/xss-test?input=<img src=x onerror=alert(1)>"

# Test 3: JavaScript protocol
curl "https://localhost:5001/api/securitydemo/xss-test?input=javascript:alert(1)"
```

### Test 5: MITM Protection
```bash
# HTTP testi (reddedilecek)
curl http://localhost:5000/api/securitydemo/mitm-test

# HTTPS testi (baþarýlý)
curl https://localhost:5001/api/securitydemo/mitm-test
```

### Test 6: JWT Authorization
```bash
# Token almadan eriþim (401 Unauthorized)
curl https://localhost:5001/api/securedata/user-data

# Login ve token alma
TOKEN=$(curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"user","password":"User123"}' \
  | jq -r '.token')

# Token ile eriþim (baþarýlý)
curl https://localhost:5001/api/securedata/user-data \
  -H "Authorization: Bearer $TOKEN"

# Admin endpoint'e user token ile eriþim (403 Forbidden)
curl https://localhost:5001/api/securedata/admin-data \
  -H "Authorization: Bearer $TOKEN"
```

---

## ?? Kurulum

### Gereksinimler
- .NET 10 SDK
- HTTPS geliþtirme sertifikasý

### Çalýþtýrma
```bash
# Projeyi çalýþtýrýn
dotnet run

# veya
dotnet watch run
```

### Test Kullanýcýlarý
| Kullanýcý | Þifre | Rol |
|-----------|-------|-----|
| admin | Admin123 | Admin |
| user | User123 | User |

---

## ?? Güvenlik Best Practices

1. **Þifreleri asla düz metin olarak saklamayýn** ? BCrypt kullanýn
2. **API key'leri kodda tutmayýn** ? Environment variables veya Azure Key Vault
3. **HTTPS her zaman kullanýn** ? Production'da HTTP kapatýn
4. **Input validation** ? Her zaman kullanýcý girdilerini doðrulayýn
5. **Rate limiting** ? Brute force saldýrýlarýný önleyin
6. **Logging** ? Tüm güvenlik olaylarýný logla
7. **Regular updates** ? Dependency'leri güncel tutun
8. **Penetration testing** ? Düzenli güvenlik testleri yapýn

---

## ?? Production Önerileri

Production'a çýkmadan önce:

1. **SecurityDemoController'ý silin** - Sadece eðitim amaçlý!
2. **appsettings.json'daki secret key'i deðiþtirin** - Environment variable kullanýn
3. **AllowedHosts'u güncelleyin** - Sadece gerçek domain'iniz
4. **CORS policy'yi sýnýrlayýn** - Sadece güvenilir origin'ler
5. **Logging seviyesini ayarlayýn** - Production için Warning/Error
6. **WAF ekleyin** - Cloudflare, Azure WAF, vb.
7. **Health checks ekleyin** - Monitoring için
8. **API Gateway kullanýn** - Ocelot, YARP, Azure API Management

---

## ?? Kaynaklar

- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
- [JWT Best Practices](https://tools.ietf.org/html/rfc8725)
- [ASP.NET Core Security](https://docs.microsoft.com/en-us/aspnet/core/security/)
- [BCrypt](https://github.com/BcryptNet/bcrypt.net)

---

## ?? Derste Anlatýlabilecekler

1. **HTTPS neden önemli?** ? MITM saldýrýlarýný gösterin
2. **JWT nasýl çalýþýr?** ? Token yapýsýný açýklayýn (Header.Payload.Signature)
3. **SQL Injection nasýl olur?** ? Parameterized queries gösterin
4. **XSS nasýl çalýþýr?** ? Script injection örnekleri
5. **Rate limiting neden gerekli?** ? Brute force senaryosu
6. **BCrypt vs MD5** ? Neden BCrypt kullanmalýyýz?
7. **Security headers ne iþe yarar?** ? Browser developer tools ile gösterin
8. **CORS nedir?** ? Same-origin policy açýklayýn

---

## ??? Troubleshooting

**HTTPS sertifika hatasý:**
```bash
dotnet dev-certs https --trust
```

**Port çakýþmasý:**
```bash
# appsettings.json'da port deðiþtirin
"Kestrel": {
  "Endpoints": {
    "Https": {
      "Url": "https://localhost:5001"
    }
  }
}
```

---

**Made with ??? for Cyber Security Education**
