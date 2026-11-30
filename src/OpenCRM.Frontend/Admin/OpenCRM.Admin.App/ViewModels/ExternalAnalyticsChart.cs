namespace OpenCRM.Admin.App.ViewModels;

/// <summary> График показателей с общей единицей измерения. </summary>
public sealed record ExternalAnalyticsChart(string Title, IReadOnlyList<DashboardChartSeries> Series);
