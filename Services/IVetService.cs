// veterinerler (Vet) icin veritabani islemlerini tanimlar. controller bu arayuz uzerinden calisir
using Microsoft.AspNetCore.Identity;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IVetService
{
    // tum veterinerleri hesap, uzmanlik ve islemleriyle birlikte ada gore sirali getirir
    Task<List<Vet>> GetAllAsync();

    // id ile tek veteriner getirir (hesap, uzmanlik ve islemleriyle), yoksa null doner
    Task<Vet?> GetByIdAsync(int id);

    // uzmanlik alanlari listesi (edit formundaki secim icin)
    Task<List<Profession>> GetProfessionsAsync();

    // once AppUser hesabi acilir, Veterinarian rolu verilir, sonra fotograf (varsa) kaydedilir ve Vet kaydi olusturulur
    // hata olursa hicbiri kaydedilmez (yuklenen dosya da silinir), Identity hatalari sonucta doner
    // fotograf onceden IVetPhotoService.ValidateAsync ile kontrol edilmis olmali
    Task<IdentityResult> CreateAsync(string fullName, string? title, string? bio, IFormFile? photo,
        string email, string password);

    // ad, unvan, kisa aciklama, uzmanliklar ve islemler guncellenir. ad AppUser'a da yazilir. kayit yoksa false
    // yeni fotograf gelirse eskisinin yerine gecer; removePhoto ise fotograf kaldirilir. eski dosya diskten silinir
    Task<bool> UpdateAsync(int id, string fullName, string? title, string? bio, IFormFile? photo, bool removePhoto,
        List<int> professionIds, List<int> treatmentIds);

    // bu veterinere bagli randevu var mi?
    Task<bool> HasAppointmentsAsync(int id);

    // veterinerin giris hesabina kayitli evcil hayvan var mi? (varsa hesap silinemez)
    Task<bool> HasOwnedPetsAsync(int id);

    // once Vet kaydi, sonra AppUser hesabi, en son fotograf dosyasi silinir
    // kayit yoksa, randevusu veya hesabina kayitli hayvani varsa silmez, false doner
    Task<bool> DeleteAsync(int id);
}
