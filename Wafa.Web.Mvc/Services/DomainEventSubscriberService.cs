using Wafa.Core.Events;

namespace Wafa.Web.Mvc.Services;

/// <summary>
/// Demonstrates C# Event-Driven Programming (EDP) publisher/subscriber pattern:
/// subscribes to domain events on startup and unsubscribes cleanly on Dispose().
/// </summary>
public sealed class DomainEventSubscriberService : IHostedService, IDisposable
{
    private readonly IEventBus _eventBus;
    private readonly ILogger<DomainEventSubscriberService> _logger;
    private readonly List<IDisposable> _subscriptions = new();

    public DomainEventSubscriberService(IEventBus eventBus, ILogger<DomainEventSubscriberService> logger)
    {
        _eventBus = eventBus;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _eventBus.DomainEventRaised += OnAnyDomainEvent;
        _subscriptions.Add(_eventBus.Subscribe<LowStockDetectedEventArgs>(OnLowStock));
        _subscriptions.Add(_eventBus.Subscribe<OutOfStockEventArgs>(OnOutOfStock));
        _subscriptions.Add(_eventBus.Subscribe<CreditOverdueEventArgs>(OnCreditOverdue));
        _subscriptions.Add(_eventBus.Subscribe<SaleCompletedEventArgs>(OnSaleCompleted));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }

    private void OnAnyDomainEvent(object? sender, IDomainEvent e) =>
        _logger.LogDebug("EDP DomainEventRaised: {EventType} at {Time}", e.GetType().Name, e.OccurredAt);

    private void OnLowStock(object? sender, LowStockDetectedEventArgs e) =>
        _logger.LogWarning("EDP LowStockDetected: {Product} ({Stock} <= {Min})", e.ProductName, e.CurrentStock, e.MinimumStockLevel);

    private void OnOutOfStock(object? sender, OutOfStockEventArgs e) =>
        _logger.LogWarning("EDP OutOfStock: {Product}", e.ProductName);

    private void OnCreditOverdue(object? sender, CreditOverdueEventArgs e) =>
        _logger.LogWarning("EDP CreditOverdue: {Customer} owes {Amount} ETB ({Days}d overdue)", e.CustomerName, e.OverdueAmount, e.DaysOverdue);

    private void OnSaleCompleted(object? sender, SaleCompletedEventArgs e) =>
        _logger.LogInformation("EDP SaleCompleted: {Receipt} total {Total} ETB", e.ReceiptNumber, e.TotalAmount);

    public void Dispose()
    {
        _eventBus.DomainEventRaised -= OnAnyDomainEvent;
        foreach (var sub in _subscriptions) sub.Dispose();
        _subscriptions.Clear();
    }
}
