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
    private readonly ILogger<MedicoApiController> _log;   // new

    public MedicoApiController(ForecastService forecast, ILogger<MedicoApiController> log)
    {
        _forecast = forecast;
        _log = log;                                       // new
    }

    [HttpGet("forecast")]
    public async Task<IActionResult> GetForecast()
    {
        try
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
        catch (Exception ex)
        {
            _log.LogError(ex, "Forecast API failed");     // details for the developer
            return Problem("Forecast unavailable");       // safe message for the caller
        }
    }
}