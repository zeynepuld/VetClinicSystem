// siteye giris yapan herkesin hesabi admin veterinarion member rollerinde. otomatik member atanir.
// IdentityUser sinifinda hazir veriler mevcut bu siniftan cekilecek veriler. ek olarak FullName eklendi.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Models;

public class AppUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;
}