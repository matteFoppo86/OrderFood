namespace FestaOrdini.Grains;

/// <summary>Stato di un ordine nel suo ciclo di vita.</summary>
public enum OrderStatus
{
    /// <summary>Ricevuto e in coda in cucina.</summary>
    InQueue = 0,
    /// <summary>Pronto al pass, il cliente può ritirarlo.</summary>
    Ready = 1,
    /// <summary>Ritirato dal cliente.</summary>
    PickedUp = 2,
    /// <summary>Annullato.</summary>
    Cancelled = 3,
}

/// <summary>
/// Una riga dell'ordine: un prodotto del menu con la sua quantità.
/// <paramref name="Options"/> descrive la personalizzazione, es. "con cipolle", "senza coleslaw".
/// <paramref name="UnitPrice"/> comprende già il prezzo delle eventuali aggiunte.
/// </summary>
[GenerateSerializer, Immutable]
public sealed record OrderLine(
    [property: Id(0)] string ItemId,
    [property: Id(1)] string Name,
    [property: Id(2)] string Station,
    [property: Id(3)] int Quantity,
    [property: Id(4)] decimal UnitPrice,
    [property: Id(5)] IReadOnlyList<string>? Options = null)
{
    public decimal Total => Quantity * UnitPrice;

    public bool HasOptions => Options is { Count: > 0 };

    public string OptionsText => HasOptions ? string.Join(", ", Options!) : "";
}

/// <summary>Richiesta del cliente per un nuovo ordine (prezzi già risolti dal menu lato server).</summary>
[GenerateSerializer, Immutable]
public sealed record PlaceOrderRequest(
    [property: Id(0)] string CustomerName,
    [property: Id(1)] string? Notes,
    [property: Id(2)] IReadOnlyList<OrderLine> Lines,
    [property: Id(3)] string? Phone = null);

/// <summary>Fotografia di un ordine, usata da tutte le viste.</summary>
[GenerateSerializer, Immutable]
public sealed record OrderSnapshot(
    [property: Id(0)] int Number,
    [property: Id(1)] string CustomerName,
    [property: Id(2)] string? Notes,
    [property: Id(3)] IReadOnlyList<OrderLine> Lines,
    [property: Id(4)] OrderStatus Status,
    [property: Id(5)] DateTimeOffset CreatedAt,
    [property: Id(6)] DateTimeOffset? ReadyAt,
    [property: Id(7)] IReadOnlyList<string>? DoneStations = null,
    [property: Id(8)] string? Phone = null)
{
    public decimal Total => Lines.Sum(l => l.Total);

    /// <summary>Postazioni coinvolte dall'ordine, nell'ordine in cui compaiono.</summary>
    public IReadOnlyList<string> Stations => Lines.Select(l => l.Station).Distinct().ToList();

    public bool IsStationDone(string station) => DoneStations?.Contains(station) == true;

    /// <summary>Tutte le postazioni hanno finito: al pass si può comporre il vassoio.</summary>
    public bool AllStationsDone => Stations.All(IsStationDone);

    public IEnumerable<OrderLine> LinesFor(string station) => Lines.Where(l => l.Station == station);
}
