using OpenCRM.Admin.Api.Models;

namespace OpenCRM.Admin.Api;

public sealed partial class AdminSessionClient
{
    /// <summary> Загружает внешние отчёты с использованием текущей сессии администратора. </summary>
    public Task<AdminExternalAnalytics> GetExternalAnalyticsAsync(
        int periodDays,
        bool refresh,
        CancellationToken cancellationToken = default) =>
        this.GetAuthorizedReportAsync<AdminExternalAnalytics>(
            $"api/v1/admin/dashboard/external-analytics?periodDays={periodDays}&refresh={(refresh ? "true" : "false")}",
            "Не удалось загрузить внешнюю аналитику.",
            cancellationToken);
}
