// REST API: veterinerler (herkese acik, sadece okuma)
//   GET api/vets                  -> tum veterinerler yaptiklari islemlerle, ada gore sirali
//   GET api/vets?treatmentId=3    -> sadece o islemi yapan veterinerler (islem yoksa bos liste)
// controller sadece servisi cagirir, entity yerine VetDto dondurur (hesap bilgisi verilmez)
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[ApiController]
[Route("api/vets")]
[AllowAnonymous]
public class VetsApiController : ControllerBase
{
    private readonly IVetService _vetService;

    public VetsApiController(IVetService vetService)
    {
        _vetService = vetService;
    }

    // GET: api/vets?treatmentId=3
    [HttpGet]
    public async Task<ActionResult<List<VetDto>>> GetAll([FromQuery] int? treatmentId)
    {
        // servis veterinerleri islemleriyle ve ada gore sirali getirir
        var vets = await _vetService.GetAllAsync();

        var result = vets
            .Where(v => treatmentId == null || v.Treatments.Any(t => t.Id == treatmentId))
            .Select(VetDto.From)
            .ToList();

        return Ok(result);
    }
}
