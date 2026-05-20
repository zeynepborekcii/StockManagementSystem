namespace StockManagement.Domain.Enums;

public enum NotificationType
{
    General = 1,
    CriticalStockAlert = 2,
    ReplenishmentRequest = 3,
    StockMovement = 4,
    System = 5,
    InitialStockAdded = 6,
    StockIn = 7,
    StockOut = 8,
    CriticalStockResolved = 9,
    PurchaseDelivered = 10
}
