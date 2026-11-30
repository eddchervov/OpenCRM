using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenCRM.Admin.Api.Models;
using OpenCRM.Admin.App.Localization;

namespace OpenCRM.Admin.App.ViewModels;

/// <summary> Представляет данные одного внешнего отчёта. </summary>
public sealed partial class ExternalAnalyticsViewModel : ObservableObject
{
    private static readonly string[] s_colors = ["#3478F6", "#1B9368", "#E67E35", "#9974E5", "#DB7289"];

    private readonly AdminAnalyticsProvider _provider;
    private int? _selectedMetric;

    [ObservableProperty]
    private IReadOnlyList<ExternalAnalyticsMetric> _metrics = [];

    [ObservableProperty]
    private IReadOnlyList<DashboardStatisticGroup> _dailyRows = [];

    [ObservableProperty]
    private IReadOnlyList<DashboardStatisticGroup> _utmRows = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCharts))]
    private IReadOnlyList<ExternalAnalyticsChart> _charts = [];

    [ObservableProperty]
    private bool _isChartExpanded;

    public ExternalAnalyticsViewModel(AdminAnalyticsProvider provider)
    {
        this._provider = provider;
        this.RefreshLocalizedValues();
        this.IsChartExpanded = this.HasCharts && provider.Metrics.Count <= 5;
    }

    public string Title => this._provider.Title;

    public bool HasDateRange => this._provider.DateFrom != null && this._provider.DateTo != null;

    public string DateRange => $"{ExternalAnalyticsViewModel.FormatDate(this._provider.DateFrom)} — {ExternalAnalyticsViewModel.FormatDate(this._provider.DateTo)}";

    public bool HasFetchedAt => this._provider.FetchedAt.HasValue;

    public string FetchedAtLabel => this._provider.FetchedAt is { } fetchedAt
        ? string.Format(CultureInfo.CurrentCulture, AdminLocalization.Instance["core.externalReports.fetchedAt"], fetchedAt.ToLocalTime())
        : string.Empty;

    public bool HasStatus => this.StatusLabel.Length > 0;

    public string StatusLabel => this._provider.IsStale
        ? AdminLocalization.Instance["core.externalReports.stale"]
        : this._provider.Status switch
        {
            "notConfigured" => AdminLocalization.Instance["core.externalReports.notConfigured"],
            "empty" => AdminLocalization.Instance["core.externalReports.noData"],
            "error" => AdminLocalization.Instance["core.externalReports.providerError"],
            _ => string.Empty
        };

    public string? Message => this._provider.Message;

    public bool HasMessage => !string.IsNullOrWhiteSpace(this.Message);

    public bool HasMetrics => this._provider.Metrics.Count > 0;

    public bool HasCharts => this.Charts.Count > 0;

    public bool HasDailyRows => this._provider.Days.Count > 0;

    public bool HasUtmRows => this._provider.UtmRows.Count > 0;

    internal void RefreshLocalizedValues()
    {
        this.Metrics = this._provider.Metrics.Select((metric, index) => new ExternalAnalyticsMetric(
            index, metric.Label, DashboardFormatting.Value(metric.Value, metric.Format))).ToArray();

        this.DailyRows = this._provider.Days.Select(day => new DashboardStatisticGroup(
            ExternalAnalyticsViewModel.FormatDate(day.Date), this._provider.Metrics.Select((metric, index) => new DashboardMetric(
                metric.Label, DashboardFormatting.Value(day.Values.ElementAtOrDefault(index), metric.Format))).ToArray())).ToArray();

        this.UtmRows = this._provider.UtmRows.Select(row => new DashboardStatisticGroup(
            $"{row.Source} / {row.Medium ?? "—"} / {row.Campaign ?? "—"}", [
                new(AdminLocalization.Instance["core.externalReports.visits"], DashboardFormatting.Value(row.Visits)),
                new(AdminLocalization.Instance["core.externalReports.visitors"], DashboardFormatting.Value(row.Visitors)),
                new(AdminLocalization.Instance["core.externalReports.depth"], DashboardFormatting.Value(row.PageDepth, "decimal"))
            ])).ToArray();

        this.UpdateCharts();
        this.OnPropertyChanged(nameof(DateRange));
        this.OnPropertyChanged(nameof(FetchedAtLabel));
        this.OnPropertyChanged(nameof(StatusLabel));
    }

    [RelayCommand]
    private void SelectMetric(int index)
    {
        this._selectedMetric = this._selectedMetric == index ? null : index;
        this.IsChartExpanded = true;
        this.UpdateCharts();
    }

    [RelayCommand]
    private void ShowAllMetrics()
    {
        this._selectedMetric = null;
        this.IsChartExpanded = true;
        this.UpdateCharts();
    }

    private void UpdateCharts()
    {
        if (!this.HasDailyRows)
        {
            this.Charts = [];
            return;
        }

        var series = this._provider.Metrics.Select((metric, index) => new { Metric = metric, Index = index })
            .Where(item => this._selectedMetric == null || this._selectedMetric == item.Index)
            .Select(item => new DashboardChartSeries(
                item.Metric.Label,
                ExternalAnalyticsViewModel.s_colors[item.Index % ExternalAnalyticsViewModel.s_colors.Length],
                item.Metric.Format,
                this._provider.Days.Select(day => new DashboardChartPoint(day.Date, day.Values.ElementAtOrDefault(item.Index))).ToArray()));

        this.Charts = series.GroupBy(item => item.Format)
            .Select(group => new ExternalAnalyticsChart(ExternalAnalyticsViewModel.ChartTitle(group.Key), group.ToArray()))
            .ToArray();
    }

    private static string ChartTitle(string format) => AdminLocalization.Instance[format switch
    {
        "percent" => "core.externalReports.percent",
        "duration" => "core.externalReports.duration",
        "decimal" => "core.externalReports.decimal",
        _ => "core.externalReports.count"
    }];

    private static string FormatDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.ToString("d", CultureInfo.CurrentCulture)
            : value ?? string.Empty;
}
