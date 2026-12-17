using System.Text.Json;

namespace Shop.Application.Modules.Bootstrap;

public interface IStoreSetupService
{
    Task<StoreSetupStatusDto> GetSetupStatusAsync(CancellationToken cancellationToken = default);
    Task<StoreSetupStatusDto> SaveStepDataAsync(int stepNumber, JsonElement stepData, string adminUserId, CancellationToken cancellationToken = default);
    Task<int> CreateStarterCategoriesAsync(string templateGroup, string adminUserId, CancellationToken cancellationToken = default);
    Task<int> ImportCatalogCsvAsync(Stream fileStream, string adminUserId, CancellationToken cancellationToken = default);
    Task<bool> PublishStoreAsync(string adminUserId, CancellationToken cancellationToken = default);
    Task<PublicStoreSettingsDto> GetPublicSettingsAsync(CancellationToken cancellationToken = default);
}
