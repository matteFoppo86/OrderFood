namespace FestaOrdini.Grains;

/// <summary>
/// Avvisa le pagine aperte (che girano nello stesso processo del silo) quando un ordine cambia,
/// così cliente e cucina si aggiornano in tempo reale.
/// </summary>
public interface IOrderEvents
{
    event Action<OrderSnapshot>? OrderChanged;
    void Publish(OrderSnapshot order);
}

public sealed class OrderEvents : IOrderEvents
{
    public event Action<OrderSnapshot>? OrderChanged;

    public void Publish(OrderSnapshot order)
    {
        var handlers = OrderChanged;
        if (handlers is null) return;
        foreach (Action<OrderSnapshot> h in handlers.GetInvocationList())
        {
            // Un handler che fallisce (es. pagina chiusa) non deve bloccare gli altri.
            try { h(order); } catch { }
        }
    }
}
