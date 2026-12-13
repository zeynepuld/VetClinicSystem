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

    // once AppUser hesabi acilir, Veterinarian rolu verilir, sonra Vet kaydi olusturulur
    // hata olursa hicbiri kaydedilmez, Identity hatalari sonucta doner
    Task<IdentityResult> CreateAsync(string fullName, string? title, string email, string password);

    // ad, unvan, uzmanliklar ve islemler guncellenir. ad AppUser'a da yazilir. kayit yoksa false
    Task<bool> UpdateAsync(int id, string fullName, string? title, List<int> professionIds, List<int> treatmentIds);

    // bu veterinere bagli randevu var mi?
    Task<bool> HasAppointmentsAsync(int id);

    // veterinerin giris hesabina kayitli evcil hayvan var mi? (varsa hesap silinemez)
    Task<bool> HasOwnedPetsAsync(int id);

    // once Vet kaydi, sonra AppUser hesabi silinir
    // kayit yoksa, randevusu veya hesabina kayitli hayvani varsa silmez, false doner
    Task<bool> DeleteAsync(int id);
}
