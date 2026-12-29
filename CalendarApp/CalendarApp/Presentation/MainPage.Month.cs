using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace CalendarApp.Presentation;

// Month view: cell reuse and the slide between months.
public sealed partial class MainPage
{
    private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(250);

    /// <summary>One of the two month grids, with its reusable cells.</summary>
    private sealed class MonthPage
    {
        public MonthPage(Grid grid)
        {
            Grid = grid;
            Grid.RenderTransform = Offset;
            for (int c = 0; c < 7; c++)
                Grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int r = 0; r < 6; r++)
                Grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        public Grid Grid { get; }
        public TranslateTransform Offset { get; } = new();
        public List<MonthDayCell> Cells { get; } = new();
    }

    private MonthPage _shownMonth = null!;
    private MonthPage _spareMonth = null!;
    private DateTime? _renderedDate;
    private Storyboard? _slide;

    private void InitializeMonthGrids()
    {
        _shownMonth = new MonthPage(MonthGridA);
        _spareMonth = new MonthPage(MonthGridB);
    }

    private void ForgetRenderedMonth() => _renderedDate = null;

    /// <summary>Keeps a sliding month from drawing outside the calendar area.</summary>
    private void OnMonthHostSizeChanged(object sender, SizeChangedEventArgs e)
        => MonthHost.Clip = new RectangleGeometry { Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };

    private void BuildMonthGrid(ObservableCollection<CalendarDayViewModel> days)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();

        // +1 = moving forward in time, -1 = back, 0 = same month redrawn (no slide).
        var date = _viewModel?.DisplayDate.Date;
        var direction = 0;
        if (days.Count > 0 && date is { } newDate && _renderedDate is { } oldDate && MonthHost.ActualWidth > 0)
            direction = Math.Sign(newDate.CompareTo(oldDate));
        _renderedDate = days.Count > 0 ? date : null;

        if (direction == 0)
        {
            FillMonth(_shownMonth, days);
        }
        else
        {
            FinishSlide();
            var outgoing = _shownMonth;
            var incoming = _spareMonth;
            FillMonth(incoming, days);
            _shownMonth = incoming;
            _spareMonth = outgoing;
            StartSlide(outgoing, incoming, direction);
        }

        LogMonthGridTiming(_shownMonth.Grid, watch);
    }

    private void FillMonth(MonthPage page, ObservableCollection<CalendarDayViewModel> days)
    {
        if (page.Cells.Count == 0 && days.Count > 0)
        {
            for (int i = 0; i < 42; i++)
            {
                var cell = new MonthDayCell(evt => _viewModel?.EditEventCommand.Execute(evt));
                Grid.SetRow(cell.Root, i / 7);
                Grid.SetColumn(cell.Root, i % 7);
                page.Grid.Children.Add(cell.Root);
                page.Cells.Add(cell);
            }
        }

        var theme = new MonthCellTheme(
            GetPrimaryTextBrush(),
            GetSecondaryTextBrush(),
            GetDividerBrush(),
            (Brush)Application.Current.Resources["PrimaryBrush"],
            Services.ThemeApplier.Uses3DBevels);

        for (int i = 0; i < page.Cells.Count; i++)
        {
            if (i < days.Count)
                page.Cells[i].Update(days[i], theme);
            else
                page.Cells[i].Root.Visibility = Visibility.Collapsed;
        }
    }

    private void StartSlide(MonthPage outgoing, MonthPage incoming, int direction)
    {
        var width = MonthHost.ActualWidth;

        // Park the new month just off screen until the animation starts.
        incoming.Offset.X = direction * width;
        incoming.Grid.Visibility = Visibility.Visible;

        var slide = new Storyboard();
        slide.Children.Add(CreateSlideAnimation(outgoing.Offset, 0, -direction * width));
        slide.Children.Add(CreateSlideAnimation(incoming.Offset, direction * width, 0));
        slide.Completed += (_, _) =>
        {
            if (_slide == slide) FinishSlide();
        };
        _slide = slide;

        // Start after the new month has been laid out, so layout does not eat the first frames.
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (_slide == slide) slide.Begin();
        });
    }

    private static DoubleAnimation CreateSlideAnimation(TranslateTransform target, double from, double to)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(SlideDuration),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, nameof(TranslateTransform.X));
        return animation;
    }

    /// <summary>Puts both grids in their resting state, ending any slide in progress.</summary>
    private void FinishSlide()
    {
        if (_slide == null) return;
        var slide = _slide;
        _slide = null;
        slide.Stop();
        _shownMonth.Offset.X = 0;
        _spareMonth.Offset.X = 0;
        _spareMonth.Grid.Visibility = Visibility.Collapsed;
    }

    /// <summary>Logs how long the grid update and the following layout pass took.</summary>
    private void LogMonthGridTiming(Grid grid, System.Diagnostics.Stopwatch watch)
    {
        var updateMs = watch.ElapsedMilliseconds;
        void OnLayout(object? sender, object e)
        {
            grid.LayoutUpdated -= OnLayout;
            Console.WriteLine($"[Perf] Month grid: update {updateMs} ms, through layout {watch.ElapsedMilliseconds} ms");
        }
        grid.LayoutUpdated += OnLayout;
    }
}
