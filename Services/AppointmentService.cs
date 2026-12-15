// IAppointmentService'in uygulamasi. AppDbContext DI ile gelir
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class AppointmentService : IAppointmentService
{
    private readonly AppDbContext _context;

    public AppointmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetByOwnerAsync(string ownerId)
    {
        return await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Treatment)
            .Include(a => a.Vet)
            .Where(a => a.Pet.OwnerId == ownerId)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetAllAsync()
    {
        return await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Treatment)
            .Include(a => a.Vet)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetForViewAsync(int id, string userId, string role)
    {
        return await ViewableBy(userId, role)
            .AsNoTracking()
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Treatment)
            .Include(a => a.Vet)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Appointment?> GetForManageAsync(int id, string userId, string role)
    {
        return await ManageableBy(userId, role)
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Treatment)
            .Include(a => a.Vet)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Pet?> GetBookablePetAsync(int petId, string userId, string role)
    {
        var pets = role switch
        {
            "Admin" => _context.Pets,
            "Member" => _context.Pets.Where(p => p.OwnerId == userId),
            _ => _context.Pets.Where(p => false) // Veterinarian veya bilinmeyen rol: randevu alamaz
        };

        return await pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == petId);
    }

    public async Task<List<Vet>> GetVetsWithScheduleAsync()
    {
        return await _context.Vets
            .AsNoTracking()
            .Include(v => v.Treatments)
            .Include(v => v.Availabilities)
            .OrderBy(v => v.FullName)
            .ToListAsync();
    }

    public string? GetEditBlockReason(Appointment appointment, string role)
    {
        return GetBlockReason(appointment, role, "degistirilemez");
    }

    public string? GetCancelBlockReason(Appointment appointment, string role)
    {
        return GetBlockReason(appointment, role, "iptal edilemez");
    }

    public bool CanModify(Appointment appointment, string role)
    {
        return GetEditBlockReason(appointment, role) == null;
    }

    public bool IsTooLateForMember(Appointment appointment, string role)
    {
        var now = DateTime.Now;
        return role == "Member"
            && (appointment.State == AppointmentState.Pending || appointment.State == AppointmentState.Approved)
            && appointment.StartTime > now
            && appointment.StartTime <= now.AddHours(24);
    }

    public async Task<string?> CancelAsync(int id, string userId, string role)
    {
        // kayit yetki filtresinden gecirilerek okunur
        // (arayuzde bu durum once GetForManageAsync ile NotFound olarak yakalanir)
        var appointment = await GetForManageAsync(id, userId, role);
        if (appointment == null)
        {
            return "Randevu bulunamadi.";
        }

        // durum ve 24 saat kurali
        var blockReason = GetCancelBlockReason(appointment, role);
        if (blockReason != null)
        {
            return blockReason;
        }

        // iptal kaydi silmez, sadece durumunu degistirir
        appointment.State = AppointmentState.Cancelled;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<ValidationResult?> CreateAsync(int petId, int treatmentId, int vetId,
        DateOnly date, TimeOnly time, string userId, string role)
    {
        // kural 1: Member sadece kendi hayvanina, Admin herhangi bir hayvana randevu alabilir
        var pet = await GetBookablePetAsync(petId, userId, role);
        if (pet == null)
        {
            return Error(nameof(AppointmentFormViewModel.PetId), "Gecerli bir hayvan secin.");
        }

        // kural 2-7
        var ruleError = await CheckRulesAsync(petId, treatmentId, vetId, date, time, null);
        if (ruleError != null)
        {
            return ruleError;
        }

        // CheckRulesAsync islemin var oldugunu kontrol etti
        var treatment = await _context.Treatments.FindAsync(treatmentId);

        _context.Appointments.Add(new Appointment
        {
            PetId = petId,
            TreatmentId = treatmentId,
            VetId = vetId,
            StartTime = date.ToDateTime(time),
            // islemin o anki suresi ve ucreti kopyalanir (islem sonradan degisse de randevu etkilenmez)
            DurationMinutes = treatment!.DurationMinutes,
            Price = treatment.Price,
            State = AppointmentState.Pending,
            CreatedAt = DateTime.Now
        });
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<ValidationResult?> UpdateAsync(int id, int treatmentId, int vetId,
        DateOnly date, TimeOnly time, string userId, string role)
    {
        // kayit yetki filtresinden gecirilerek okunur. PetId formdan alinmaz, degismez
        // (arayuzde bu durum once GetForManageAsync ile NotFound olarak yakalanir)
        var appointment = await GetForManageAsync(id, userId, role);
        if (appointment == null)
        {
            return Error(string.Empty, "Randevu bulunamadi.");
        }

        // durum ve 24 saat kurali
        var blockReason = GetEditBlockReason(appointment, role);
        if (blockReason != null)
        {
            return Error(string.Empty, blockReason);
        }

        // hicbir sey degismediyse kayit (ve onay durumu) oldugu gibi kalir
        var startTime = date.ToDateTime(time);
        var changed = appointment.TreatmentId != treatmentId
            || appointment.VetId != vetId
            || appointment.StartTime != startTime;
        if (!changed)
        {
            return null;
        }

        // kural 2-8 (randevunun kendisi cakisma sayilmaz, 7 gun mevcut tarihten olculur)
        var ruleError = await CheckRulesAsync(appointment.PetId, treatmentId, vetId, date, time, appointment);
        if (ruleError != null)
        {
            return ruleError;
        }

        var treatment = await _context.Treatments.FindAsync(treatmentId);

        appointment.TreatmentId = treatmentId;
        appointment.VetId = vetId;
        appointment.StartTime = startTime;
        appointment.DurationMinutes = treatment!.DurationMinutes;
        appointment.Price = treatment.Price;
        // yeni saati veteriner tekrar onaylamali
        appointment.State = AppointmentState.Pending;

        await _context.SaveChangesAsync();
        return null;
    }

    // kural 2-8: olusturma ve duzenlemede ortak kontrol. ilk hatada durur
    // hata varsa ilgili alanin adi ve mesajiyla doner, kurallar gecerse null doner
    // current: duzenlenen randevu (olusturmada null). cakismada randevunun kendisi sayilmaz, 7 gun kurali buna gore
    private async Task<ValidationResult?> CheckRulesAsync(int petId, int treatmentId, int vetId,
        DateOnly date, TimeOnly time, Appointment? current)
    {
        var start = date.ToDateTime(time);
        var today = DateOnly.FromDateTime(DateTime.Today);

        // kural 2: baslangic gelecekte olmali
        if (date < today)
        {
            return Error(nameof(AppointmentFormViewModel.Date), "Randevu tarihi gecmiste olamaz.");
        }
        if (start <= DateTime.Now)
        {
            return Error(nameof(AppointmentFormViewModel.Time), "Randevu saati gecmiste olamaz.");
        }

        // kural 8 (sadece duzenleme): yeni tarih, mevcut tarihten en fazla 7 gun sonra olabilir. daha erkene almak serbest
        if (current != null)
        {
            var maxDate = DateOnly.FromDateTime(current.StartTime).AddDays(7);
            if (date > maxDate)
            {
                return Error(nameof(AppointmentFormViewModel.Date),
                    "Randevu en fazla mevcut tarihten 7 gun sonrasina alinabilir.");
            }
        }

        // formdan gelen islem ve veteriner gercekten var mi?
        var treatment = await _context.Treatments
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == treatmentId);
        if (treatment == null)
        {
            return Error(nameof(AppointmentFormViewModel.TreatmentId), "Gecerli bir islem secin.");
        }
        if (!await _context.Vets.AnyAsync(v => v.Id == vetId))
        {
            return Error(nameof(AppointmentFormViewModel.VetId), "Gecerli bir veteriner secin.");
        }

        // kural 3: veteriner bu islemi yapiyor olmali
        if (!await _context.Vets.AnyAsync(v => v.Id == vetId && v.Treatments.Any(t => t.Id == treatmentId)))
        {
            return Error(nameof(AppointmentFormViewModel.VetId), "Secilen veteriner bu islemi yapmiyor.");
        }

        // randevunun bitisi = baslangic + islem suresi
        var end = start.AddMinutes(treatment.DurationMinutes);
        var endTime = TimeOnly.FromDateTime(end);
        // gece yarisini gecen randevu hicbir saat araligina sigmaz
        var endsSameDay = end.Date == start.Date;

        // kural 4: klinik o gun acik olmali, randevu calisma saatleri icinde kalmali
        // (sistemde tek klinik var, o gun icin satir yoksa kapali sayilir)
        var clinicId = await _context.Clinics
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();
        var hour = await _context.WorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.ClinicId == clinicId && w.DayOfWeek == date.DayOfWeek);
        if (hour == null || hour.IsClosed)
        {
            return Error(nameof(AppointmentFormViewModel.Date), "Klinik bu gun kapali.");
        }
        if (!endsSameDay || time < hour.OpenTime || endTime > hour.CloseTime)
        {
            return Error(nameof(AppointmentFormViewModel.Time),
                $"Randevu klinik calisma saatleri ({hour.OpenTime.ToString("HH:mm")}-{hour.CloseTime.ToString("HH:mm")}) " +
                $"icinde bitmelidir. Islem suresi {treatment.DurationMinutes} dakikadir.");
        }

        // kural 5: veterinerin o gun musaitligi olmali, randevu tek bir araligin tamamen icinde kalmali
        var ranges = await _context.Availabilities
            .AsNoTracking()
            .Where(a => a.VetId == vetId && a.DayOfWeek == date.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
        if (ranges.Count == 0)
        {
            return Error(nameof(AppointmentFormViewModel.Time), "Secilen veterinerin bu gun musaitligi yok.");
        }
        if (!ranges.Any(r => r.StartTime <= time && endTime <= r.EndTime))
        {
            var rangeText = string.Join(", ", ranges.Select(r =>
                $"{r.StartTime.ToString("HH:mm")}-{r.EndTime.ToString("HH:mm")}"));
            return Error(nameof(AppointmentFormViewModel.Time),
                $"Randevu veterinerin musaitlik araliklarindan birinin icinde bitmelidir. " +
                $"Bu gunku araliklar: {rangeText}. Islem suresi {treatment.DurationMinutes} dakikadir.");
        }

        // kural 6 ve 7: ayni gunun aktif (Pending veya Approved) randevulari okunur
        // kural 4 sayesinde hicbir randevu gece yarisini gecmez, bu yuzden sadece o gune bakmak yeterli
        // duzenlemede randevunun kendisi cakisma sayilmaz
        var excludeId = current?.Id ?? 0;
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var activeThatDay = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id != excludeId
                && a.StartTime >= dayStart && a.StartTime < dayEnd
                && (a.State == AppointmentState.Pending || a.State == AppointmentState.Approved)
                && (a.VetId == vetId || a.PetId == petId))
            .ToListAsync();

        // kural 6: veterinerin baska bir aktif randevusuyla cakismamali
        if (activeThatDay.Any(a => a.VetId == vetId && Overlaps(a, start, end)))
        {
            return Error(nameof(AppointmentFormViewModel.Time), "Veterinerin bu saatte baska bir randevusu var.");
        }

        // kural 7: ayni hayvanin baska bir aktif randevusuyla cakismamali
        if (activeThatDay.Any(a => a.PetId == petId && Overlaps(a, start, end)))
        {
            return Error(nameof(AppointmentFormViewModel.Time), "Bu hayvanin bu saatte baska bir randevusu var.");
        }

        return null;
    }

    // durum ve 24 saat kurali. action: mesajdaki fiil ("degistirilemez" veya "iptal edilemez")
    private static string? GetBlockReason(Appointment appointment, string role, string action)
    {
        // Veterinarian ve bilinmeyen rol randevu degistiremez
        if (role != "Admin" && role != "Member")
        {
            return $"Bu randevu {action}.";
        }

        // sadece Pending veya Approved randevu degistirilebilir
        if (appointment.State != AppointmentState.Pending && appointment.State != AppointmentState.Approved)
        {
            return $"Bu randevu artik {action}.";
        }

        // Member icin baslangica 24 saatten fazla olmali. Admin icin bu sinir yok
        if (role == "Member" && appointment.StartTime <= DateTime.Now.AddHours(24))
        {
            return $"Randevuya 24 saatten az kaldigi icin {action}.";
        }

        return null;
    }

    // iki zaman araligi, biri digeri bitmeden basliyorsa cakisir. uc uca randevular cakismaz
    private static bool Overlaps(Appointment existing, DateTime start, DateTime end)
    {
        var existingEnd = existing.StartTime.AddMinutes(existing.DurationMinutes);
        return existing.StartTime < end && start < existingEnd;
    }

    // hatanin yazilacagi alan ve mesaj
    private static ValidationResult Error(string field, string message)
    {
        return new ValidationResult(message, new[] { field });
    }

    // kullanicinin gorebilecegi randevular
    private IQueryable<Appointment> ViewableBy(string userId, string role)
    {
        if (role == "Veterinarian")
        {
            return _context.Appointments;
        }

        // digerlerinde gorme ve degistirme yetkisi aynidir
        return ManageableBy(userId, role);
    }

    // kullanicinin duzenleyebilecegi randevular (durum ve 24 saat kurali ayrica GetBlockReason ile kontrol edilir)
    private IQueryable<Appointment> ManageableBy(string userId, string role)
    {
        return role switch
        {
            "Admin" => _context.Appointments,
            "Member" => _context.Appointments.Where(a => a.Pet.OwnerId == userId),
            _ => _context.Appointments.Where(a => false) // Veterinarian veya bilinmeyen rol: hicbir kayit
        };
    }
}
