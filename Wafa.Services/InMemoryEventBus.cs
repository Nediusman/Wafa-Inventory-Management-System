using System.Collections.Concurrent;
using Wafa.Core.Events;

namespace Wafa.Services;

public sealed class InMemoryEventBus : IEventBus
{
    public event EventHandler<IDomainEvent>? DomainEventRaised;

    private readonly ConcurrentDictionary<Type, List<Delegate>> _handlers = new();
    private readonly ConcurrentQueue<string> _eventLog = new();
    private readonly object _lock = new();

    public IDisposable Subscribe<TEvent>(EventHandler<TEvent> handler) where TEvent : EventArgs, IDomainEvent
    {
        var eventType = typeof(TEvent);
        lock (_lock)
        {
            var list = _handlers.GetOrAdd(eventType, _ => new List<Delegate>());
            list.Add(handler);
        }

        return new SubscriptionToken(() =>
        {
            lock (_lock)
            {
                if (_handlers.TryGetValue(eventType, out var list))
                {
                    list.Remove(handler);
                }
            }
        });
    }

    public void Publish<TEvent>(object? sender, TEvent eventArgs) where TEvent : EventArgs, IDomainEvent
    {
        var logEntry = $"[{eventArgs.OccurredAt:HH:mm:ss}] {typeof(TEvent).Name.Replace("EventArgs", "")}: {FormatSummary(eventArgs)}";
        _eventLog.Enqueue(logEntry);
        while (_eventLog.Count > 100 && _eventLog.TryDequeue(out _)) { }

        DomainEventRaised?.Invoke(sender, eventArgs);

        List<Delegate>? snapshot = null;
        lock (_lock)
        {
            if (_handlers.TryGetValue(typeof(TEvent), out var list) && list.Count > 0)
            {
                snapshot = list.ToList();
            }
        }

        if (snapshot is null) return;

        foreach (var del in snapshot)
        {
            if (del is EventHandler<TEvent> typedHandler)
            {
                typedHandler.Invoke(sender, eventArgs);
            }
        }
    }

    public IReadOnlyList<string> GetRecentEventLog(int count = 20)
    {
        return _eventLog.Reverse().Take(count).ToList();
    }

    private static string FormatSummary(IDomainEvent evt) => evt switch
    {
        StockChangedEventArgs sc => $"{sc.ProductName} ({sc.PreviousStock:0.##} -> {sc.NewStock:0.##}, {sc.Reason})",
        LowStockDetectedEventArgs ls => $"{ls.ProductName} stock {ls.CurrentStock:0.##} <= min {ls.MinimumStockLevel:0.##}",
        OutOfStockEventArgs oos => $"{oos.ProductName} is OUT OF STOCK",
        SaleCompletedEventArgs sale => $"Receipt {sale.ReceiptNumber} | {sale.TotalAmount:N2} ETB (Profit: {sale.EstimatedProfit:N2} ETB)",
        CreditOverdueEventArgs co => $"{co.CustomerName} overdue {co.OverdueAmount:N2} ETB ({co.DaysOverdue}d)",
        _ => evt.GetType().Name
    };

    private sealed class SubscriptionToken : IDisposable
    {
        private Action? _unsubscribe;
        public SubscriptionToken(Action unsubscribe) => _unsubscribe = unsubscribe;
        public void Dispose()
        {
            _unsubscribe?.Invoke();
            _unsubscribe = null;
        }
    }
}
