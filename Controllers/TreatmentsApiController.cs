// REST API: islemler (herkese acik, sadece okuma)
//   GET api/treatments            -> tum islemler, ada gore sirali. istege bagli ?maxPrice=
//   GET api/treatments/{id}       -> tek islem veya 404
// controller sadece servisi cagirir, entity yerine TreatmentDto dondurur
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[ApiController]
[Route("api/treatments")]
[AllowAnonymous]
public class TreatmentsApiController : ControllerBase
{
    private readonly ITreatmentService _treatmentService;

    public TreatmentsApiController(ITreatmentService treatmentService)
    {
        _treatmentService = treatmentService;
    }

    // GET: api/treatments?maxPrice=500
    // ornek ondalik: ?maxPrice=450.50 (query string kulturden bagimsiz, nokta ile)
    [HttpGet]
    public async Task<ActionResult<List<TreatmentDto>>> GetAll([FromQuery] decimal? maxPrice)
    {
        // servis ada gore sirali getirir, sira korunur
        var treatments = await _treatmentService.GetAllAsync();

        var result = treatments
            .Where(t => maxPrice == null || t.Price <= maxPrice)
            .Select(TreatmentDto.From)
            .ToList();

        return Ok(result);
    }

    // GET: api/treatments/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TreatmentDto>> GetById(int id)
    {
        var treatment = await _treatmentService.GetByIdAsync(id);
        if (treatment == null)
        {
            return NotFound();
        }

        return Ok(TreatmentDto.From(treatment));
    }
}
