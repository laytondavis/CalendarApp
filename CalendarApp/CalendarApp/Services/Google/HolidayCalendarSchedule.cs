namespace CalendarApp.Services.Google;

/// <summary>
/// Google's public holiday calendars seldom change, and they expire their sync token on
/// every request (forcing a full download), so they are pulled weekly after the first sync.
/// </summary>
public static class HolidayCalendarSchedule
{
    public static readonly TimeSpan Interval = TimeSpan.FromDays(7);

    /// <summary>True for ids such as "en.usa#holiday@group.v.calendar.google.com".</summary>
    public static bool IsHolidayCalendar(string calendarId) =>
        calendarId.EndsWith("#holiday@group.v.calendar.google.com", StringComparison.OrdinalIgnoreCase);

    /// <param name="lastSyncUtc">Last successful pull, or null if never synced.</param>
    public static bool IsDue(string calendarId, DateTime? lastSyncUtc, DateTime nowUtc)
    {
        if (!IsHolidayCalendar(calendarId) || lastSyncUtc is not DateTime last) return true;

        // A "last sync" in the future means the clock was changed; don't wait for it.
        var elapsed = nowUtc - last;
        return elapsed < TimeSpan.Zero || elapsed >= Interval;
    }
}
