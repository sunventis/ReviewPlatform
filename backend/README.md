# NPlatform Backend

Bağımsız ASP.NET Core 10 Web API. React/TanStack önyüzü bu servise HTTPS ve JSON üzerinden bağlanır.

## Faz 5 operasyon ayarları

Bildirim, kuyruk, yedekleme ve alarm ayarları `appsettings.json` altında bulunur. Üretim sırları dosyaya
yazılmamalı; environment variable veya secret store kullanılmalıdır:

- `Email__Enabled=true`, `Email__Host`, `Email__UserName`, `Email__Password`, `Email__FromAddress`
- `DatabaseBackup__Enabled=true`, `DatabaseBackup__Directory`, `DatabaseBackup__HourUtc`
- `Monitoring__AlertWebhookUrl` (Slack/Teams/PagerDuty uyumlu bir webhook gateway adresi)

SQL Server servis hesabının yedek dizinine yazma izni olmalıdır. Yedeklerin gerçekten geri
dönebildiği ayrıca periyodik restore testiyle doğrulanmalıdır; sadece `.bak` oluşması yeterli değildir.

Operasyon uçları yalnızca `PlatformAdmin` rolüne açıktır:

- `GET /api/v1/operations/summary`
- `GET /api/v1/operations/outbox`
- `POST /api/v1/operations/outbox/{id}/retry`
- `GET /api/v1/operations/audit-logs`

## Mimari

- `ReviewPlatform.Api`: HTTP pipeline, OpenAPI, güvenlik middleware'leri ve endpoint'ler
- `ReviewPlatform.Application`: kullanım senaryoları için arayüzler ve uygulama sınırı
- `ReviewPlatform.Domain`: framework bağımsız iş modeli
- `ReviewPlatform.Infrastructure`: EF Core, SQL Server, Identity ve harici altyapı
- `ReviewPlatform.UnitTests`: saf domain/application testleri
- `ReviewPlatform.IntegrationTests`: gerçek API pipeline testleri

Bağımlılık yönü `Api -> Infrastructure -> Application -> Domain` şeklindedir. Domain başka bir projeye bağımlı değildir.

## Faz 1'de hazır olanlar

- .NET 10 LTS ve ASP.NET Core minimal API temeli
- SQL Server ve EF Core 10
- ASP.NET Core Identity altyapısı ve güçlü parola/kilitleme politikası
- HttpOnly, Secure cookie tabanlı oturum temeli
- Tek veritabanlı tenant bağlamı ve EF global query filter örneği
- Tenant kapsamlı yazmalarda çapraz tenant koruması
- Merkezi Problem Details hata yanıtları
- OpenAPI belgesi (`/openapi/v1.json`, yalnızca Development)
- Güvenli CORS allow-list, rate limiting ve proxy forwarded headers
- Liveness ve SQL readiness health check'leri
- İlk EF Core migration'ı
- Unit ve API entegrasyon testleri
- NuGet güvenlik denetimi ve warning-as-error build politikası

## Gereksinimler

- .NET SDK `10.0.302` veya uyumlu en güncel patch
- SQL Server Express, SQL Server veya Azure SQL

## Yapılandırma

Development varsayılanı yerel `.\SQLEXPRESS` üzerindeki `ReviewPlatform` veritabanını kullanır. Bağlantı bilgisini kaynak koda yazmadan ortam değişkeniyle değiştirebilirsiniz:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost,1433;Database=ReviewPlatform;User Id=sa;Password=<secret>;Encrypt=True;TrustServerCertificate=True"
```

Production'da connection string ve diğer sırlar platform secret store/Key Vault üzerinden verilmelidir. `appsettings.json` içine gerçek şifre yazılmamalıdır.

Frontend origin'leri `Cors:AllowedOrigins` ayarıyla açıkça tanımlanır. Wildcard origin ve credentials birlikte kullanılmaz.

## İlk çalıştırma

```powershell
dotnet tool restore --configfile NuGet.Config
dotnet restore ReviewPlatform.slnx --configfile NuGet.Config
dotnet tool run dotnet-ef database update --project src\ReviewPlatform.Infrastructure --startup-project src\ReviewPlatform.Api
dotnet run --project src\ReviewPlatform.Api
```

Servis adresleri:

- API: `https://localhost:7257/api/v1/system`
- Liveness: `https://localhost:7257/health/live`
- Readiness: `https://localhost:7257/health/ready`
- OpenAPI: `https://localhost:7257/openapi/v1.json`

## Doğrulama

```powershell
dotnet build ReviewPlatform.slnx
dotnet test ReviewPlatform.slnx --no-build
```

## Tenant güvenlik kuralı

Kimliği doğrulanmış panel kullanıcısının principal'ında `tenant_id` claim'i bulunmalıdır. API bunu scoped tenant bağlamına çevirir. Tenant kapsamlı sorgular global filter ile sınırlandırılır; tenant kapsamlı değişiklikler de `SaveChanges` sırasında tekrar doğrulanır. Rol ve şube erişimi tenant üyeliğinden üretilir.

## Faz 2

Faz 2 ile aşağıdaki özellikler eklenmiştir:

- Tek kullanımlık platform yöneticisi bootstrap akışı
- Tenant oluşturma ve ilk `TenantOwner` hesabı
- Tenant slug seçimiyle güvenli cookie login/logout/me akışı
- `PlatformAdmin`, `TenantOwner`, `Manager`, `Staff`, `Analyst` rolleri
- İşletme oluşturma, listeleme ve güncelleme
- Şube oluşturma, listeleme ve güncelleme
- Kullanıcı–tenant üyelikleri
- Bütün şubeler veya seçili şubeler için erişim kapsamı
- SHA-256 hash ile saklanan, 72 saat geçerli kullanıcı davetleri
- Davet kabulü ve kullanıcı hesabı oluşturma
- JSON mutation endpoint'lerinde CSRF koruması
- Girdi doğrulama ve standart validation yanıtları

Yerel SQL Server bağlantısı `Server=.\SQLEXPRESS;Database=ReviewPlatform` olarak ayarlanmıştır. `InitialFoundation` ve `AddTenantBusinessAndIdentityManagement` migration'ları yerel veritabanına uygulanmıştır.

### İlk platform yöneticisi

API'yi ilk kez çalıştırmadan önce güçlü ve geçici bir bootstrap anahtarı tanımlayın:

```powershell
$env:Bootstrap__Key = "uzun-rastgele-gecici-bir-anahtar"
dotnet run --project src\ReviewPlatform.Api
```

Önce `GET /api/v1/auth/csrf` çağrısıyla CSRF token ve cookie alın. Ardından tokenı `X-CSRF-TOKEN`, bootstrap anahtarını `X-Bootstrap-Key` header'ında göndererek `POST /api/v1/setup/bootstrap` çağrısını yapın. İlk `PlatformAdmin` oluşturulduktan sonra endpoint ikinci bir yönetici oluşturmayı reddeder; ortam değişkenini de kaldırın.

### İşletme sahibi giriş akışı

Platform yöneticisi `POST /api/v1/platform/tenants` ile tenant ve ilk sahibini oluşturur. İşletme sahibi girişte e-posta, parola ve tenant slug gönderir. API üyeliği doğrular ve cookie'ye sunucu tarafından üretilen `tenant_id` ile tenant rolünü ekler.

Frontend bütün isteklerde `credentials: "include"` kullanmalı ve POST/PUT/PATCH/DELETE çağrılarında `X-CSRF-TOKEN` header'ını göndermelidir.

## Faz 3

Faz 3 ile aşağıdaki özellikler eklenmiştir:

- Masa, kasa, paket servis, oda ve diğer temas noktaları
- Şube içinde benzersiz temas noktası kodları
- Rastgele 256-bit QR tokenları; veritabanında yalnızca SHA-256 hash saklanması
- QR rotate/revoke ve isteğe bağlı son kullanma tarihi
- Ham QR tokenının yalnızca oluşturma yanıtında bir kez gösterilmesi
- 30 dakika geçerli, ayrı token kullanan anonim anket oturumları
- Oturum başına yalnızca bir geri bildirim
- 1–5 yıldız, açıklama ve çoklu kategori
- İletişim bilgileri için açık onay kontrolü
- Google yorum bağlantısının bütün puanlara açık tutulması
- Düşük puanda isteğe bağlı WhatsApp iletişim bağlantısı
- Google yorum bağlantısı tıklama ölçümü
- Feedback listeleme, filtreleme, sayfalama ve detay
- `New`, `InReview`, `Resolved`, `Archived` durumları
- Kullanıcı atama ve işletme içi notlar
- Şube kapsamlı erişim kontrolü
- Public survey endpoint'lerinde ayrı rate limit

Faz 3 migration'ı `.\SQLEXPRESS` üzerindeki `ReviewPlatform` veritabanına uygulanmıştır.

### QR ve müşteri akışı

1. Panel kullanıcısı şube altında touchpoint/masa oluşturur.
2. `POST /api/v1/qr-codes` yeni QR üretir ve önceki aktif QR'ı iptal eder.
3. Frontend dönen `surveyUrl` değerini QR görseline dönüştürür.
4. Müşteri URL'yi açınca public survey bilgileri çözülür.
5. Frontend public anket oturumu başlatır ve kısa ömürlü session token alır.
6. Geri bildirim session token ile gönderilir; token URL'ye yazılmadığı için erişim loglarına düşmez.
7. API geri bildirimi panele kaydeder ve şubenin Google/WhatsApp bağlantılarını döndürür.

## Sonraki faz

Faz 4; mevcut React/TanStack önyüzünü gerçek API'ye bağlayacak, demo verilerini kaldıracak ve login, panel, QR ve müşteri anket ekranlarını tamamlayacaktır.
