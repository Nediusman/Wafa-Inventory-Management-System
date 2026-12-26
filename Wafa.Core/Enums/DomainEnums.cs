namespace Wafa.Core.Enums;

public enum UserRole
{
    Owner = 1,
    Manager = 2,
    Cashier = 3
}

public enum BuyingUnit
{
    Piece = 1,
    Carton = 2,
    Dozen = 3,
    Kg = 4,
    Liter = 5,
    Pack = 6,
    Bag = 7
}

public enum StockMovementType
{
    Purchase = 1,
    Sale = 2,
    Adjustment = 3,
    Return = 4
}

public enum PaymentType
{
    Cash = 1,
    Credit = 2
}

public enum CreditTransactionType
{
    Debt = 1,
    Payment = 2
}
