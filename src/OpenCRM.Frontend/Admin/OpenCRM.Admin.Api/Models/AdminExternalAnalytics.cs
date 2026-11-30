namespace OpenCRM.Admin.Api.Models;

/// <summary> Внешние отчёты, подключённые продуктом к дашборду. </summary>
public sealed class AdminExternalAnalytics
{
    /// <summary> Отчёты отдельных провайдеров. </summary>
    public IReadOnlyList<AdminAnalyticsProvider> Providers { get; init; } = [];
}
