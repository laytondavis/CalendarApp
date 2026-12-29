using CalendarApp.Models;
using CalendarApp.Services.Astronomy;
using CalendarApp.Services.Calendar;

namespace CalendarApp.Tests;

[TestFixture]
public class BiblicalHolidayServiceTests
{
    private BiblicalCalendarService _calendar = null!;
    private BiblicalHolidayService _holidays = null!;

    [SetUp]
    public async Task Setup()
    {
        var astronomy = new AstronomicalService(new System.Net.Http.HttpClient());
        var jerusalem = new LocationInfo(31.7683, 35.2137, null, TimeZoneInfo.Local.Id);
        _calendar = new BiblicalCalendarService(astronomy, new StubLocationService(jerusalem));
        await _calendar.InitializeLocationAsync();
        _holidays = new BiblicalHolidayService(astronomy, _calendar);
    }

    [Test]
    public async Task Hanukkah_IsEightDaysFromCheshvan26()
    {
        for (var year = 2020; year <= 2035; year++)
        {
            var days = (await _holidays.GetHolidaysForGregorianYearAsync(year))
                .Where(h => h.Name.StartsWith("Hanukkah"))
                .Select(h => h.GregorianDate.Date)
                .ToList();

            days.Should().HaveCount(8, $"year {year}");
            days.Should().BeEquivalentTo(Enumerable.Range(0, 8).Select(d => days[0].AddDays(d)));

            var first = _calendar.GetDateForDateTime(days[0]);
            (first.Month, first.Day).Should().Be((8, 26), $"year {year}");

            var last = _calendar.GetDateForDateTime(days[7]);
            last.Month.Should().Be(9, $"year {year}");
            last.Day.Should().BeInRange(3, 4, $"year {year}");
        }
    }
}
