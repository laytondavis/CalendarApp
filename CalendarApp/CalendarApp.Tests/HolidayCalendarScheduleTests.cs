using CalendarApp.Services.Google;

namespace CalendarApp.Tests;

[TestFixture]
public class HolidayCalendarScheduleTests
{
    private const string Holiday = "en.usa#holiday@group.v.calendar.google.com";
    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void HolidayCalendar_NeverSynced_IsDue() =>
        HolidayCalendarSchedule.IsDue(Holiday, null, Now).Should().BeTrue();

    [TestCase(0, false)]
    [TestCase(6, false)]
    [TestCase(7, true)]
    [TestCase(-1, true)]
    public void HolidayCalendar_IsDueWeekly(int daysAgo, bool expected) =>
        HolidayCalendarSchedule.IsDue(Holiday, Now.AddDays(-daysAgo), Now).Should().Be(expected);

    [TestCase("primary")]
    [TestCase("someone@example.com")]
    [TestCase("family123@group.calendar.google.com")]
    public void OtherCalendars_AreAlwaysDue(string id) =>
        HolidayCalendarSchedule.IsDue(id, Now, Now).Should().BeTrue();
}
