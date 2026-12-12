using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiNuml.Models;
using MiNuml.Services;

namespace MiNuml.Controllers;

[ApiController]
[Route("api/medico")]
[Authorize(Roles = Roles.MedicalOfficer)]
public class MedicoApiController : ControllerBase
{
    private readonly ForecastService _forecast;
    public MedicoApiController(ForecastService forecast) => _forecast = forecast;

    [HttpGet("forecast")]
    public async Task<IActionResult> GetForecast()
    {
        var list = await _forecast.BuildAsync();
        return Ok(list.Select(f => new
        {
            medicineId = f.Medicine.Id,
            medicine = f.Medicine.Name,
            stock = f.Medicine.Stock,
            predictedDemand = f.Predicted,
            suggestedOrder = f.Suggested
        }));
    }
}
