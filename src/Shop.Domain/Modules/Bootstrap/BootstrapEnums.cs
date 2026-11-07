namespace Shop.Domain.Modules.Bootstrap;

public enum BootstrapStatus
{
    NotInitialized = 0,
    DemoSeeded = 1,
    DemoPurged = 2,
    CustomStore = 3
}

public enum StoreSetupStatus
{
    NotStarted = 0,
    InProgress = 1,
    ReadyForReview = 2,
    Published = 3
}
