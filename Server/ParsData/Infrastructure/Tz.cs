namespace ParsData.Infrastructure;

public static class Tz
{
    public static readonly TimeZoneInfo Local = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");

    public static DateTime NowLocal => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Local);
    public static DateOnly TodayLocal => DateOnly.FromDateTime(NowLocal);

    /// <summary>Локальний час аеропорту -> UTC (offset завжди 0, як вимагає Npgsql timestamptz).</summary>
    public static DateTimeOffset LocalToUtc(DateOnly date, TimeOnly time)
    {
        var dt = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (Local.IsInvalidTime(dt)) dt = dt.AddHours(1);
        var utc = TimeZoneInfo.ConvertTimeToUtc(dt, Local);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    /// <summary>Знаходить дату (вчора/сьогодні/завтра), при якій час найближчий до reference.</summary>
    public static DateTimeOffset NearUtc(DateTimeOffset reference, TimeOnly t)
    {
        var refLocal = TimeZoneInfo.ConvertTime(reference, Local);
        var d = DateOnly.FromDateTime(refLocal.DateTime);
        DateTimeOffset best = default;
        var bestDiff = TimeSpan.MaxValue;
        foreach (var off in new[] { -1, 0, 1 })
        {
            var c = LocalToUtc(d.AddDays(off), t);
            var diff = (c - reference).Duration();
            if (diff < bestDiff) { best = c; bestDiff = diff; }
        }
        return best;
    }
}
