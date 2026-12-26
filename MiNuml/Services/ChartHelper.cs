using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;

namespace MiNuml.Services;

/// <summary>
/// Builds the small SVG charts used on the Dashboard and Medico pages.
/// (Done in C# so the numbers always use '.' as decimal separator and the Razor engine
/// does not touch the SVG &lt;text&gt; elements.)
/// </summary>
public static class ChartHelper
{
    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string E(string s) => WebUtility.HtmlEncode(s);

    // ---------- line/area chart: visits per day ----------
    public static IHtmlContent WeekChart(IList<(string Day, int Count)> data)
    {
        int n = data.Count;
        if (n < 2) return HtmlString.Empty;
        int max = Math.Max(1, data.Max(d => d.Count));
        double scale = 120.0 / max;
        Func<int, double> x = i => 40 + i * (420.0 / (n - 1));
        Func<int, double> y = c => 150 - c * scale;
        var pts = string.Join(" ", data.Select((d, i) => $"{N(x(i))},{N(y(d.Count))}"));

        var sb = new StringBuilder();
        sb.Append("<svg viewBox=\"0 0 500 190\" role=\"img\" aria-label=\"Visits this week\">");
        sb.Append("<defs><linearGradient id=\"gw\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"var(--c1)\" stop-opacity=\".35\"/><stop offset=\"1\" stop-color=\"var(--c1)\" stop-opacity=\"0\"/></linearGradient></defs>");
        sb.Append($"<polygon points=\"{N(x(0))},150 {pts} {N(x(n - 1))},150\" fill=\"url(#gw)\" class=\"fade\"/>");
        sb.Append($"<polyline points=\"{pts}\" pathLength=\"1\" fill=\"none\" stroke=\"var(--c1)\" stroke-width=\"3\" class=\"draw\"/>");
        for (int i = 0; i < n; i++)
        {
            sb.Append($"<circle cx=\"{N(x(i))}\" cy=\"{N(y(data[i].Count))}\" r=\"5\" fill=\"#fff\" stroke=\"var(--c1)\" stroke-width=\"3\"/>");
            sb.Append($"<text x=\"{N(x(i))}\" y=\"{N(y(data[i].Count) - 12)}\" text-anchor=\"middle\">{data[i].Count}</text>");
            sb.Append($"<text x=\"{N(x(i))}\" y=\"176\" text-anchor=\"middle\">{E(data[i].Day)}</text>");
        }
        sb.Append("</svg>");
        return new HtmlString(sb.ToString());
    }

    // ---------- donut: top complaints ----------
    public static IHtmlContent Donut(IList<(string Name, int Count)> data)
    {
        int total = data.Sum(d => d.Count);
        if (total == 0) return new HtmlString("<p class=\"empty\">No visits recorded yet.</p>");
        string[] colors = { "var(--c1)", "#8a72d6", "#a9c4ee", "#2f7fc1" };
        double r = 52, C = 2 * Math.PI * r, offset = 0;

        var sb = new StringBuilder();
        sb.Append("<div class=\"don\"><svg viewBox=\"0 0 140 140\" width=\"150\" role=\"img\" aria-label=\"Top complaints\">");
        for (int i = 0; i < data.Count; i++)
        {
            double len = data[i].Count / (double)total * C;
            sb.Append($"<circle r=\"{N(r)}\" cx=\"70\" cy=\"70\" fill=\"none\" stroke=\"{colors[i % 4]}\" stroke-width=\"20\" stroke-dasharray=\"{N(Math.Max(0, len - 2))} {N(C - len + 2)}\" stroke-dashoffset=\"{N(-offset)}\" transform=\"rotate(-90 70 70)\" style=\"animation:g 1.2s {N(i * 0.2)}s backwards\"/>");
            offset += len;
        }
        sb.Append($"<text x=\"70\" y=\"68\" text-anchor=\"middle\" style=\"font:800 24px Poppins,serif;fill:var(--ink)\">{total}</text>");
        sb.Append("<text x=\"70\" y=\"84\" text-anchor=\"middle\">visits</text></svg><ul>");
        for (int i = 0; i < data.Count; i++)
            sb.Append($"<li><i style=\"background:{colors[i % 4]}\"></i>{E(data[i].Name)}<b>{data[i].Count}</b></li>");
        sb.Append("</ul></div>");
        return new HtmlString(sb.ToString());
    }

    // ---------- Medico: past use + both forecasts + current stock ----------
    public static IHtmlContent ForecastChart(int[] h, string[] monthLabels, int linear, int knn, int stock)
    {
        double mx = Math.Max(1, new[] { h.Max(), linear, knn, stock }.Max()) * 1.15;
        Func<double, double> X = i => 40 + 580 * i / 12.0;
        Func<double, double> Y = v => 14 + 230 * (1 - v / mx);

        var sb = new StringBuilder();
        sb.Append("<svg viewBox=\"0 0 640 280\" role=\"img\" aria-label=\"Predicted demand\">");
        for (int g = 0; g <= 4; g++)
        {
            double yy = Y(mx * g / 4);
            sb.Append($"<line x1=\"40\" x2=\"620\" y1=\"{N(yy)}\" y2=\"{N(yy)}\" stroke=\"var(--line)\"/>");
            sb.Append($"<text x=\"32\" y=\"{N(yy + 4)}\" text-anchor=\"end\">{Math.Round(mx * g / 4)}</text>");
        }
        sb.Append($"<rect x=\"{N(X(11.5))}\" y=\"14\" width=\"{N(626 - X(11.5))}\" height=\"230\" fill=\"var(--line)\" opacity=\".5\"/>");

        var path = string.Join(" ", h.Select((v, i) => (i == 0 ? "M" : "L") + N(X(i)) + "," + N(Y(v))));
        sb.Append($"<path d=\"{path}\" fill=\"none\" stroke=\"var(--ink)\" stroke-width=\"3\" pathLength=\"1\" class=\"draw\"/>");
        sb.Append($"<path d=\"M{N(X(11))},{N(Y(h[11]))} L{N(X(12))},{N(Y(linear))}\" stroke=\"var(--c1)\" stroke-width=\"3\" fill=\"none\"/>");
        sb.Append($"<path d=\"M{N(X(11))},{N(Y(h[11]))} L{N(X(12))},{N(Y(knn))}\" stroke=\"#59b4e6\" stroke-width=\"3\" fill=\"none\"/>");
        sb.Append($"<circle cx=\"{N(X(12))}\" cy=\"{N(Y(linear))}\" r=\"7\" fill=\"var(--c1)\"/>");
        sb.Append($"<circle cx=\"{N(X(12))}\" cy=\"{N(Y(knn))}\" r=\"7\" fill=\"#59b4e6\"/>");
        sb.Append($"<line x1=\"40\" x2=\"620\" y1=\"{N(Y(stock))}\" y2=\"{N(Y(stock))}\" stroke=\"#8a72d6\" stroke-width=\"2\" stroke-dasharray=\"7 5\"/>");
        sb.Append($"<text x=\"46\" y=\"{N(Y(stock) - 6)}\" style=\"fill:#8a72d6;font-weight:700\">Stock now: {stock}</text>");
        for (int i = 0; i < 12; i += 2)
            sb.Append($"<text x=\"{N(X(i))}\" y=\"268\" text-anchor=\"middle\">{E(monthLabels[i])}</text>");
        sb.Append($"<text x=\"{N(X(12))}\" y=\"268\" text-anchor=\"middle\" style=\"font-weight:700\">Next</text>");
        sb.Append("</svg>");
        return new HtmlString(sb.ToString());
    }
}
