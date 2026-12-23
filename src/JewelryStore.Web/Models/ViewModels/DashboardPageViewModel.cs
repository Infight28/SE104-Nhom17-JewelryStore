namespace JewelryStore.Web.Models.ViewModels;

public sealed record DashboardMetric(string Key, string Label, string Value, string Note);

public sealed record DashboardPageViewModel(DateOnly Today, IReadOnlyList<DashboardMetric> Metrics, string? PeriodStatus);
