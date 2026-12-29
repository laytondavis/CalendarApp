using Microsoft.UI;
using Microsoft.UI.Xaml.Media;

namespace CalendarApp.Presentation;

/// <summary>Theme-dependent values resolved once per month-grid refresh.</summary>
internal sealed record MonthCellTheme(Brush PrimaryText, Brush SecondaryText, Brush Divider, Brush Primary, bool Bevels);

/// <summary>
/// One of the 42 month-grid cells. The visual elements are created once and only their
/// contents change on navigation; creating them anew for every month is slow on Android.
/// </summary>
internal sealed class MonthDayCell
{
    private static readonly Windows.UI.Color Amber = ColorHelper.FromArgb(255, 200, 130, 0);

    private readonly Brush _white = new SolidColorBrush(Colors.White);
    private readonly Brush _bevelBorder = new SolidColorBrush(ColorHelper.FromArgb(255, 128, 128, 128));
    private readonly Brush _bevelBackground = new SolidColorBrush(ColorHelper.FromArgb(20, 255, 255, 255));
    private readonly Brush _astro = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 160, 120));
    private readonly Brush _holidayBackground = new SolidColorBrush(ColorHelper.FromArgb(40, 200, 130, 0));
    private readonly Brush _holidayForeground = new SolidColorBrush(Amber);

    private readonly Action<CalendarEventViewModel> _onEventTapped;
    private readonly Microsoft.UI.Xaml.Shapes.Ellipse _todayCircle;
    private readonly TextBlock _dayText;
    private readonly TextBlock _crossReference = CreateInfoText();
    private readonly TextBlock _dayStart = CreateInfoText();
    private readonly TextBlock _conjunction = CreateInfoText();
    private readonly TextBlock _crescent = CreateInfoText();
    private readonly TextBlock _astronomical = CreateInfoText();
    private readonly StackPanel _holidays = new();
    private readonly StackPanel _events = new() { Margin = new Thickness(0, 4, 0, 0) };

    public Border Root { get; } = new() { MinHeight = 80, Padding = new Thickness(4) };

    public MonthDayCell(Action<CalendarEventViewModel> onEventTapped)
    {
        _onEventTapped = onEventTapped;

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Day number - top left
        var dayNumberContainer = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(2, 2, 0, 0)
        };
        _todayCircle = new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 28, Height = 28 };
        _dayText = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 14
        };
        dayNumberContainer.Children.Add(_todayCircle);
        dayNumberContainer.Children.Add(_dayText);
        grid.Children.Add(dayNumberContainer);

        // Info area: cross reference, day start, lunar conjunction, holidays
        var info = new StackPanel { Margin = new Thickness(4, 0, 0, 0) };
        info.Children.Add(_crossReference);
        info.Children.Add(_dayStart);
        info.Children.Add(_conjunction);
        info.Children.Add(_crescent);
        info.Children.Add(_astronomical);
        info.Children.Add(_holidays);
        Grid.SetRow(info, 1);
        grid.Children.Add(info);

        Grid.SetRow(_events, 2);
        grid.Children.Add(_events);

        Root.Child = grid;
    }

    public void Update(CalendarDayViewModel day, MonthCellTheme theme)
    {
        Root.Visibility = Visibility.Visible;

        // 3D beveled borders for XP / Classic macOS themes;
        // flat single-pixel border for modern/flat themes
        Root.BorderBrush = theme.Bevels ? _bevelBorder : theme.Divider;
        Root.BorderThickness = theme.Bevels ? new Thickness(1, 1, 2, 2) : new Thickness(0, 0, 1, 1);
        Root.Background = theme.Bevels ? _bevelBackground : null;

        _todayCircle.Visibility = day.IsToday ? Visibility.Visible : Visibility.Collapsed;
        _todayCircle.Fill = theme.Primary;

        _dayText.Text = day.Day.ToString();
        _dayText.Opacity = day.IsCurrentMonth ? 1.0 : 0.4;
        _dayText.Foreground = day.IsToday ? _white : theme.PrimaryText;
        _dayText.FontWeight = new Windows.UI.Text.FontWeight { Weight = (ushort)(day.IsToday ? 700 : 400) };

        SetInfo(_crossReference, day.HasCrossReference, day.CrossReference, theme.SecondaryText);
        SetInfo(_dayStart, day.HasDayStartDisplay, day.DayStartDisplay, theme.SecondaryText);
        SetInfo(_conjunction, day.HasLunarConjunctionDisplay, day.LunarConjunctionDisplay, theme.Primary);
        SetInfo(_crescent, day.HasCrescentIlluminationDisplay, day.CrescentIlluminationDisplay, theme.Primary);
        SetInfo(_astronomical, day.HasAstronomicalEventDisplay, day.AstronomicalEventDisplay, _astro);

        UpdateHolidays(day);
        UpdateEvents(day);
    }

    private static TextBlock CreateInfoText() => new()
    {
        FontSize = 9,
        TextTrimming = TextTrimming.CharacterEllipsis,
        MaxLines = 1,
        Visibility = Visibility.Collapsed
    };

    private static void SetInfo(TextBlock block, bool visible, string? text, Brush brush)
    {
        block.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible) return;
        block.Text = text ?? string.Empty;
        block.Foreground = brush;
    }

    // Holiday and event elements are pooled: added when first needed, then reused.
    private void UpdateHolidays(CalendarDayViewModel day)
    {
        var used = 0;
        foreach (var name in day.HolidayDisplays)
        {
            if (used == _holidays.Children.Count)
                _holidays.Children.Add(CreateHolidayBadge());

            var badge = (Border)_holidays.Children[used++];
            ((TextBlock)badge.Child).Text = name;
            badge.Visibility = Visibility.Visible;
        }
        CollapseFrom(_holidays, used);
    }

    private void UpdateEvents(CalendarDayViewModel day)
    {
        var used = 0;
        foreach (var evt in day.Events)
        {
            if (used == _events.Children.Count)
                _events.Children.Add(CreateEventBadge());

            var badge = (Border)_events.Children[used++];
            badge.Tag = evt;
            badge.Background = MainPage.ParseHexBrush(evt.DisplayColorHex);
            var title = (TextBlock)badge.Child;
            title.Text = evt.Title;
            title.Foreground = MainPage.ParseHexBrush(evt.TextColorHex);
            badge.Visibility = Visibility.Visible;
        }
        CollapseFrom(_events, used);
    }

    private static void CollapseFrom(StackPanel panel, int used)
    {
        for (var i = used; i < panel.Children.Count; i++)
            panel.Children[i].Visibility = Visibility.Collapsed;
        panel.Visibility = used > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private Border CreateHolidayBadge() => new()
    {
        Background = _holidayBackground,
        BorderBrush = _holidayForeground,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(3),
        Padding = new Thickness(4, 2, 4, 2),
        Margin = new Thickness(0, 2, 0, 0),
        Child = new TextBlock
        {
            FontSize = 9,
            Foreground = _holidayForeground,
            FontWeight = new Windows.UI.Text.FontWeight { Weight = 600 },
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1
        }
    };

    private Border CreateEventBadge()
    {
        var badge = new Border
        {
            CornerRadius = new CornerRadius(2),
            Padding = new Thickness(4, 2, 4, 2),
            Margin = new Thickness(0, 1, 0, 0),
            Child = new TextBlock
            {
                FontSize = 10,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxLines = 1
            }
        };
        badge.Tapped += (s, e) =>
        {
            e.Handled = true;
            if (badge.Tag is CalendarEventViewModel evt)
                _onEventTapped(evt);
        };
        return badge;
    }
}
