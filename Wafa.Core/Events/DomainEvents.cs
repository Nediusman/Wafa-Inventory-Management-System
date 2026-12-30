namespace Wafa.Core.Events;

public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}

public sealed class StockChangedEventArgs : EventArgs, IDomainEvent
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal PreviousStock { get; init; }
    public decimal NewStock { get; init; }
    public decimal MinimumStockLevel { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public sealed class LowStockDetectedEventArgs : EventArgs, IDomainEvent
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal CurrentStock { get; init; }
    public decimal MinimumStockLevel { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public sealed class OutOfStockEventArgs : EventArgs, IDomainEvent
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public sealed class SaleCompletedEventArgs : EventArgs, IDomainEvent
{
    public int SaleId { get; init; }
    public string ReceiptNumber { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public decimal EstimatedProfit { get; init; }
    public bool IsCredit { get; init; }
    public int? CustomerId { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public sealed class CreditOverdueEventArgs : EventArgs, IDomainEvent
{
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public decimal OverdueAmount { get; init; }
    public DateTime DueDate { get; init; }
    public int DaysOverdue { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event-driven publisher/subscriber bus using C# EventHandler&lt;T&gt; delegates.
/// Returns IDisposable so subscribers can unsubscribe cleanly when disposed.
/// </summary>
public interface IEventBus
{
    event EventHandler<IDomainEvent>? DomainEventRaised;
    IDisposable Subscribe<TEvent>(EventHandler<TEvent> handler) where TEvent : EventArgs, IDomainEvent;
    void Publish<TEvent>(object? sender, TEvent eventArgs) where TEvent : EventArgs, IDomainEvent;
    IReadOnlyList<string> GetRecentEventLog(int count = 20);
}
