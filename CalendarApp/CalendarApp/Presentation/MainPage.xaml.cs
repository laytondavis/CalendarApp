using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace CalendarApp.Presentation;

public sealed partial class MainPage : Page
{
    // ── Theme-aware brush helpers ────────────────────────────────────────
    // Resolve brushes from the app's ThemeDictionaries so they respect
    // the current Light/Dark/Custom theme at the time of grid rebuild.

    private static Brush GetPrimaryTextBrush()
    {
        if (Application.Current.Resources.TryGetValue("OnSurfaceColor", out var colorObj) && colorObj is Windows.UI.Color color)
            return new SolidColorBrush(color);
        return GetPrimaryTextBrush();
    }

    private static Brush GetSecondaryTextBrush()
    {
        if (Application.Current.Resources.TryGetValue("OnSurfaceVariantColor", out var colorObj) && colorObj is Windows.UI.Color color)
            return new SolidColorBrush(color);
        return GetSecondaryTextBrush();
    }

    private static Brush GetDividerBrush()
    {
        if (Application.Current.Resources.TryGetValue("OutlineVariantColor", out var colorObj) && colorObj is Windows.UI.Color color)
            return new SolidColorBrush(color);
        return GetDividerBrush();
    }

    private MainViewModel? _viewModel;

    public MainPage()
    {
        this.InitializeComponent();
        this.DataContextChanged += OnDataContextChanged;

        // Set in code-behind because Uno's XAML parser rejects space-separated
        // ManipulationModes flags — must use the bitwise enum combination instead.
        // No inertia: the swipe acts while the finger is moving, so there is no glide to wait for.
        RootGrid.ManipulationMode = Microsoft.UI.Xaml.Input.ManipulationModes.TranslateX;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (args.NewValue is MainViewModel vm && vm != _viewModel)
        {
            // Unsubscribe from old
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = vm;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            // Initial build if data already loaded
            if (_viewModel.MonthDays.Count > 0)
            {
                BuildMonthGrid(_viewModel.MonthDays);
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_viewModel == null) return;

        void RunOnUI(Action action)
        {
            if (DispatcherQueue.HasThreadAccess) action();
            else DispatcherQueue.TryEnqueue(() => action());
        }

        if (e.PropertyName == nameof(MainViewModel.MonthDays))
        {
            RunOnUI(() =>
            {
                try
                {
                    BuildMonthGrid(_viewModel.MonthDays);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[CalendarApp] ERROR in BuildMonthGrid: {ex}");
                }
            });
        }
        else if (e.PropertyName == nameof(MainViewModel.YearMonths))
        {
            RunOnUI(() =>
            {
                try
                {
                    BuildYearGrid(_viewModel.YearMonths);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[CalendarApp] ERROR in BuildYearGrid: {ex}");
                }
            });
        }
    }

    private readonly List<MonthDayCell> _monthCells = new();

    private void BuildMonthGrid(ObservableCollection<CalendarDayViewModel> days)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();

        if (_monthCells.Count == 0 && days.Count > 0)
        {
            for (int i = 0; i < 42; i++)
            {
                var cell = new MonthDayCell(evt => _viewModel?.EditEventCommand.Execute(evt));
                Grid.SetRow(cell.Root, i / 7);
                Grid.SetColumn(cell.Root, i % 7);
                MonthGrid.Children.Add(cell.Root);
                _monthCells.Add(cell);
            }
        }

        var theme = new MonthCellTheme(
            GetPrimaryTextBrush(),
            GetSecondaryTextBrush(),
            GetDividerBrush(),
            (Brush)Application.Current.Resources["PrimaryBrush"],
            Services.ThemeApplier.Uses3DBevels);

        for (int i = 0; i < _monthCells.Count; i++)
        {
            if (i < days.Count)
                _monthCells[i].Update(days[i], theme);
            else
                _monthCells[i].Root.Visibility = Visibility.Collapsed;
        }

        LogMonthGridTiming(watch);
    }

    /// <summary>Logs how long the grid update and the following layout pass took.</summary>
    private void LogMonthGridTiming(System.Diagnostics.Stopwatch watch)
    {
        var updateMs = watch.ElapsedMilliseconds;
        void OnLayout(object? sender, object e)
        {
            MonthGrid.LayoutUpdated -= OnLayout;
            Console.WriteLine($"[Perf] Month grid: update {updateMs} ms, through layout {watch.ElapsedMilliseconds} ms");
        }
        MonthGrid.LayoutUpdated += OnLayout;
    }

    // ========== YEAR JUMP ==========

    private void OnJumpToYearClicked(object sender, RoutedEventArgs e)
    {
        if (_viewModel == null) return;
        if (NavigationTitleButton?.Flyout is Flyout flyout)
            flyout.Hide();
        _viewModel.JumpToYearCommand.Execute(null);
    }

    // ========== YEAR VIEW ==========

    private void BuildYearGrid(ObservableCollection<YearMonthViewModel> months)
    {
        YearGrid.Children.Clear();

        for (int i = 0; i < months.Count; i++)
        {
            int row = i / 4;
            int col = i % 4;

            var miniMonth = CreateMiniMonthPanel(months[i]);
            Grid.SetRow(miniMonth, row);
            Grid.SetColumn(miniMonth, col);
            YearGrid.Children.Add(miniMonth);
        }
    }

    private Border CreateMiniMonthPanel(YearMonthViewModel month)
    {
        var border = new Border
        {
            Padding = new Thickness(12),
            Margin = new Thickness(4),
        };

        if (Services.ThemeApplier.Uses3DBevels)
        {
            // Raised 3D panel effect
            border.CornerRadius = new CornerRadius(2);
            border.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 128, 128, 128));
            border.BorderThickness = new Thickness(1, 1, 2, 2);
        }
        else
        {
            border.CornerRadius = new CornerRadius(8);
        }

        var panel = new StackPanel();

        // Month name header
        var monthName = new TextBlock
        {
            Text = month.MonthName,
            FontSize = 14,
            FontWeight = new Windows.UI.Text.FontWeight { Weight = 600 },
            Margin = new Thickness(0, 0, 0, 8)
        };
        panel.Children.Add(monthName);

        // Day of week headers (S M T W T F S)
        var headerGrid = new Grid();
        string[] dayHeaders = { "S", "M", "T", "W", "T", "F", "S" };
        for (int c = 0; c < 7; c++)
        {
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var header = new TextBlock
            {
                Text = dayHeaders[c],
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = GetSecondaryTextBrush()
            };
            Grid.SetColumn(header, c);
            headerGrid.Children.Add(header);
        }
        panel.Children.Add(headerGrid);

        // Days grid - calculate rows needed
        int totalCells = month.Days.Count;
        int rowCount = (totalCells + 6) / 7; // ceiling division

        var daysGrid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        for (int c = 0; c < 7; c++)
            daysGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int r = 0; r < rowCount; r++)
            daysGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < month.Days.Count; i++)
        {
            var day = month.Days[i];
            int row = i / 7;
            int col = i % 7;

            var cell = new Grid
            {
                Width = 24,
                Height = 24,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            if (day.IsToday)
            {
                var circle = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = 20,
                    Height = 20,
                    Fill = (Brush)Application.Current.Resources["PrimaryBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cell.Children.Add(circle);
            }
            else if (day.IsAstronomicalEvent)
            {
                // Teal ring to mark equinox/solstice days
                var ring = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = 20,
                    Height = 20,
                    Stroke = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 0, 160, 120)),
                    StrokeThickness = 1.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cell.Children.Add(ring);
            }
            else if (day.IsHoliday)
            {
                // Gold ring to mark Biblical holy days
                var ring = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = 20,
                    Height = 20,
                    Stroke = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 200, 130, 0)),
                    StrokeThickness = 1.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cell.Children.Add(ring);
            }

            if (!day.IsBlank)
            {
                var dayText = new TextBlock
                {
                    Text = day.DayDisplay,
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = day.IsToday
                        ? new SolidColorBrush(Colors.White)
                        : day.IsAstronomicalEvent
                            ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 0, 160, 120))
                            : day.IsHoliday
                                ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 200, 130, 0))
                                : GetPrimaryTextBrush()
                };
                cell.Children.Add(dayText);

                if (day.HasEvents)
                {
                    var dot = new Microsoft.UI.Xaml.Shapes.Ellipse
                    {
                        Width = 4,
                        Height = 4,
                        Fill = (Brush)Application.Current.Resources["PrimaryBrush"],
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Bottom
                    };
                    cell.Children.Add(dot);
                }

                if (day.IsHoliday && !string.IsNullOrEmpty(day.HolidayName))
                    ToolTipService.SetToolTip(cell, day.HolidayName);
            }

            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, col);
            daysGrid.Children.Add(cell);
        }

        panel.Children.Add(daysGrid);
        border.Child = panel;
        return border;
    }

    // ── Event click handler (shared by Week / Day / Agenda XAML DataTemplates) ──

    private void OnEventTapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement fe && fe.DataContext is CalendarEventViewModel evt)
            _viewModel?.EditEventCommand.Execute(evt);
    }

    // ── Swipe / manipulation gestures ─────────────────────────────────────

    private bool _swipeHandled;

    /// <summary>
    /// Handles horizontal swipe gestures on the main calendar area.
    /// Left swipe → next period (next month / week / day).
    /// Right swipe → previous period.
    /// Works on Android/iOS touch and Windows touch screens.
    /// The ManipulationMode="TranslateX" on the root Grid ensures this only
    /// fires for horizontal gestures; vertical scrolling in child controls
    /// (month ScrollViewer, etc.) is unaffected.
    /// </summary>
    private void OnCalendarSwipeStarted(object sender, ManipulationStartedRoutedEventArgs e)
        => _swipeHandled = false;

    private void OnCalendarSwipeDelta(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        const double minSwipeDistance = 40; // dp
        var dx = e.Cumulative.Translation.X;
        if (_swipeHandled || Math.Abs(dx) < minSwipeDistance) return;
        _swipeHandled = true; // one period per swipe

        if (dx < 0)
            _viewModel?.NextCommand.Execute(null);
        else
            _viewModel?.PreviousCommand.Execute(null);
    }

    // ── Color helpers ──────────────────────────────────────────────────────

    internal static SolidColorBrush ParseHexBrush(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            try
            {
                var r = Convert.ToByte(hex[0..2], 16);
                var g = Convert.ToByte(hex[2..4], 16);
                var b = Convert.ToByte(hex[4..6], 16);
                return new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b));
            }
            catch { }
        }
        return new SolidColorBrush(Colors.DodgerBlue);
    }
}
