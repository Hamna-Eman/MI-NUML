namespace MiNuml.Services;

/// <summary>
/// The MI Room works Monday to Friday, so the reports, the dashboard chart and the sample data
/// all skip Saturday and Sunday. This small helper keeps that rule in one place.
/// </summary>
public static class WorkingDays
{
    public static bool IsWeekend(DateTime d)
        => d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;

    /// <summary>The same date if it is Monday to Friday, otherwise the Friday before it (time of day is dropped).</summary>
    public static DateTime OnOrBefore(DateTime d)
    {
        d = d.Date;
        while (IsWeekend(d)) d = d.AddDays(-1);
        return d;
    }

    /// <summary>The last <paramref name="count"/> working days up to and including today (or the last Friday), oldest first.</summary>
    public static List<DateTime> Last(int count, DateTime today)
    {
        var days = new List<DateTime>();
        var d = OnOrBefore(today);
        while (days.Count < count)
        {
            days.Add(d);
            d = OnOrBefore(d.AddDays(-1));   // from a Monday this jumps over the weekend to Friday
        }
        days.Reverse();
        return days;
    }
}
