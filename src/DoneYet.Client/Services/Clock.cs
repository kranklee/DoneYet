using System.Globalization;

namespace DoneYet.Client.Services;

public class Clock
{
    private static readonly CultureInfo Fmt = CultureInfo.InvariantCulture;
    public TimeZoneInfo Zone { get; }

    public Clock(IConfiguration config)
    {
        var id = config["Display:TimeZone"] ?? "America/Toronto";
        try
        {
            Zone = TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Minimal container images can lack tz data; fall back to Eastern Standard Time without DST.
            Zone = TimeZoneInfo.CreateCustomTimeZone("EST", TimeSpan.FromHours(-5), "Eastern (fixed)", "EST");
        }
    }

    public DateTime Local(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public DateTime Today => Local(DateTime.UtcNow).Date;

    public int DaysUntil(DateTime dueUtc) => (Local(dueUtc).Date - Today).Days;

    public string Long(DateTime utc) => Local(utc).ToString("ddd d MMM, h:mm tt", Fmt);

    public string Short(DateTime utc) => Local(utc).ToString("d MMM", Fmt);

    public string TodayHeading => Today.ToString("dddd d MMMM", Fmt);

    public string Input(DateTime? utc) => utc is null ? string.Empty : Local(utc.Value).ToString("yyyy-MM-dd'T'HH:mm", Fmt);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);

    public string Relative(DateTime dueUtc)
    {
        var d = DaysUntil(dueUtc);
        return d switch
        {
            0 => "today",
            1 => "tomorrow",
            -1 => "1 day late",
            < -1 => $"{-d} days late",
            _ => $"in {d} days"
        };
    }
}
