using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;

namespace MiNuml.Services;

public class MedicineForecast
{
    public Medicine Medicine { get; set; } = null!;
    /// <summary>Units dispensed in each of the last 12 periods of 30 days, oldest first.</summary>
    public int[] History { get; set; } = new int[12];
    public int LinearPrediction { get; set; }
    public int KnnPrediction { get; set; }
    public int Predicted => (int)Math.Round((LinearPrediction + KnnPrediction) / 2.0);
    public int Suggested => Math.Max(0, Predicted - Medicine.Stock);
}

/// <summary>
/// "Medico" – predicts next month's demand for every medicine from past visits
/// using two simple models: Linear Regression and K-Nearest-Neighbours (k = 3).
/// </summary>
public class ForecastService
{
    private readonly AppDbContext _db;
    public ForecastService(AppDbContext db) => _db = db;

    public async Task<List<MedicineForecast>> BuildAsync()
    {
        var today = DateTime.Today;
        var from = today.AddDays(-360);

        var meds = await _db.Medicines.OrderBy(m => m.Id).ToListAsync();
        var usage = await _db.Visits
            .Where(v => v.MedicineId != null && v.VisitDate >= from)
            .Select(v => new { MedicineId = v.MedicineId!.Value, v.VisitDate, v.Quantity })
            .ToListAsync();

        var result = new List<MedicineForecast>();
        foreach (var m in meds)
        {
            var hist = new int[12];
            foreach (var u in usage.Where(x => x.MedicineId == m.Id))
            {
                int bucket = (int)((today - u.VisitDate.Date).TotalDays / 30);   // 0 = latest 30 days
                if (bucket is >= 0 and < 12) hist[11 - bucket] += u.Quantity;
            }
            result.Add(new MedicineForecast
            {
                Medicine = m,
                History = hist,
                LinearPrediction = Linear(hist),
                KnnPrediction = Knn(hist, 3)
            });
        }
        return result;
    }

    public static int Linear(int[] y)
    {
        int n = y.Length;
        double sx = 0, sy = 0, sxy = 0, sxx = 0;
        for (int i = 0; i < n; i++) { sx += i; sy += y[i]; sxy += i * (double)y[i]; sxx += (double)i * i; }
        double denom = n * sxx - sx * sx;
        double slope = denom == 0 ? 0 : (n * sxy - sx * sy) / denom;
        double intercept = (sy - slope * sx) / n;
        return (int)Math.Max(0, Math.Round(intercept + slope * n));            // x = n is "next month"
    }

    public static int Knn(int[] y, int k)
    {
        // feature = month index; the k nearest months to "next month" are the latest k months
        var nearest = Enumerable.Range(0, y.Length).OrderBy(i => Math.Abs(y.Length - i)).Take(k);
        return (int)Math.Round(nearest.Average(i => (double)y[i]));
    }
}
