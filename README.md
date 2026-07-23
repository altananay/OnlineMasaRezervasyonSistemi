# OnlineMasaRezervasyonSistemi

Şirket içi masa/çalışma alanı rezervasyon sistemi. Kullanıcılar bir ofisteki masayı belirli bir tarih ve saat aralığı için rezerve eder; rezervasyonlar Microsoft Teams benzeri bir haftalık takvimde görüntülenir.

**Stack:** .NET 10 · ASP.NET Core MVC (Razor) · EF Core 10 (Code First) · SQL Server 2022 (Docker) · FluentValidation 12 · JWT (access + refresh) · Bootstrap 5.3 · FullCalendar 6 · xUnit v3

---

## Hızlı başlangıç

### Gereksinimler

- .NET SDK 10.0.301+ (`global.json` ile sabitlenmiştir)
- Docker Desktop (Linux engine)
- `dotnet-ef` aracı: `dotnet tool install --global dotnet-ef`

### 1. `.env` oluştur

Tek kurulum adımı budur. Hem docker-compose hem uygulama bu dosyayı okur; `.gitignore`'da olduğu için repoya girmez.

```bash
cp .env.example .env
```

`MSSQL_SA_PASSWORD` değerini kendi parolanla değiştir (en az 8 karakter; büyük harf, küçük harf, rakam ve sembol). Uygulama bağlantı dizesini bu değerden **kendisi kurar** — ayrıca bir yere yazman gerekmez.

`SEED_ADMIN_PASSWORD` da doldurulursa veritabanı boşken ilk yönetici o parolayla oluşturulur. `JWT_SIGNING_KEY` boş bırakılabilir; o zaman her çalıştırmada rastgele üretilir (yeniden başlatınca oturumlar düşer). Sabit kalmasını istiyorsan 32+ karakterlik bir değer yaz.

### 2. Veritabanını başlat

```bash
docker compose up -d
```

### 3. HTTPS geliştirme sertifikasına güven

Tarayıcının `https://localhost:7232` adresini açabilmesi için bir kereliğine:

```bash
dotnet dev-certs https --trust
```

### 4. Çalıştır

Repo kökünden:

```bash
dotnet run --project WebUI
```

`https://localhost:7232` → giriş ekranı. Uygulama açılışta bekleyen migration'ları uygular; veritabanı boşsa örnek ofis/masaları ve `.env`'deki bilgilerle ilk yöneticiyi oluşturur.

---

## Konfigürasyon

| Ayar | Geliştirme | Üretim |
|---|---|---|
| Bağlantı dizesi | `.env` → `MSSQL_SA_PASSWORD` (dizeyi uygulama kurar) | `ConnectionStrings__SqlServer` |
| JWT anahtarı | `.env` → `JWT_SIGNING_KEY`, boşsa çalışma başına rastgele | `Jwt__SigningKey` (zorunlu, 32+ karakter) |
| İlk yönetici | `.env` → `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` | seed çalışmaz |

Öncelik sırası: **ortam değişkenleri > `.env` > `appsettings.json`.** Yani CI'da veya kabuktan verilen bir değer `.env`'i her zaman ezer.

`.env`'den herhangi bir ayar `__` ile de geçilebilir; `Jwt__AccessTokenMinutes=30` gibi.

`appsettings.json` içinde **hiçbir sır yoktur** ve `.env` git'e girmez. Üretimde `.env` okunmaz — orada yalnızca ortam değişkenleri geçerlidir.

> **Yönetici parolası:** seeder yöneticiyi yalnızca veritabanı boşken oluşturur. `SEED_ADMIN_PASSWORD`'ü sonradan değiştirmek mevcut kaydı güncellemez. Temiz başlamak için: `docker compose down -v && docker compose up -d`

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

`appsettings.json` içinde hiçbir sır yoktur. Geliştirmede değerler gitignore'lanmış `.env` dosyasından, üretimde ortam değişkenlerinden gelir (bkz. [Konfigürasyon](#konfigürasyon)). Üretimde `Jwt:SigningKey` eksik veya 32 karakterden kısaysa uygulama açılışta hata verir; geliştirmede kurulumu engellememek için çalışma başına rastgele bir anahtar üretilir.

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
