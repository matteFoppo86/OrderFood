using System.Collections.Concurrent;
using System.Threading.Channels;
using FestaOrdini.Grains;
using Microsoft.Extensions.Options;

namespace FestaOrdini.Web.Services.WhatsApp;

/// <summary>
/// Quando un ordine con numero di telefono diventa "pronto", mette in coda l'avviso WhatsApp
/// e lo invia in background, così la cucina non aspetta la risposta di Meta.
/// </summary>
public sealed class WhatsAppNotifier(
    IOrderEvents events,
    WhatsAppSender sender,
    IOptions<WhatsAppOptions> options,
    ILogger<WhatsAppNotifier> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)];

    private readonly Channel<OrderSnapshot> _queue = Channel.CreateUnbounded<OrderSnapshot>();
    // Un ordine riaperto e rimesso "pronto" non riceve un secondo messaggio.
    private readonly ConcurrentDictionary<int, bool> _notified = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        if (!o.Enabled) return;
        if (!o.IsConfigured)
        {
            logger.LogWarning("WhatsApp attivo ma non configurato: mancano PhoneNumberId o AccessToken. Nessun messaggio verrà inviato.");
            return;
        }

        events.OrderChanged += OnOrderChanged;
        try
        {
            await foreach (var order in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                await SendWithRetry(order, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally
        {
            events.OrderChanged -= OnOrderChanged;
        }
    }

    private void OnOrderChanged(OrderSnapshot order)
    {
        if (order.Status != OrderStatus.Ready || order.Phone is null) return;
        if (!_notified.TryAdd(order.Number, true)) return;
        _queue.Writer.TryWrite(order);
    }

    private async Task SendWithRetry(OrderSnapshot order, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await sender.SendOrderReadyAsync(order.Phone!, order.CustomerName, order.Number, ct);
                logger.LogInformation("Avviso WhatsApp inviato per l'ordine {Number}", order.Number);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var permanent = ex is WhatsAppException { IsPermanent: true };
                if (permanent || attempt >= RetryDelays.Length)
                {
                    logger.LogError(ex, "Avviso WhatsApp non inviato per l'ordine {Number}", order.Number);
                    return;
                }
                logger.LogWarning("Invio WhatsApp per l'ordine {Number} fallito, riprovo: {Error}", order.Number, ex.Message);
                await Task.Delay(RetryDelays[attempt], ct);
            }
        }
    }
}
