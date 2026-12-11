namespace FestaOrdini.Grains;

[GenerateSerializer]
public sealed class OrderState
{
    [Id(0)] public OrderSnapshot? Order { get; set; }
}

public sealed class OrderGrain(
    [PersistentState("order", GrainNames.Storage)] IPersistentState<OrderState> state,
    IOrderEvents events)
    : Grain, IOrderGrain
{
    private int Number => (int)this.GetPrimaryKeyLong();

    public async Task<OrderSnapshot> Place(PlaceOrderRequest request)
    {
        if (state.State.Order is not null)
            throw new InvalidOperationException($"L'ordine {Number} esiste già.");

        var lines = request.Lines.Where(l => l.Quantity > 0).ToList();
        if (lines.Count == 0)
            throw new ArgumentException("L'ordine non contiene prodotti.");

        var order = new OrderSnapshot(
            Number,
            request.CustomerName.Trim(),
            string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            lines,
            OrderStatus.InQueue,
            DateTimeOffset.Now,
            null,
            Phone: string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim());

        return await Save(order);
    }

    public Task<OrderSnapshot?> Get() => Task.FromResult(state.State.Order);

    public async Task<OrderSnapshot> MarkStationDone(string station)
    {
        var current = Existing();
        EnsureStation(current, station);
        if (current.Status != OrderStatus.InQueue || current.IsStationDone(station)) return current;
        var done = (current.DoneStations ?? []).Append(station).ToList();
        return await Save(current with { DoneStations = done });
    }

    public async Task<OrderSnapshot> MarkStationNotDone(string station)
    {
        var current = Existing();
        EnsureStation(current, station);
        if (current.Status != OrderStatus.InQueue || !current.IsStationDone(station)) return current;
        var done = current.DoneStations!.Where(s => s != station).ToList();
        return await Save(current with { DoneStations = done });
    }

    public async Task<OrderSnapshot> Reopen()
    {
        var current = Existing();
        if (current.Status != OrderStatus.Ready) return current;
        return await Save(current with { Status = OrderStatus.InQueue, ReadyAt = null });
    }

    private OrderSnapshot Existing() => state.State.Order
        ?? throw new InvalidOperationException($"L'ordine {Number} non esiste.");

    private void EnsureStation(OrderSnapshot order, string station)
    {
        if (!order.Stations.Contains(station))
            throw new ArgumentException($"L'ordine {Number} non ha piatti per la postazione \"{station}\".");
    }

    public Task<OrderSnapshot> MarkReady() =>
        Transition(OrderStatus.Ready, o => o with { Status = OrderStatus.Ready, ReadyAt = DateTimeOffset.Now });

    public Task<OrderSnapshot> MarkPickedUp() =>
        Transition(OrderStatus.PickedUp, o => o with { Status = OrderStatus.PickedUp });

    public Task<OrderSnapshot> Cancel() =>
        Transition(OrderStatus.Cancelled, o => o with { Status = OrderStatus.Cancelled });

    private async Task<OrderSnapshot> Transition(OrderStatus target, Func<OrderSnapshot, OrderSnapshot> change)
    {
        var current = Existing();
        if (current.Status == target) return current;
        return await Save(change(current));
    }

    private async Task<OrderSnapshot> Save(OrderSnapshot order)
    {
        state.State.Order = order;
        await state.WriteStateAsync();
        await GrainFactory.GetGrain<IQueueGrain>(GrainNames.SingletonKey).Upsert(order);
        events.Publish(order);
        return order;
    }
}
