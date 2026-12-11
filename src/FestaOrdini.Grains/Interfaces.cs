namespace FestaOrdini.Grains;

/// <summary>Genera i numeri progressivi degli ordini. Usare sempre la chiave 0.</summary>
public interface IOrderNumberGrain : IGrainWithIntegerKey
{
    Task<int> Next();
}

/// <summary>Un singolo ordine. La chiave è il numero dell'ordine.</summary>
public interface IOrderGrain : IGrainWithIntegerKey
{
    Task<OrderSnapshot> Place(PlaceOrderRequest request);
    Task<OrderSnapshot?> Get();
    /// <summary>La postazione ha preparato tutti i suoi piatti di questo ordine.</summary>
    Task<OrderSnapshot> MarkStationDone(string station);
    /// <summary>Annulla un "fatto" premuto per sbaglio da una postazione.</summary>
    Task<OrderSnapshot> MarkStationNotDone(string station);
    Task<OrderSnapshot> MarkReady();
    /// <summary>Riporta in coda un ordine segnato come pronto per sbaglio.</summary>
    Task<OrderSnapshot> Reopen();
    Task<OrderSnapshot> MarkPickedUp();
    Task<OrderSnapshot> Cancel();
}

/// <summary>La coda della cucina. Usare sempre la chiave 0.</summary>
public interface IQueueGrain : IGrainWithIntegerKey
{
    Task Upsert(OrderSnapshot order);
    /// <summary>Quanti ordini ancora da preparare sono stati inviati prima di questo.</summary>
    Task<int> OrdersAhead(int number);
    /// <summary>Ordini non ancora ritirati né annullati, in ordine di arrivo.</summary>
    Task<IReadOnlyList<OrderSnapshot>> GetActive();
}

/// <summary>Nomi condivisi tra grain e host.</summary>
public static class GrainNames
{
    public const string Storage = "festa";
    public const int SingletonKey = 0;
}
