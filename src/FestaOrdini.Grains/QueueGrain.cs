namespace FestaOrdini.Grains;

[GenerateSerializer]
public sealed class QueueState
{
    /// <summary>Tutti gli ordini della serata, per numero.</summary>
    [Id(0)] public Dictionary<int, OrderSnapshot> Orders { get; set; } = new();
}

public sealed class QueueGrain(
    [PersistentState("queue", GrainNames.Storage)] IPersistentState<QueueState> state)
    : Grain, IQueueGrain
{
    public async Task Upsert(OrderSnapshot order)
    {
        state.State.Orders[order.Number] = order;
        await state.WriteStateAsync();
    }

    public Task<int> OrdersAhead(int number)
    {
        if (!state.State.Orders.TryGetValue(number, out var mine) || mine.Status != OrderStatus.InQueue)
            return Task.FromResult(0);

        var ahead = state.State.Orders.Values.Count(o => o.Status == OrderStatus.InQueue && o.Number < number);
        return Task.FromResult(ahead);
    }

    public Task<IReadOnlyList<OrderSnapshot>> GetActive()
    {
        IReadOnlyList<OrderSnapshot> active = state.State.Orders.Values
            .Where(o => o.Status is OrderStatus.InQueue or OrderStatus.Ready)
            .OrderBy(o => o.Number)
            .ToList();
        return Task.FromResult(active);
    }
}
