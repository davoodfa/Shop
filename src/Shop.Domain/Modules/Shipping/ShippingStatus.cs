namespace Shop.Domain.Modules.Shipping;

public enum ShippingStatus
{
    Pending = 1,
    ReadyForPickup = 2,
    PickedUp = 3,
    InTransit = 4,
    OutForDelivery = 5,
    Delivered = 6,
    FailedDelivery = 7,
    Returned = 8
}
