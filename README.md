# Şirkət Daxili İdarəetmə Modulu — ASP.NET Core 8 Web API

Departament, işçi və maaş ödənişi idarəetməsi üçün backend modulu.
Texniki sənəddəki (`Sirket_Daxili_Idareetme_Modulu_Texniki_Hell.docx`) qərarların işlək kod versiyası.

**Status:** `dotnet build` təmiz keçir (0 warning) · 24 unit test uğurludur · PostgreSQL migrasiyası hazırdır.

---

## 1. Tez başlanğıc

Tələb olunanlar: **.NET 8 SDK** və işləyən **PostgreSQL 14+**.

### Addım 1 — Bazanı yaradın

pgAdmin-də (və ya `psql` ilə) boş baza yaradın:

```sql
CREATE DATABASE "CompanyManagement";
```

Cədvəlləri yaratmağa ehtiyac yoxdur — onları migrasiya yaradacaq.

### Addım 2 — Bağlantı sətrini yazın

`src/CompanyManagement.API/appsettings.json` faylında `Password=CHANGE_ME` yerinə
öz PostgreSQL şifrənizi qoyun:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=CompanyManagement;Username=postgres;Password=CHANGE_ME"
}
```

Şifrəni fayla yazmaq istəmirsinizsə user-secrets işlədin:

```bash
cd src/CompanyManagement.API
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=CompanyManagement;Username=postgres;Password=<şifrə>"
```

### Addım 3 — Gizli açarları təyin edin

```bash
cd src/CompanyManagement.API
dotnet user-secrets set "Jwt:Secret" "<ən azı 32 simvolluq təsadüfi açar>"
dotnet user-secrets set "Seed:AdminPassword" "<ilkin admin şifrəsi>"
```

`Jwt:Secret` təyin edilməyibsə tətbiq **qəsdən işə düşmür** — boş və ya zəif açarla
production-a çıxmaq riskini aradan qaldırmaq üçün.

### Addım 4 — Migrasiyanı tətbiq edin

Terminaldan (solution qovluğundan):

```bash
dotnet tool install --global dotnet-ef --version 8.*

dotnet ef database update \
  --project src/CompanyManagement.Infrastructure \
  --startup-project src/CompanyManagement.API
```

Və ya Visual Studio-da **Package Manager Console** vasitəsilə:

```powershell
# Default project: CompanyManagement.Infrastructure
# Startup project: CompanyManagement.API
Update-Database
```

Sonda `Done.` görünməlidir. `Update-Database` tanınmırsa, PMC-ni bağlayıb yenidən açın —
cmdlet-lər `Microsoft.EntityFrameworkCore.Tools` paketindən yalnız konsol başlayanda yüklənir.

Uğurlu migrasiyadan sonra pgAdmin-də 8 cədvəl görünəcək: `Departments`, `Employees`,
`Users`, `PasswordHistory`, `RefreshTokens`, `PayrollRuns`, `SalaryPayments` və
`__EFMigrationsHistory`.

Sxemi dəyişdiyiniz halda yeni migrasiya:

```bash
dotnet ef migrations add <Ad> \
  --project src/CompanyManagement.Infrastructure \
  --startup-project src/CompanyManagement.API \
  --output-dir Persistence/Migrations
```

### Addım 5 — İşə salın

```bash
cd src/CompanyManagement.API
dotnet run
```

Swagger: **https://localhost:7001/swagger**

### Addım 6 — Testlər

```bash
dotnet test
```

---

## 1.1. İlk giriş (admin hesabı)

Tətbiq ilk dəfə işə düşəndə seeder admin hesabını özü yaradır:

| Sahə | Dəyər |
|---|---|
| Email | `admin@company.local` (`Seed:AdminEmail` ilə dəyişilir) |
| Şifrə | Addım 3-də `Seed:AdminPassword` kimi təyin etdiyiniz şifrə |

Loglarda `İlkin admin hesabı yaradıldı: admin@company.local` sətrini görməlisiniz.

### Giriş

`POST /api/auth/login`

```json
{
  "email": "admin@company.local",
  "password": "<Seed:AdminPassword dəyəri>"
}
```

Cavabda `accessToken` gəlir. Swagger-də yuxarıdakı **Authorize** düyməsinə basıb
token-i yapışdırın (`Bearer` sözünü yazmayın).

### Şifrəni dəyişmək məcburidir

Seed edilmiş hesabda `MustChangePassword = true` olur. Bu mərhələdə `login` işləyir,
amma digər endpoint-lər **403** və `PASSWORD_EXPIRED` qaytarır. Ona görə ilk addım:

`POST /api/auth/change-password` (access token ilə)

```json
{
  "currentPassword": "<ilkin şifrə>",
  "newPassword": "Yeni#Sifre2026",
  "confirmPassword": "Yeni#Sifre2026"
}
```

Cavab **204 No Content**. Şifrə dəyişəndə bütün mövcud sessiyalar bağlanır — **yenidən
login edin**, yeni token ilə bütün endpoint-lər açılır.

Yeni şifrənin tələbləri: ən azı 8 simvol, böyük hərf, kiçik hərf, rəqəm və xüsusi simvol.
Son 1 ildə istifadə etdiyiniz şifrə qəbul edilmir.

### Digər istifadəçilər

Hazırda yalnız admin hesabı seed olunur. Rəhbər və işçi hesabları üçün
`UsersController` hələ yazılmayıb (bax: bölmə 9) — test üçün onları bazada `Users`
cədvəlinə əl ilə əlavə etmək lazımdır (`Role`: 0 = Employee, 1 = Admin,
2 = DepartmentManager), `PasswordHash` isə BCrypt formatında olmalıdır.

## 2. Texnologiyalar

| Təbəqə | Texnologiya | Səbəb |
|---|---|---|
| Runtime | .NET 8 | LTS versiya |
| API | ASP.NET Core Web API | Tapşırıqda tövsiyə olunub |
| ORM | EF Core 8 | Tələb olunan ORM |
| Baza | PostgreSQL (Npgsql) | Tam tranzaksiya dəstəyi, açıq mənbə |
| Auth | JWT Bearer + Refresh Token | Stateless access, bazada revoke olunan refresh |
| Şifrə | BCrypt.Net-Next (work factor 12) | Salt daxilindədir, work factor tənzimlənir |
| Validasiya | Data annotations + FluentValidation | Annotation sxemi təsvir edir, FluentValidation bazaya baxan qaydaları yoxlayır |
| Mapping | AutoMapper | Entity və DTO-ların ayrılması |
| Log | Serilog | Struktur log, konsol + gündəlik fayl |
| Sənədləşmə | Swagger / Swashbuckle | API-nin əl ilə testi |
| Test | xUnit + EF Core SQLite (in-memory) | Unikal indeks və tranzaksiya dəstəyi |

## 3. Layihə strukturu

```
CompanyManagement.sln
│
├── src/
│   ├── CompanyManagement.Domain/          # Entity-lər, enum-lar, domain exception-ları
│   ├── CompanyManagement.Application/     # Biznes məntiqi, DTO, validator, mapping
│   ├── CompanyManagement.Infrastructure/  # EF Core, təhlükəsizlik, migrasiyalar
│   └── CompanyManagement.API/             # Kontrollerlər, middleware, DI
│
└── tests/
    └── CompanyManagement.UnitTests/
```

**Asılılıq istiqaməti:** `API → Infrastructure → Application → Domain`.
Domain heç bir NuGet paketinə istinad etmir — biznes modeli EF Core-dan asılı deyil.

## 4. Endpoint-lər

| Metod və yol | Təsvir | Giriş |
|---|---|---|
| POST `/api/auth/login` | Giriş, token cütlüyü | Hamı |
| POST `/api/auth/refresh` | Token yeniləmə (rotasiya ilə) | Hamı |
| POST `/api/auth/change-password` | Şifrə dəyişmə | Giriş edən |
| POST `/api/auth/logout` | Refresh token-in ləğvi | Giriş edən |
| GET `/api/departments` | Departament siyahısı | Admin, Rəhbər (öz) |
| GET `/api/departments/{id}` | Bir departament | Admin, Rəhbər (öz) |
| GET `/api/departments/{id}/employees` | Departamentin işçiləri | Admin, Rəhbər (öz) |
| POST `/api/departments` | Yeni departament | Admin |
| PUT `/api/departments/{id}` | Departamenti redaktə | Admin |
| DELETE `/api/departments/{id}` | Departamenti deaktiv etmə | Admin |
| GET `/api/employees` | İşçi siyahısı (səhifələnmiş) | Admin, Rəhbər (öz) |
| GET `/api/employees/me` | Öz şəxsi məlumatı | Giriş edən |
| GET `/api/employees/{id}` | Bir işçinin məlumatı | Admin, Rəhbər (öz) |
| POST `/api/employees` | Yeni işçi | Admin, Rəhbər (öz) |
| PUT `/api/employees/{id}` | İşçi məlumatlarının redaktəsi | Admin |
| PATCH `/api/employees/{id}/status` | Aktiv / deaktiv | Admin, Rəhbər (öz) |
| POST `/api/payroll/run` | Ay üzrə maaş ödənişi | Admin |
| GET `/api/payroll/runs` | Ödəniş tarixçəsi | Admin |
| GET `/api/payroll/runs/{id}/payments` | Bir ödənişin detalları | Admin |

## 5. Əsas texniki qərarlar

**Təkrar maaş ödənişinə qarşı iki səviyyəli qoruma.** Kod səviyyəsində həmin ay üçün
`PayrollRun` qeydi yoxlanılır (istifadəçiyə aydın mesaj üçün), baza səviyyəsində isə
`PayrollRun(Year, Month)` və `SalaryPayment(EmployeeId, Year, Month)` üzərində unikal
indekslər var. Paralel iki sorğu kod yoxlamasından keçsə belə, bazaya yalnız biri yaza
bilər — ikincisi 409 Conflict alır. Bütün əməliyyat tranzaksiya daxilindədir.

**Ödəniş anındaki maaş dondurulur.** `SalaryPayment.Amount` işçinin o andakı maaşının
kopyasıdır — maaş sonradan dəyişəndə keçmiş ödəniş sətirləri təsirlənmir.

**İşçi və istifadəçi ayrı anlayışdır.** Admin heç bir departamentin işçisi olmaya bilər,
amma login hesabı olmalıdır. Eyni zamanda işçinin hesabı deaktiv edilə bilər, halbuki
işçi qeydi tarixçə üçün bazada qalmalıdır.

**Şifrə siyasəti.** 30 günlük müddət `PasswordChangedAt` ilə, "1 şifrə ildə bir dəfə"
tələbi isə `PasswordHistory` cədvəli ilə təmin olunur. BCrypt hər dəfə fərqli salt
istifadə etdiyi üçün hash-lər sətir kimi müqayisə edilə bilməz — hər tarixçə sətrinə
qarşı ayrıca `Verify` çağırılır.

**Refresh token bazada açıq saxlanılmır.** Yalnız SHA-256 hash saxlanılır. Token bir
dəfə istifadə olunur; ləğv olunmuş token təkrar gələrsə (oğurlanma əlaməti) istifadəçinin
bütün sessiyaları bağlanır.

**Silmə əvəzinə deaktiv etmə.** Fiziki silinmə ödəniş tarixçəsini korlayır və mühasibat
üçün qəbuledilməzdir.

**Validasiya iki mexanizmlə, amma bir cavab formatı ilə.** Data annotation-lar sadə
qaydaları (məcburilik, uzunluq, aralıq) tutur və eyni zamanda Swagger sxemini
sənədləşdirir; FluentValidation isə bazaya müraciət edən qaydaları (unikal departament
adı, unikal email) yoxlayır. FluentValidation-un `AddFluentValidationAutoValidation()`
mexanizmi sinxrondur və `MustAsync` qaydalarını icra edə bilmir, ona görə validasiya
`ValidationFilter` (asinxron action filter) vasitəsilə aparılır. Hər iki mexanizmin
nəticəsi tək `ValidationProblemDetails` cavabında birləşir, sahə başına bir mesaj.

**Check constraint-lər standart sintaksisdədir.** `HasCheckConstraint`-ə verilən SQL
mətni DDL-ə hərfi köçürülür — identifikatorlar qoşa dırnaqla (`"Age"`) yazılıb, çünki
kvadrat mötərizə yalnız SQL Server-də işləyir.

**Siyahılarda filtr, təkcə icazə yoxlaması deyil.** Rəhbər üçün "icazə var / yox"
yoxlaması kifayət etmir — sorğunun özü onun departamenti ilə məhdudlaşdırılır.

## 6. Sənəddən fərqlənən yerlər

Dörd qərar sənəddəki koddan fərqlidir və hər biri şüurludur:

1. **`IAppDbContext` interfeysi.** Sənəddəki kod servislərdə birbaşa `AppDbContext`
   istifadə edir, lakin bu, elan olunan asılılıq istiqamətini (*Infrastructure →
   Application*) pozur. İnterfeys hər ikisini uzlaşdırır.
2. **Unikal indeks pozuntusunun tanınması provayderdən asılı deyil.** Sənəddəki
   `SqlException { Number: 2601 or 2627 }` yoxlaması Application qatını SQL Server-ə
   bağlayırdı.
3. **Baza olaraq SQL Server əvəzinə PostgreSQL.** Sənəddə SQL Server göstərilib, lakin
   layihə PostgreSQL üzərində işlədilir. Kodda provayder-spesifik heç nə yoxdur (raw SQL,
   `rowversion`, SQL Server exception kodları) — dəyişən yalnız `UseNpgsql`, NuGet paketi
   və bağlantı sətridir.
4. **Testlərdə InMemory əvəzinə SQLite in-memory.** InMemory provider unikal indeksləri
   və real tranzaksiyanı təqlid etmir — bu məhdudiyyət sənəddə də qeyd olunub. SQLite
   ilə təkrar ödəniş ssenarisi baza səviyyəsində də yoxlanıla bilir.

## 7. Testlər (24 test)

Risk ən yüksək olan yerlərə fokuslanıb:

- **Maaş ödənişi (7):** təkrar icra → 409; deaktiv işçiyə ödəniş getmir; ödəniş anındaki
  maaş dondurulur; gələcək ay bloklanır; aktiv işçi yoxdursa xəta; baza səviyyəsində
  unikal indeksin işləməsi; yanlış ay.
- **Autentifikasiya (9):** şifrə tarixçəsi (1 il daxilində rədd, kənarda qəbul); yeni
  şifrə cari ilə eyni ola bilməz; şifrə dəyişəndə sessiyalar bağlanır; 5 uğursuz cəhddən
  sonra bloklanma; refresh token bazada hash kimi saxlanılır; istifadə olunmuş token
  təkrar gələndə bütün sessiyalar bağlanır; 30 günlük müddət; deaktiv hesab.
- **İşçi idarəetməsi (8):** rəhbərin öz/başqa departamenti; siyahı izolyasiyası; təkrar
  email; deaktiv etmə qeydi silmir; qismən update; not found; mapping konfiqurasiyası.

### Testlərin tapdığı və düzəldilən defekt

`UpdateEmployeeRequest → Employee` mapping-i `ForAllMembers(Condition(value != null))`
istifadə edirdi. `int?` / `decimal?` mənbə sahəsi `int` / `decimal` təyinat sahəsinə
köçürüləndə AutoMapper şərtə artıq çevrilmiş dəyəri (`null` əvəzinə `0`) ötürür —
nəticədə qismən update zamanı göndərilməyən `Age` sahəsi 0-a düşür və
`CK_Employee_Age` constraint-i pozulurdu. Şərtlər indi hər sahə üçün ayrıca, mənbənin
özünə (`HasValue`) baxmaqla yazılıb.

## 8. Bilinən risklər

**AutoMapper NU1903 / CVE-2026-32933.** AutoMapper sikl (self-referential) obyekt
qraflarında rekursiya limitini tətbiq etmir. Yamaq yalnız kommersiya lisenziyalı
15.1.1+ versiyalarındadır; açıq lisenziyalı 13.x və 14.x üçün yamaq buraxılmayacaq.
Bu layihədə mapping yalnız yastı DTO və entity cütlükləri arasındadır, xaricdən gələn
məlumat sikl yaratmır — hücum vektoru mövcud deyil. Xəbərdarlıq `NoWarn="NU1903"` ilə
susdurulub, səbəbi `CompanyManagement.Application.csproj` faylındakı şərhdə yazılıb.

## 9. Bu versiyada olmayan hissələr

- **İstifadəçi (login hesabı) idarəetməsi** — sənədin endpoint cədvəlində
  yoxdur. Hazırda yalnız seed edilmiş admin hesabı mövcuddur; rəhbər və işçi hesablarını
  yaratmaq üçün admin-only `UsersController` əlavə edilməlidir.
- **Real bank inteqrasiyası** — hazırda "ödəniş" yalnız daxili qeyd kimi yazılır.
  Faktiki köçürmə üçün ödəniş provayderi və outbox pattern lazımdır.
- **Audit log** — loglarda var, amma ayrıca sorğulana bilən cədvəl daha yaxşı olardı.
- **Email bildirişi** — şifrənin müddəti bitməzdən 3 gün əvvəl xəbərdarlıq.
- **İki faktorlu autentifikasiya (2FA)** — xüsusən admin hesabı üçün.
- **Rate limiting** — login endpoint-inə IP əsaslı məhdudiyyət (hazırda yalnız hesab
  səviyyəsində bloklanma var).
- **Integration testlər** — Testcontainers ilə real PostgreSQL üzərində.
- **Frontend** — tapşırıqda optional göstərilib, API Swagger ilə sənədləşdirilib.