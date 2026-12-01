using InstitutionalDiwan.Domain.Common;

namespace InstitutionalDiwan.Application.Features.Identity.Employees;

/// <summary>
/// Turns a stored UTC date into the institution's calendar year, so a leave recorded around
/// midnight is counted in the year the institution lives in, not the server's.
/// </summary>
internal static class EmployeeLeaveCalendar
{
    public const string LeaveTypeCatalog = "leave-types";

    public static int YearOf(DateTime instant, string? timezoneId)
    {
        if (string.IsNullOrWhiteSpace(timezoneId))
            return instant.Year;

        try
        {
            var timezone = TimeZoneInfo.FindSystemTimeZoneById(timezoneId.Trim());
            var utc = DateTime.SpecifyKind(instant, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, timezone).Year;
        }
        catch (TimeZoneNotFoundException)
        {
            return instant.Year;
        }
        catch (InvalidTimeZoneException)
        {
            return instant.Year;
        }
    }

    public static bool SpansTwoYears(DateTime startDate, DateTime endDate, string? timezoneId) =>
        YearOf(startDate, timezoneId) != YearOf(endDate, timezoneId);
}
