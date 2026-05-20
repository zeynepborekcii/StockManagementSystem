namespace StockManagement.Domain.Enums;

public enum StockMovementType
{
    Inbound = 1,
    Outbound = 2,
    TransferIn = 3,
    TransferOut = 4,
    AdjustmentIncrease = 5,
    AdjustmentDecrease = 6,
    ReturnFromSupplier = 7,
    ReturnToSupplier = 8
}
