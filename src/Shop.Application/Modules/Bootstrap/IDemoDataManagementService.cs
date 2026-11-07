namespace Shop.Application.Modules.Bootstrap;

public interface IDemoDataManagementService
{
    Task<DemoDataStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<DemoDataPreviewDto> GetPreviewAsync(CancellationToken cancellationToken = default);
    Task<DemoPurgeResultDto> PurgeDemoDataAsync(string adminUserId, string adminUsername, CancellationToken cancellationToken = default);
    Task<bool> ReinstallDemoDataAsync(string adminUserId, string adminUsername, CancellationToken cancellationToken = default);
}
