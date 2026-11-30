using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenCRM.Admin.Api;
using OpenCRM.Admin.App.Localization;

namespace OpenCRM.Admin.App.ViewModels;

/// <summary> Управляет внешними отчётами независимо от обновления общей сводки. </summary>
public sealed partial class DashboardExternalAnalyticsViewModel(AdminSessionClient sessionClient, bool isEnabled) : ObservableObject
{
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWeek))]
    [NotifyPropertyChangedFor(nameof(IsMonth))]
    private int _periodDays = 30;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(ErrorMessage))]
    private string? _errorKey;

    [ObservableProperty]
    private IReadOnlyList<ExternalAnalyticsViewModel> _providers = [];

    public bool IsEnabled { get; } = isEnabled;

    public bool IsWeek => this.PeriodDays == 7;

    public bool IsMonth => this.PeriodDays == 30;

    public bool HasError => this.ErrorKey != null;

    public string ErrorMessage => this.ErrorKey is { } key ? AdminLocalization.Instance[key] : string.Empty;

    public event Action? SessionExpired;

    internal Task ActivateAsync()
    {
        this._isActive = this.IsEnabled;
        this.RefreshCommand.NotifyCanExecuteChanged();

        return this.IsEnabled ? this.RefreshCommand.ExecuteAsync(false) : Task.CompletedTask;
    }

    internal void Stop(bool clear)
    {
        this._isActive = false;
        this.RefreshCommand.Cancel();
        this.RefreshCommand.NotifyCanExecuteChanged();
        if (clear)
        {
            this.Providers = [];
            this.ErrorKey = null;
            this.PeriodDays = 30;
        }
    }

    internal void RefreshLocalizedValues()
    {
        this.OnPropertyChanged(nameof(ErrorMessage));
        foreach (var provider in this.Providers)
        {
            provider.RefreshLocalizedValues();
        }
    }

    private bool CanRefresh() => this._isActive && !this.IsLoading;

    [RelayCommand]
    private async Task SetPeriodAsync(int days)
    {
        if (!this._isActive || days is not (7 or 30) || days == this.PeriodDays)
        {
            return;
        }

        this.RefreshCommand.Cancel();
        if (this.RefreshCommand.ExecutionTask is { } pending)
        {
            await pending;
        }

        if (!this._isActive)
        {
            return;
        }

        this.PeriodDays = days;
        this.Providers = [];
        this.ErrorKey = null;
        await this.RefreshCommand.ExecuteAsync(false);
    }

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync(bool refresh, CancellationToken cancellationToken)
    {
        if (!this._isActive)
        {
            return;
        }

        this.IsLoading = true;
        var period = this.PeriodDays;
        try
        {
            var report = await sessionClient.GetExternalAnalyticsAsync(period, refresh, cancellationToken);
            if (this._isActive && !cancellationToken.IsCancellationRequested && period == this.PeriodDays)
            {
                this.Providers = report.Providers.Select(provider => new ExternalAnalyticsViewModel(provider)).ToArray();
                this.ErrorKey = this.Providers.Count == 0 ? "core.externalReports.empty" : null;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Смена периода или уход с дашборда отменяют текущий запрос.
        }
        catch (ApiException exception)
        {
            if (this._isActive && !cancellationToken.IsCancellationRequested)
            {
                this.HandleApiError(exception, sessionClient.HasSession);
            }
        }
        finally
        {
            this.IsLoading = false;
        }
    }

    private void HandleApiError(ApiException exception, bool hasSession)
    {
        if (!hasSession || exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            this.Stop(clear: true);
            this.SessionExpired?.Invoke();
            return;
        }

        if (exception.StatusCode == HttpStatusCode.Forbidden)
        {
            this.Providers = [];
            this.ErrorKey = "core.externalReports.forbidden";
            return;
        }

        this.ErrorKey = this.Providers.Count > 0 ? "core.externalReports.refreshFailed" : "core.externalReports.loadFailed";
    }
}
