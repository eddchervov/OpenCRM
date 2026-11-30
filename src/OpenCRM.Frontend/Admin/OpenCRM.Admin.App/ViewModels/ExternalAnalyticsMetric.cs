namespace OpenCRM.Admin.App.ViewModels;

/// <summary> Показатель внешнего отчёта и его позиция в дневных данных. </summary>
public sealed record ExternalAnalyticsMetric(int Index, string Title, string Value);
