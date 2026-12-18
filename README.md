# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| Öğrenci No | B241210029 |
| Ad Soyad | Zeynep Uludağ |
| Ders Grubu | 1B |
| GitHub | https://github.com/zeynepuld/VetClinicSystem |

Sakarya Üniversitesi Bilgisayar Mühendisliği, 2026-2027 Güz Dönemi, Web Programlama proje ödevi.

---

## 1. Proje Tanıtımı

Bu proje, ASP.NET Core MVC ile yazılmış bir veteriner kliniği uygulamasıdır. Hayvan sahipleri evcil hayvanlarını kaydeder ve veterinerin müsait olduğu saatlere randevu alır. Veteriner randevuyu onaylar, muayeneyi yapar ve muayene notunu yazar. Aşı kayıtları ve muayene geçmişi hayvanın detay sayfasında görünür. Uygulamada ayrıca bir REST API, bir MCP sunucusu ve bu sunucuyu kullanan bir yapay zekâ sohbet asistanı vardır.

Sistemde üç rol vardır.

**Admin**
- İşlemleri (muayene, aşı vb.) ekler, düzenler, siler.
- Veteriner ekler, düzenler, siler (fotoğraf, kısa açıklama, uzmanlık, yaptığı işlemler). Her veterinerin bir giriş hesabı olur.
- Veterinerlerin haftalık müsaitlik saatlerini girer.
- Klinik bilgilerini ve çalışma saatlerini düzenler.
- Bütün hayvanları ve bütün randevuları görür ve yönetir.
- Randevuları onaylar veya reddeder, randevu siler, aşı kaydı ekler.

**Veteriner**
- Klinikteki bütün hayvanları ve sadece kendisine ait randevuları görür.
- Kendi randevularını onaylar, reddeder ve tamamlar. Tamamlarken muayene notu yazar.
- Aşı kaydı ekler, düzenler, siler.
- Randevu oluşturamaz, düzenleyemez, iptal edemez.

**Üye (hayvan sahibi)**
- "Üye Ol" sayfasından kendisi kayıt olur.
- Kendi hayvanlarını ekler, düzenler, siler.
- Kendi hayvanları için randevu alır, randevusunu düzenler veya iptal eder.
- Hayvanının aşı kayıtlarını ve muayene geçmişini görür.

### Randevu kuralları

Kurallar `Services/AppointmentService.cs` içindedir. Web sayfaları, REST API ve MCP sunucusu aynı kuralları kullanır.

| Konu | Kural |
|---|---|
| Yeni randevu | Durumu her zaman **Bekliyor** olarak başlar. Süre ve ücret işlemden kopyalanır. |
| Kim alabilir | Üye sadece kendi hayvanına, Admin herhangi bir hayvana. Veteriner randevu alamaz. |
| Saat kuralları | Başlangıç gelecekte olmalı. Veteriner bu işlemi yapıyor olmalı. Klinik o gün açık olmalı ve randevu çalışma saatleri içinde kalmalı. Randevu, veterinerin o günkü müsaitlik aralıklarından birinin tamamen içinde olmalı. |
| Çakışma | Veterinerin veya hayvanın başka bir aktif (Bekliyor ya da Onaylandı) randevusuyla çakışamaz. Uç uca randevular çakışma sayılmaz. |
| Onay / Red | Admin bütün randevularda, veteriner sadece kendi randevusunda yapabilir. Sadece Bekliyor durumundaki randevu onaylanır veya reddedilir. Saati geçmiş randevu onaylanamaz, ama reddedilebilir. |
| Tamamlama | Sadece randevunun kendi veterineri yapabilir (Admin dahil başkası yapamaz). Sadece Onaylandı durumundaki randevu, randevu günü geldiyse tamamlanır. Muayene notu (tanı, tedavi planı, kilo) aynı anda kaydedilir. Kilo girildiyse hayvanın kilosu da güncellenir. |
| Düzenleme ve iptal | Sadece Admin ve Üye yapabilir. Sadece Bekliyor veya Onaylandı durumundaki randevu değiştirilebilir. Üye, randevuya **24 saatten fazla** varken düzenleyebilir veya iptal edebilir. Admin için 24 saat sınırı yoktur. |
| 7 gün kuralı | Düzenlemede yeni tarih, randevunun mevcut tarihinden en fazla **7 gün sonra** olabilir. Daha erkene almak serbesttir. |
| Düzenleme sonrası | İşlem, veteriner veya saat değiştiyse randevu tekrar **Bekliyor** olur. Hiçbir şey değişmediyse olduğu gibi kalır. |
| İptal | Kayıt silinmez, durumu **İptal Edildi** olur. |

### Silme kuralları

| Kayıt | Kural |
|---|---|
| Randevu | Sadece Admin siler. Muayene notu olan (Tamamlandı) randevu silinemez. |
| Hayvan | Bekliyor, Onaylandı veya Tamamlandı durumunda randevusu varsa silinemez. Silinince iptal edilmiş ve reddedilmiş randevuları ile aşı kayıtları da silinir. |
| Veteriner | Herhangi bir randevusu varsa silinemez. Hesabına kayıtlı hayvan varsa silinemez. Silinince giriş hesabı ve fotoğrafı da silinir. |
| İşlem | Herhangi bir randevuda kullanıldıysa silinemez. |

Randevu durumları: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi.

---

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil ve çatı | C#, ASP.NET Core MVC (.NET 10), Razor görünümleri |
| Veritabanı | SQL Server LocalDB |
| ORM | Entity Framework Core 10 (Code First, migration) |
| Kimlik doğrulama | ASP.NET Core Identity: site için cookie, MCP için bearer token |
| REST API | ASP.NET Core Web API controller'ları (`[ApiController]`) |
| MCP sunucusu | ModelContextProtocol.AspNetCore 2.4.1 (Streamable HTTP) |
| Yapay zekâ | Google Gemini API, model `gemini-3.5-flash-lite` |
| Arayüz | Bootstrap 5.3.3, Bootstrap Icons, açık ve koyu tema |
| İstemci doğrulama | jQuery 3.7.1, jQuery Validation, jQuery Validation Unobtrusive |

---

## 3. Mimari

```mermaid
flowchart TD
    Tarayici["Tarayıcı"] --> MVC["MVC sayfaları<br/>(Controller + Razor)"]
    RestIstemci["REST istemcisi"] --> API["REST API<br/>/api/..."]
    McpIstemci["MCP istemcisi<br/>(MCP Inspector, Claude Code)"] --> MCP["MCP sunucusu<br/>/mcp"]
    Sohbet["AI Asistan sohbeti"] --> Gemini["GeminiChatService"]
    Gemini <-->|"hangi araç çağrılacak?"| GoogleAPI["Gemini API"]
    Gemini -->|"MCP istemcisi olarak,<br/>kullanıcının token'ı ile"| MCP
    MVC --> S["Services katmanı<br/>(iş kuralları)"]
    API --> S
    MCP --> S
    S --> EF["EF Core<br/>(AppDbContext)"]
    EF --> DB[("SQL Server LocalDB")]
```

İş kuralları sadece bir kez, `Services` katmanında yazıldı; sayfalar, API, MCP sunucusu ve sohbet bu servisleri çağırır.

---

## 4. Veritabanı (ER Diyagramı)

Diyagram `Models` klasöründeki sınıflardan ve `Data/AppDbContext.cs` içindeki ilişkilerden çıkarıldı. `AppUser`, Identity'nin kullanıcı tablosudur (`AspNetUsers`). Roller Identity'nin kendi tablolarında tutulur.

```mermaid
erDiagram
    AppUser ||--o{ Pet : "sahibidir"
    AppUser |o--o| Vet : "giriş hesabı"
    Pet ||--o{ Vaccination : "aşıları"
    Pet ||--o{ Appointment : "randevuları"
    Vet ||--o{ Appointment : "randevuları"
    Treatment ||--o{ Appointment : "işlemi"
    Appointment ||--o| ExamNote : "muayene notu"
    Vet ||--o{ Availability : "müsaitlikleri"
    Vet }o--o{ Treatment : "yaptığı işlemler (TreatmentVet)"
    Vet }o--o{ Profession : "uzmanlıkları (ProfessionVet)"
    Clinic ||--o{ WorkingHour : "çalışma saatleri"

    AppUser {
        string Id PK
        string Email
        string UserName
        string FullName
    }
    Pet {
        int Id PK
        string Name
        PetType PetType
        string Breed
        DateOnly BirthDate
        decimal WeightKg
        string OwnerId FK
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        DateOnly AdministeredDate
        DateOnly NextDueDate "boş olabilir"
    }
    Appointment {
        int Id PK
        int PetId FK
        int TreatmentId FK
        int VetId FK
        DateTime StartTime
        int DurationMinutes
        decimal Price
        AppointmentState State
        DateTime CreatedAt
    }
    ExamNote {
        int Id PK
        int AppointmentId FK
        string Diagnosis
        string TreatmentPlan
        decimal WeightKg
        DateTime CreatedAt
    }
    Treatment {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
    }
    Vet {
        int Id PK
        string FullName
        string Title
        string PhotoPath
        string Bio
        string UserId FK "boş olabilir"
    }
    Availability {
        int Id PK
        int VetId FK
        DayOfWeek DayOfWeek
        TimeOnly StartTime
        TimeOnly EndTime
    }
    Profession {
        int Id PK
        string Name
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
    }
    WorkingHour {
        int Id PK
        int ClinicId FK
        DayOfWeek DayOfWeek
        TimeOnly OpenTime
        TimeOnly CloseTime
        bool IsClosed
    }
```

Notlar:
- Randevunun hayvan, veteriner ve işlem ilişkileri `Restrict` olarak ayarlandı. Randevusu olan kayıt silinince randevular kendiliğinden silinmez.
- `Pet.Owner` ve `Vet.User` ilişkileri de `Restrict`.
- `TreatmentVet` ve `ProfessionVet`, EF Core'un çoka çok ilişki için kendisi oluşturduğu ara tablolardır.

---

## 5. Kurulum

Gerekenler: .NET 10 SDK, SQL Server LocalDB (Visual Studio ile gelir), EF Core aracı (`dotnet tool install --global dotnet-ef`).

1. Projeyi indirin:

   ```bash
   git clone https://github.com/zeynepuld/VetClinicSystem.git
   cd VetClinicSystem
   ```

2. Veritabanı bağlantısını user-secrets'a yazın. Ayarın adı `ConnectionStrings:DefaultConnection`:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=VetClinicSystemDb;Trusted_Connection=True;TrustServerCertificate=True"
   ```

3. (İsteğe bağlı) AI Asistan sohbeti için Gemini API anahtarını ekleyin. Anahtar yoksa site normal çalışır; sadece sohbet yerine "AI asistan henüz yapılandırılmamış" bilgisi görünür.

   ```bash
   dotnet user-secrets set "Gemini:ApiKey" "API_ANAHTARINIZ"
   ```

4. Veritabanını oluşturun:

   ```bash
   dotnet ef database update
   ```

5. Uygulamayı çalıştırın ve tarayıcıda açın:

   ```bash
   dotnet run --launch-profile http
   ```

   Adres: http://localhost:5081

Uygulama ilk açılışta rolleri, admin hesabını, klinik bilgilerini, örnek işlemleri, uzmanlıkları ve bir örnek veterineri kendisi oluşturur (`Data/SeedData.cs`).

Depoda hiçbir gizli bilgi yoktur. Bağlantı dizesi ve Gemini anahtarı sadece user-secrets'ta durur. `appsettings.json` içinde sadece model adı (`Gemini:Model`) vardır.

---

## 6. Hazır Hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241210029@sakarya.edu.tr | sau |
| Veteriner | vet@klinik.com | vet |

Üye hesabı hazır gelmez. Üyeler sitedeki "Üye Ol" sayfasından kendileri kayıt olur ve otomatik olarak Üye rolü alır.

---

## 7. Ekran Görüntüleri

**Ana sayfa (açık tema)**

![Ana sayfa](docs/screenshots/home.png)

**Ana sayfa (koyu tema)**

![Ana sayfa koyu tema](docs/screenshots/home-dark.png)

**Giriş sayfası**

![Giriş](docs/screenshots/login.png)

**Randevular (Admin görünümü: onayla, reddet, iptal et, sil)**

![Randevular](docs/screenshots/appointments.png)

**Yeni randevu formu**

![Yeni randevu](docs/screenshots/appointment-create.png)

**Hayvan detayı (aşı kayıtları ve muayene geçmişi)**

![Hayvanlar](docs/screenshots/pets.png)

**Admin yönetim menüsü**

![Admin menüsü](docs/screenshots/admin-menu.png)

**AI Asistan sayfası: geliştirici bölümü (MCP adresi ve token)**

![AI Asistan](docs/screenshots/assistant.png)

**AI Asistan sohbeti**

![Sohbet](docs/screenshots/chat.png)

**Sohbette çağrılan MCP araçları**

![Sohbette kullanılan araçlar](docs/screenshots/chat-tools.png)

---

## 8. REST API

| Metot | Adres | Kim kullanabilir | Açıklama |
|---|---|---|---|
| POST | `api/auth/token` | Herkes | E-posta ve şifre ile MCP için bearer token verir (1 saat geçerli). Hatalı giriş: 401. |
| GET | `api/treatments` | Herkes | Bütün işlemler, ada göre sıralı. İsteğe bağlı `?maxPrice=` ile fiyat filtresi. **(LINQ)** |
| GET | `api/treatments/{id}` | Herkes | Tek işlem, yoksa 404. |
| GET | `api/vets` | Herkes | Veterinerler ve yaptıkları işlemler. İsteğe bağlı `?treatmentId=` ile sadece o işlemi yapanlar. **(LINQ)** |
| GET | `api/appointments` | Giriş yapmış kullanıcı | Kullanıcının görebildiği randevular. İsteğe bağlı `?state=`, `?from=`, `?to=` filtreleri. **(LINQ)** |
| GET | `api/appointments/{id}` | Giriş yapmış kullanıcı | Tek randevu. Yoksa veya kullanıcı göremiyorsa 404. |
| POST | `api/appointments` | Admin, Üye | Yeni randevu. Başarılıysa 201 ve `Location` başlığı, kural hatasında 400. |
| POST | `api/appointments/{id}/cancel` | Admin, Üye | Randevuyu iptal eder. 200, 400 veya 404 döner. |

**(LINQ)** ile işaretli uçlar, servisten gelen listeyi controller içinde LINQ (`Where`, `Select`) ile filtreler ve DTO'ya çevirir.

Görme kuralı randevu sayfalarıyla aynıdır: Admin hepsini, veteriner kendi randevularını, üye kendi hayvanlarının randevularını görür.

`api/appointments` uçları sitenin giriş cookie'si ile çalışır (önce sitede giriş yapılır). Giriş yoksa 401, rol yetmiyorsa 403 döner; giriş sayfasına yönlendirme yapılmaz. `api/auth/token` ile alınan token sadece MCP sunucusu (`/mcp`) içindir.

### Örnek: token alma

İstek:

```http
POST /api/auth/token HTTP/1.1
Host: localhost:5081
Content-Type: application/json

{
  "email": "uye@ornek.com",
  "password": "sifre123"
}
```

Cevap (`200 OK`):

```json
{
  "tokenType": "Bearer",
  "accessToken": "TOKEN",
  "expiresIn": 3600,
  "refreshToken": "REFRESH_TOKEN"
}
```

### Örnek: randevu oluşturma

İstek (sitede giriş yapmış bir üyenin cookie'si ile):

```http
POST /api/appointments HTTP/1.1
Host: localhost:5081
Content-Type: application/json
Cookie: .AspNetCore.Identity.Application=COOKIE

{
  "petId": 3,
  "treatmentId": 1,
  "vetId": 1,
  "date": "2026-12-22",
  "time": "15:00"
}
```

Cevap (`201 Created`, `Location: http://localhost:5081/api/appointments/15`):

```json
{
  "id": 15,
  "petId": 3,
  "petName": "Pamuk",
  "treatmentId": 1,
  "treatmentName": "Genel Muayene",
  "vetId": 1,
  "vetName": "Zeynep Yilmaz",
  "startTime": "2026-12-22T15:00:00",
  "endTime": "2026-12-22T15:30:00",
  "durationMinutes": 30,
  "price": 550.00,
  "state": "Pending"
}
```

Kurala uymayan istekte (örneğin klinik o gün kapalıysa) `400 Bad Request` döner ve hata, ilgili alanın adıyla gelir:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Date": [ "Klinik bu gun kapali." ]
  }
}
```

---

## 9. MCP Sunucusu ve Yapay Zekâ Asistanı

### MCP sunucusu

- Adres: `http://localhost:5081/mcp` (Streamable HTTP).
- Her istekte `Authorization: Bearer TOKEN` başlığı gerekir. Token yoksa veya geçersizse 401 döner. Site cookie'si burada kabul edilmez.
- Araçlar token'daki kullanıcı adına çalışır. Kullanıcı ve rol token'dan okunur, istemci bunu değiştiremez.
- Araçlar sadece kullanıcının görmeye yetkili olduğu verileri döndürür. Kurallar sitedeki ile aynıdır, çünkü araçlar da aynı servisleri çağırır.
- Veri yazan araçlar (`create_appointment`, `cancel_appointment`) veterinerin araç listesinde hiç görünmez. Veteriner bunları çağırırsa yetki hatası alır.

| Araç | Ne yapar | Roller | Tür |
|---|---|---|---|
| `whoami` | Giriş yapan kullanıcının adını, e-postasını ve rolünü verir. | Hepsi | Okuma |
| `list_treatments` | İşlemleri süre ve ücretleriyle listeler. İsteğe bağlı `maxPrice`. | Hepsi | Okuma |
| `list_vets` | Veterinerleri ve yaptıkları işlemleri listeler. İsteğe bağlı `treatmentId`. | Hepsi | Okuma |
| `list_my_pets` | Hayvanları listeler. Admin ve veteriner hepsini, üye sadece kendi hayvanlarını görür. | Hepsi | Okuma |
| `get_pet_vaccinations` | Hayvanın aşılarını adıyla getirir: yapılan aşılar ve yaklaşan dozlar. Aşı yoksa "Pamuk icin kayitli asi bulunmuyor." gibi bir mesaj döner. | Hepsi | Okuma |
| `list_my_appointments` | Randevuları listeler. Admin hepsini, veteriner kendi randevularını, üye kendi hayvanlarının randevularını görür. İsteğe bağlı `state`, `from`, `to`. | Hepsi | Okuma |
| `create_appointment` | Yeni randevu oluşturur, durum Bekliyor olur. Randevu kurallarının hepsi uygulanır. | Admin, Üye | Yazma |
| `cancel_appointment` | Randevuyu iptal eder. Üye için 24 saat kuralı geçerlidir. | Admin, Üye | Yazma |

### AI Asistan sohbeti

AI Asistan sayfasındaki sohbet, kendi MCP sunucumuza bağlanan bir **MCP istemcisidir**. Akış şöyledir:

1. Kullanıcı soruyu yazar. Sunucu, giriş yapmış kullanıcı için bir token üretir.
2. `Services/GeminiChatService.cs`, bu token ile `/mcp` adresine bağlanır ve araç listesini alır.
3. Soru ve araç listesi Gemini'ye (`gemini-3.5-flash-lite`) gönderilir. Hangi aracın çağrılacağına Gemini karar verir.
4. Araç çağrısı bizim `/mcp` sunucumuz üzerinden, kullanıcının kendi token'ı ile yapılır. Yani sohbet de kullanıcının yetkisinin dışına çıkamaz.
5. Sonuç Gemini'ye geri verilir, Gemini cevabı yazar. Cevabın altında kullanılan araçlar küçük etiketler olarak görünür.

Diğer özellikler:
- Asistan randevu oluşturmadan veya iptal etmeden önce bilgileri (hayvan, işlem, veteriner, tarih, saat) özetler ve onay ister. Aracı sadece kullanıcı "evet" dedikten sonra çağırır.
- Asistanın yapamadığı işlerde (örneğin aşı ekleme) hangi sayfanın kullanılacağını söyler.
- Sohbet geçmişi sadece tarayıcıda tutulur. Bir sohbet en fazla 20 mesaj, bir mesaj en fazla 1000 karakter olabilir.
- Gemini geçici bir hata verirse (503, 429 veya zaman aşımı) istek bir kez daha denenir.

MCP istemcisinden araç çağrılmasının ekran görüntüleri: `docs/screenshots/chat.png` ve `docs/screenshots/chat-tools.png` (bkz. [Ekran Görüntüleri](#7-ekran-görüntüleri)).

### Kendi MCP istemcinizle bağlanma

Token iki yoldan alınır:
- Sitede giriş yapıp AI Asistan sayfasında "Geliştirici" bölümünü açın ve "Token oluştur" düğmesine basın.
- Ya da `POST api/auth/token` ucunu kullanın (yukarıdaki örnek).

Token 1 saat geçerlidir. Uygulamayı `http` profiliyle çalıştırın; Node.js tabanlı istemciler geliştirme HTTPS sertifikasına güvenmeyebilir.

**MCP Inspector**

```bash
npx @modelcontextprotocol/inspector@1.0.9
```

| Ayar | Değer |
|---|---|
| Transport Type | Streamable HTTP |
| URL | `http://localhost:5081/mcp` |
| Connection Type | Via Proxy |
| Authentication > Custom Headers | `Authorization` = `Bearer TOKEN` |

Sonra **Connect**, **Tools > List Tools** ile araçlar görünür.

**Claude Code**

```bash
claude mcp add --transport http vetclinic http://localhost:5081/mcp --header "Authorization: Bearer TOKEN"
```

---

## 10. Güvenlik

| Konu | Uygulama |
|---|---|
| Başkasının kaydına erişim (IDOR) | Kayıtlar her zaman kullanıcının yetki filtresinden geçirilerek okunur. Başka bir kullanıcının hayvanı veya randevusu istendiğinde, sayfa da API de **404** döner. Kayıt var mı yok mu belli olmaz. MCP araçları da aynı mesajı verir. |
| Rol kontrolü | Controller'larda `[Authorize(Roles = ...)]` vardır. Servisler de rolü ayrıca kontrol eder (örneğin randevuyu sadece kendi veterineri tamamlayabilir). MCP'de yetkisi olmayan araçlar listede görünmez. |
| Anti-forgery | Bütün POST formlarında `[ValidateAntiForgeryToken]` kullanılır. Sohbet isteği de token'ı `RequestVerificationToken` başlığında gönderir. |
| Doğrulama | Sunucuda DataAnnotations ve `IValidatableObject` ile, tarayıcıda jQuery Validation ile. Sunucu tarafı her zaman çalışır. Formlarda entity yerine ViewModel kullanılır (over-posting'e karşı). |
| Dosya yükleme | Veteriner fotoğrafı sadece jpg, png veya webp olabilir, en fazla 2 MB. Sunucu dosyanın ilk baytlarına da bakar, uzantısı değiştirilmiş dosyayı kabul etmez. Dosya adı rastgele (Guid) verilir. |
| Gizli bilgiler | Bağlantı dizesi ve Gemini API anahtarı sadece user-secrets'ta durur, depoda yoktur. API anahtarı ve token cevaplara ve loglara yazılmaz. |
| Token | MCP token'ı Identity'nin bearer token şemasıyla üretilir, 1 saat geçerlidir ve hiçbir yerde saklanmaz. |

Not: Şifre kuralı, ödevde verilen `sau` şifresi kabul edilsin diye gevşetildi (en az 3 karakter).
