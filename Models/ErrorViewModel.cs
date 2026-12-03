// over posting onlemek icin view model olusturuldu. veri siniflari, varliklar burada tutulacak.
namespace VetClinicSystem.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
