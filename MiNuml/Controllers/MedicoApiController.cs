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
    private readonly ILogger<MedicoApiController> _log;

    public MedicoApiController(ForecastService forecast, ILogger<MedicoApiController> log)
    {
        _forecast = forecast;
        _log = log;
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
            _log.LogError(ex, "Forecast API failed");
            return Problem("Forecast unavailable");
        }
    }

    [HttpGet("forecast/summary")]
    public async Task<IActionResult> GetSummary(string? medicine = "all")
    {
        try
        {
            var list = await _forecast.BuildAsync();

            if (int.TryParse(medicine, out var id) && list.Any(f => f.Medicine.Id == id))
            {
                var f = list.First(x => x.Medicine.Id == id);
                return Ok(Summary(f.Medicine.Name, f.LinearPrediction, f.KnnPrediction, f.Medicine.Stock));
            }

            var history = new int[12];
            for (int i = 0; i < 12; i++) history[i] = list.Sum(x => x.History[i]);
            return Ok(Summary("All medicines combined",
                ForecastService.Linear(history), ForecastService.Knn(history, 3),
                list.Sum(x => x.Medicine.Stock)));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Forecast summary failed");
            return Problem("Forecast unavailable");
        }
    }

    private static object Summary(string name, int linear, int knn, int stock)
    {
        var predicted = (int)Math.Round((linear + knn) / 2.0);
        return new { name, predicted, stock, suggestedOrder = Math.Max(0, predicted - stock) };
    }
}