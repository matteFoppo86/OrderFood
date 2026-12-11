using FestaOrdini.Grains;
using Microsoft.AspNetCore.Components;

namespace FestaOrdini.Web.Components;

/// <summary>
/// Base per le pagine dello staff: tiene la lista degli ordini attivi
/// e la ricarica ogni volta che un ordine cambia.
/// </summary>
public abstract class LiveOrdersBase : ComponentBase, IDisposable
{
    [Inject] protected IGrainFactory Grains { get; set; } = default!;
    [Inject] private IOrderEvents Events { get; set; } = default!;

    protected IReadOnlyList<OrderSnapshot> Active { get; private set; } = [];

    protected IOrderGrain Order(int number) => Grains.GetGrain<IOrderGrain>(number);

    protected override async Task OnInitializedAsync()
    {
        Events.OrderChanged += OnOrderChanged;
        await Load();
    }

    private void OnOrderChanged(OrderSnapshot changed) => _ = InvokeAsync(async () =>
    {
        await Load();
        StateHasChanged();
    });

    private async Task Load()
    {
        Active = await Grains.GetGrain<IQueueGrain>(GrainNames.SingletonKey).GetActive();
        OnOrdersLoaded();
    }

    /// <summary>Chiamato dopo ogni ricarica di <see cref="Active"/>, per ricalcolare le viste derivate.</summary>
    protected virtual void OnOrdersLoaded() { }

    public void Dispose() => Events.OrderChanged -= OnOrderChanged;
}
