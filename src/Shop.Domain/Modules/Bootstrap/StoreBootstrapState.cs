using Shop.Domain.Common;

namespace Shop.Domain.Modules.Bootstrap;

public class StoreBootstrapState : AggregateRoot<Guid>, IAuditableEntity
{
    public BootstrapStatus Status { get; private set; } = BootstrapStatus.NotInitialized;
    public Guid? ActiveSeedBatchId { get; private set; }
    public string? SeedVersion { get; private set; }
    public DateTime? SeededAtUtc { get; private set; }
    public DateTime? PurgedAtUtc { get; private set; }
    public string? PurgedBy { get; private set; }

    // Store Setup Wizard tracking
    public StoreSetupStatus SetupStatus { get; private set; } = StoreSetupStatus.NotStarted;
    public int ActiveStep { get; private set; } = 1;
    public string CompletedStepsJson { get; private set; } = "[]";
    public string? StoreSettingsJson { get; private set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    private StoreBootstrapState() { }

    public static StoreBootstrapState Initialize()
    {
        return new StoreBootstrapState
        {
            Id = Guid.NewGuid(),
            Status = BootstrapStatus.NotInitialized,
            SetupStatus = StoreSetupStatus.NotStarted,
            ActiveStep = 1,
            CompletedStepsJson = "[]",
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void MarkDemoSeeded(Guid seedBatchId, string seedVersion)
    {
        Status = BootstrapStatus.DemoSeeded;
        ActiveSeedBatchId = seedBatchId;
        SeedVersion = seedVersion;
        SeededAtUtc = DateTime.UtcNow;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void MarkDemoPurged(string? purgedBy)
    {
        Status = BootstrapStatus.DemoPurged;
        PurgedAtUtc = DateTime.UtcNow;
        PurgedBy = purgedBy;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = purgedBy;
    }

    public void UpdateSetupProgress(int activeStep, string completedStepsJson, string? storeSettingsJson, StoreSetupStatus status)
    {
        ActiveStep = activeStep;
        CompletedStepsJson = completedStepsJson;
        if (!string.IsNullOrWhiteSpace(storeSettingsJson))
        {
            StoreSettingsJson = storeSettingsJson;
        }
        SetupStatus = status;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void PublishCustomStore(string? publishedBy)
    {
        Status = BootstrapStatus.CustomStore;
        SetupStatus = StoreSetupStatus.Published;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = publishedBy;
    }
}
