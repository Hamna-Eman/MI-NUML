using System.Text.Json.Nodes;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;

namespace MiNuml.Services;

public record ChatTurn(string Role, string Text);

// Sends the question to Gemini. Gemini asks for data by calling our "tools" (C# methods below).
public class ChatService(HttpClient http, IConfiguration config, AppDbContext db,
    ForecastService forecast, ILogger<ChatService> log)
{
    private const string Rules = """
        You are the MI Room management assistant for the Medical Officer. Reply in simple English, plain text, no Markdown.
        Use only data returned by the tools. Never guess numbers or names. If the data is missing, say so.
        You do not diagnose or give treatment advice.
        A health alert is raised for one department at a time: either more visits from that department, or a rising
        complaint inside it. The last 7 days must be above the usual weekly level by 2 standard deviations, at least
        1.5 times usual, and above a minimum count (5 visits, or 4 visits for a complaint). The department's stress level
        from the academic calendar raises the usual level, so exam weeks need a bigger jump before an alert is raised.
        Forecasts are estimates (average of Linear Regression and KNN) for the next month.
        """;

    private const string Tools = """
        [{"functionDeclarations":[
          {"name":"get_inventory","description":"All medicines: stock, minimum level, expiry date, status, pending restock order"},
          {"name":"get_forecast","description":"Predicted demand next month and suggested restock quantity per medicine"},
          {"name":"get_health_alerts","description":"Current health alerts with reasons, plus campus health by department"},
          {"name":"get_visit_report","description":"Visits, complaints, departments and medicines used between two dates",
           "parameters":{"type":"object","properties":{
             "from":{"type":"string","description":"yyyy-MM-dd"},"to":{"type":"string","description":"yyyy-MM-dd"}},
             "required":["from","to"]}}
        ]}]
        """;

    public async Task<string> AskAsync(List<ChatTurn> turns)
    {
        var key = config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) return "The Gemini API key is not set up yet.";
        var model = config["Gemini:Model"] ?? "gemini-3.5-flash-lite";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";

        http.Timeout = TimeSpan.FromSeconds(30);   // do not wait forever
        var contents = new JsonArray();
        foreach (var t in turns.TakeLast(10))
            contents.Add(new JsonObject
            {
                ["role"] = t.Role == "model" ? "model" : "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = t.Text })
            });

        // Send stock data up front so stock questions need only one call to Gemini
        var inventory = JsonSerializer.Serialize(await RunToolAsync("get_inventory", null), JsonSerializerOptions.Web);

        for (int step = 0; step < 5; step++)
        {
            var body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject
                    { ["text"] = $"{Rules}\nToday is {DateTime.Today:yyyy-MM-dd (dddd)}.\nCurrent inventory (no need to call get_inventory): {inventory}" }) },
                ["contents"] = contents.DeepClone(),
                ["tools"] = JsonNode.Parse(Tools),
                // "low" thinking = faster answers
                ["generationConfig"] = new JsonObject
                    { ["thinkingConfig"] = new JsonObject { ["thinkingLevel"] = "low" } }
            };
            using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
            request.Headers.Add("x-goog-api-key", key);
            using var response = await http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                log.LogError("Gemini error {Status}: {Body}", response.StatusCode, json);
                return (int)response.StatusCode == 429
                    ? "The free Gemini limit is reached. Please try again later."
                    : $"Gemini returned an error ({(int)response.StatusCode}). Check the Output window.";
            }

            var content = JsonNode.Parse(json)?["candidates"]?[0]?["content"];
            var parts = content?["parts"]?.AsArray();
            if (parts == null) break;

            var calls = parts.Select(p => p?["functionCall"]).Where(c => c != null).ToList();
            if (calls.Count == 0)
                return string.Concat(parts.Where(p => p?["thought"] == null).Select(p => (string?)p?["text"]));

            contents.Add(content!.DeepClone());   // keep as is: it holds Gemini's "thought signature"
            var results = new JsonArray();
            foreach (var call in calls)
            {
                var name = (string)call!["name"]!;
                var data = await RunToolAsync(name, call["args"]);
                var reply = new JsonObject
                {
                    ["name"] = name,
                    ["response"] = new JsonObject
                        { ["result"] = JsonSerializer.SerializeToNode(data, JsonSerializerOptions.Web) }
                };
                if (call["id"] != null) reply["id"] = call["id"]!.DeepClone();
                results.Add(new JsonObject { ["functionResponse"] = reply });
            }
            contents.Add(new JsonObject { ["role"] = "user", ["parts"] = results });
        }
        return "Sorry, I could not answer that. Please ask in a different way.";
    }

    // Read-only tools. No student names or IDs are ever sent to Gemini.
    private async Task<object> RunToolAsync(string name, JsonNode? args)
    {
        switch (name)
        {
            case "get_inventory":
                var pending = await db.RestockOrders.Where(o => !o.IsReceived).Select(o => o.MedicineId).ToListAsync();
                return (await db.Medicines.AsNoTracking().ToListAsync()).Select(m => new
                {
                    m.Name, m.Stock, m.MinimumLevel, Expiry = m.ExpiryDate.ToString("yyyy-MM-dd"),
                    Status = m.Status.ToString(), OrderPending = pending.Contains(m.Id)
                });

            case "get_forecast":
                return (await forecast.BuildAsync()).Select(f => new
                    { f.Medicine.Name, f.Medicine.Stock, f.Predicted, f.Suggested });

            case "get_health_alerts":
                return new
                {
                    Alerts = await new MedicoAlerts(db).BuildAsync(),
                    Campus = await new CampusHealth(db).BuildAsync()
                };

            case "get_visit_report":
                if (!DateTime.TryParse((string?)args?["from"], out var from) ||
                    !DateTime.TryParse((string?)args?["to"], out var to))
                    return new { Error = "Give both dates as yyyy-MM-dd" };
                var end = to.Date.AddDays(1);
                var visits = await db.Visits.AsNoTracking().Include(v => v.Student).Include(v => v.Medicine)
                    .Where(v => v.VisitDate >= from.Date && v.VisitDate < end).ToListAsync();
                return new
                {
                    TotalVisits = visits.Count,
                    Complaints = visits.GroupBy(v => v.Complaint.Trim().ToLower())
                        .OrderByDescending(g => g.Count()).Take(10).Select(g => new { Name = g.Key, Count = g.Count() }),
                    Departments = visits.GroupBy(v => v.Student?.Department ?? "Unknown")
                        .Select(g => new { Name = g.Key, Count = g.Count() }),
                    MedicinesUsed = visits.Where(v => v.Medicine != null).GroupBy(v => v.Medicine!.Name)
                        .Select(g => new { Name = g.Key, Units = g.Sum(v => v.Quantity) })
                };

            default:
                return new { Error = "Unknown tool" };
        }
    }
}
