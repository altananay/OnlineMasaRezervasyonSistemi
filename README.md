# OnlineMasaRezervasyonSistemi

Şirket içi masa/çalışma alanı rezervasyon sistemi. Kullanıcılar bir ofisteki masayı belirli bir tarih ve saat aralığı için rezerve eder; rezervasyonlar Microsoft Teams benzeri bir haftalık takvimde görüntülenir.

**Stack:** .NET 10 · ASP.NET Core MVC (Razor) · EF Core 10 (Code First) · SQL Server 2022 (Docker) · FluentValidation 12 · JWT (access + refresh) · Bootstrap 5.3 · FullCalendar 6 · xUnit v3

---

## Hızlı başlangıç

### Gereksinimler

- .NET SDK 10.0.301+ (`global.json` ile sabitlenmiştir)
- Docker Desktop (Linux engine)
- `dotnet-ef` aracı: `dotnet tool install --global dotnet-ef`

### 1. Veritabanını başlat

```bash
cp .env.example .env
```

`.env` içindeki `MSSQL_SA_PASSWORD` değerini kendi parolanla değiştir (en az 8 karakter; büyük harf, küçük harf, rakam ve sembol içermeli), sonra:

```bash
docker compose up -d
```

### 2. Gizli değerleri ayarla

Bağlantı dizesi, JWT imzalama anahtarı ve ilk admin parolası **asla** `appsettings.json` içinde tutulmaz. Geliştirmede User Secrets, üretimde ortam değişkeni kullanılır.

En kolay yol — `.env` dosyasını okuyup dördünü de kuran script (mevcut değerleri korur, sadece eksikleri doldurur):

```powershell
./scripts/setup-secrets.ps1
```

Elle kurmak istersen:

```bash
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=localhost,1433;Database=MasaRezervasyon;User Id=sa;Password=<.env icindeki parola>;TrustServerCertificate=True;Encrypt=True" --project WebUI
```

```bash
dotnet user-secrets set "Jwt:SigningKey" "<en az 32 karakterlik rastgele deger>" --project WebUI
```

```bash
dotnet user-secrets set "Seed:AdminEmail" "admin@masarezervasyon.local" --project WebUI
```

```bash
dotnet user-secrets set "Seed:AdminPassword" "<ilk admin parolasi>" --project WebUI
```

> `Seed:AdminPassword` ayarlanmazsa uygulama açılır ama admin kullanıcı oluşturulmaz ve log'a uyarı düşer.

Ayarların yerinde olduğunu doğrula:

```bash
dotnet user-secrets list --project WebUI
```

`No secrets configured for this application.` çıktısını alıyorsan User Secrets deposu (`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`) yok demektir; `./scripts/setup-secrets.ps1` onu yeniden kurar.

> **Admin parolası uyarısı:** seeder yöneticiyi yalnızca boş veritabanında oluşturur. Secrets'ı kaybedip yeniden kurarsan yeni üretilen parola, veritabanındaki mevcut kayıtla eşleşmez. Eski parolayı biliyorsan onu `Seed:AdminPassword` olarak yaz; bilmiyorsan `docker compose down -v && docker compose up -d` ile temiz bir veritabanından başla.

> **User Secrets yalnızca `ASPNETCORE_ENVIRONMENT=Development` iken yüklenir.** Ortamı `WebUI/Properties/launchSettings.json` ayarlar, o da ancak `dotnet run` **repo kökünden** çalıştırıldığında devreye girer. Başka bir dizinden veya `--no-launch-profile` ile çalıştırırsan ortam Production olur ve uygulama "Connection string 'SqlServer' is not configured" hatasıyla açılmaz. Bu durumda değerleri ortam değişkeni olarak vermen gerekir (`ConnectionStrings__SqlServer`, `Jwt__SigningKey`).

### 3. Şemayı oluştur

```bash
dotnet ef database update --project DataAccess --startup-project WebUI
```

Development ortamında uygulama açılışta bekleyen migration'ları zaten kendisi uygular; bu komut CI/üretim veya `dotnet run` öncesi kontrol içindir.

### 4. HTTPS geliştirme sertifikasına güven

Tarayıcının `https://localhost:7232` adresini açabilmesi için bir kereliğine:

```bash
dotnet dev-certs https --trust
```

### 5. Çalıştır

```bash
dotnet run --project WebUI
```

`https://localhost:7232` → giriş ekranı. Seed edilen admin hesabıyla giriş yapabilirsin.

---

## Komutlar

```bash
dotnet build OnlineMasaRezervasyon.sln
```

```bash
dotnet test
```

```bash
dotnet watch run --project WebUI
```

Yeni migration:

```bash
dotnet ef migrations add <Ad> --project DataAccess --startup-project WebUI
```

Üretim derlemesi:

```bash
dotnet publish WebUI -c Release -o ./publish
```

---

## Mimari

Beş katmanlı, tek yönlü bağımlılık:

```
Core  ←  Entity  ←  DataAccess  ←  Business  ←  WebUI
```

| Proje | Sorumluluk |
|---|---|
| `Core` | Framework'ten bağımsız sözleşmeler: `IEntity`, `ISoftDeletable`, `IDto`, `IEntityRepository<T>`, `EfEntityRepositoryBase<T,TContext>`, PBKDF2 parola hash'leme, JWT üretimi |
| `Entity` | `Concrete/` EF ile eşlenen domain sınıfları, `DTOs/` okuma projeksiyonları ve form modelleri. Davranış yok. |
| `DataAccess` | `Abstract/` DAL arayüzleri, `Concrete/EntityFramework/` EF implementasyonları, `Configurations/` `IEntityTypeConfiguration` sınıfları, `Migrations/`, `ReservationDbContext` |
| `Business` | `Abstract/` servis arayüzleri, `Concrete/` manager'lar, `ValidationRules/` FluentValidation, `Exceptions/`, `Resources/` iş mesajları (tr/en) |
| `WebUI` | Controller'lar, Razor view'lar, ViewComponent'ler, JWT/cookie güvenlik altyapısı, DI kayıtları, i18n |

Bir isteğin izlediği yol:

```
Controller → I*Service (Business/Concrete manager) → I*Dal → Ef*Dal → ReservationDbContext → Entity
```

### Bilinmesi gerekenler

- **DI zorunludur.** Controller'lar servisleri constructor'dan alır; `new Manager(new EfDal())` deseni kaldırılmıştır. `EfEntityRepositoryBase` `DbContext`'i enjekte alır, kendisi asla context oluşturmaz.
- **Her şey async.** DAL, Business ve controller'lar `Task` döner ve `CancellationToken` taşır.
- **Soft delete.** `ISoftDeletable` uygulayan varlıklar silinmez, `IsActive = false` yapılır; böylece geçmiş rezervasyonlar ofis/masa/kullanıcı bilgisini çözmeye devam eder. Ortak davranış `GenericManager<T>` içindedir.
- **Doğrulama açıkça çağrılır.** Otomatik FluentValidation pipeline'ı yoktur; controller'lar `AppController.ValidateAsync` ile doğrular. Yeni bir mutasyon aksiyonu yazarken bunu çağırmayı unutma.
- **DTO sınırı.** Okuma projeksiyonları ve yazma istekleri `Entity/DTOs` üzerinden gider. `User` gibi hassas varlıklarda parola alanları hiçbir zaman form'dan bind edilmez.

---

## Güvenlik

### Kimlik doğrulama

Access ve refresh token'lar gerçek JWT'dir ama **HttpOnly + Secure + SameSite=Strict cookie** içinde taşınır. Sunucu tarafında render edilen bir MVC uygulamasında tarayıcı `<a href>` navigasyonuna `Authorization` başlığı ekleyemez; token'ı JavaScript'in erişebileceği bir yerde tutmak da XSS'e açık olurdu. `JwtBearerEvents.OnMessageReceived` token'ı cookie'den alır.

| Mekanizma | Davranış |
|---|---|
| Access token | 15 dakika. Süresi dolduğunda tarayıcı cookie'yi düşürür. |
| Refresh token | 7 gün, veritabanında saklanır, iptal edilebilir. |
| Sessiz yenileme | `JwtRefreshMiddleware` access cookie'si yokken refresh cookie'si varsa token'ı arka planda tazeler. |
| Rotation | Her yenilemede eski token iptal edilir ve `ReplacedByToken` doldurulur. |
| Reuse detection | Zaten döndürülmüş bir refresh token tekrar sunulursa hırsızlık varsayılır: kullanıcının tüm token'ları iptal edilir ve `TokenVersion` artırılır. |
| `TokenVersion` | Her access token'a claim olarak yazılır ve her istekte veritabanıyla karşılaştırılır. "Tüm cihazlardan çık" veya reuse tespiti sonrası **süresi dolmamış** access token'lar da anında geçersizleşir. |

Parolalar PBKDF2-HMAC-SHA256 ile (210.000 tur, 128 bit salt, 256 bit hash) saklanır — üçüncü parti bağımlılık yok, sadece BCL.

### Yetkilendirme

- `Tables`, `Offices`, `Departments`, `Users` → `[Authorize(Roles = "Admin")]`
- `Calendar`, `Reservations`, `Profile`, `Home` → `[Authorize]`
- Rezervasyon değiştirme/iptal → `ReservationOwner` policy'si: sadece sahibi veya Admin.

### Gizli değerler

`appsettings.json` içinde hiçbir sır yoktur. `ConnectionStrings:SqlServer`, `Jwt:SigningKey` ve `Seed:AdminPassword` User Secrets veya ortam değişkeninden (`Jwt__SigningKey` gibi) okunur. `Jwt:SigningKey` 32 karakterden kısaysa uygulama açılışta hata verir.

---

## İş kuralları

`ReservationManager.CreateAsync` içinde uygulanır:

1. **Çakışma** — Aynı masada, iptal edilmemiş ve zaman aralığı kesişen rezervasyon varsa reddedilir. Aralıklar yarı açıktır: `[09:00, 10:00)` ile `[10:00, 11:00)` çakışmaz.
2. **Kapasite** — Katılımcı sayısı + rezervasyon sahibi, masanın `Capacity` değerini aşamaz.
3. **Zaman** — Başlangıç geçmişte olamaz, bitiş başlangıçtan sonra olmalı, tek rezervasyon 12 saati aşamaz (son ikisi `ReservationRequestValidator` içinde).

Reddedilen bir kural `ConflictException` fırlatır; controller bunu yakalayıp yerelleştirilmiş mesajı `ModelState`'e yazar.

---

## Çoklu dil

Varsayılan `tr-TR`, ikinci dil `en-US`. Seçim cookie'de saklanır ve navbar'daki seçiciden değiştirilir.

- Arayüz metinleri: `WebUI/Resources/UiText.resx` (nötr/İngilizce) + `UiText.tr.resx`. View'larda `@T("Anahtar")`.
- İş ve doğrulama mesajları: `Business/Resources/Messages.resx` + `Messages.tr.resx`. Kod içinde `Messages.Get(...)` / `Messages.Format(...)`.

Her ikisi de `CultureInfo.CurrentUICulture` üzerinden çözülür; bunu request localization middleware ayarlar.

---

## Test

```bash
dotnet test
```

| Proje | Kapsam |
|---|---|
| `tests/Business.Tests` | Manager mantığı (NSubstitute ile mock'lanmış DAL), iş kuralları, auth akışı, parola hash'leme, JWT claim'leri, validator'lar, kaynak çözümlemesi |
| `tests/DataAccess.Tests` | `Ef*Dal` sorguları, **SQLite in-memory** üzerinde gerçek SQL üretilerek (InMemory provider değil) — çakışma sorgusunun sınır durumları dahil |
| `tests/WebUI.Tests` | Ownership policy, claim yardımcıları, auth cookie'leri, controller aksiyonları |

Stack: xUnit v3 + NSubstitute + Shouldly.

---

## Takvim

`/Calendar` Teams'e benzeyen haftalık `timeGridWeek` görünümü sunar: sol saat sütunu, gün sütunları, kırmızı "şu an" çizgisi, 30 dakikalık slotlar. Ofise göre ve "sadece benimkiler" olarak filtrelenebilir. Boş bir aralık seçmek rezervasyon formunu o slotla önden doldurulmuş açar.

Veri `GET /Calendar/Events?start=&end=&officeId=&onlyMine=` üzerinden gelir; projeksiyon `EfReservationDal.GetCalendarEventsAsync` içindedir.

---

## Bağımlılıklar

Sürümler `Directory.Packages.props` içinde merkezî olarak yönetilir (Central Package Management).

| Amaç | Paket | Sürüm |
|---|---|---|
| ORM | `Microsoft.EntityFrameworkCore(.SqlServer/.Design)` | 10.0.10 |
| Doğrulama | `FluentValidation` (+ `.DependencyInjectionExtensions`) | 12.1.1 |
| Auth | `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.10 |
| JWT | `Microsoft.IdentityModel.JsonWebTokens` | 8.21.0 |
| Test | `xunit.v3` · `NSubstitute` · `Shouldly` | 3.2.2 · 6.0.0 · 4.3.0 |

Ön yüz varlıkları `WebUI/wwwroot/vendor/` altında yereldir, CDN kullanılmaz: Bootstrap 5.3.8, Bootstrap Icons 1.13.1, FullCalendar 6.1.19, Tom Select 2.4.3. jQuery kullanılmıyor.
