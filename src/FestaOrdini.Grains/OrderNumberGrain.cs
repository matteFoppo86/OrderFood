namespace FestaOrdini.Grains;

[GenerateSerializer]
public sealed class OrderNumberState
{
    [Id(0)] public int Last { get; set; }
}

public sealed class OrderNumberGrain(
    [PersistentState("counter", GrainNames.Storage)] IPersistentState<OrderNumberState> state)
    : Grain, IOrderNumberGrain
{
    public async Task<int> Next()
    {
        state.State.Last++;
        await state.WriteStateAsync();
        return state.State.Last;
    }
}
