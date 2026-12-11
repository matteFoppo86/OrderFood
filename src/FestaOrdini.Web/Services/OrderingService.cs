using FestaOrdini.Grains;

namespace FestaOrdini.Web.Services;

/// <summary>Crea gli ordini dei clienti usando i prezzi del menu (mai quelli inviati dal browser).</summary>
public sealed class OrderingService(IGrainFactory grains, MenuService menuService)
{
    public async Task<OrderSnapshot> PlaceAsync(string customerName, string? notes, IReadOnlyDictionary<string, int> quantities)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Inserisci un nome per la chiamata.");

        var menu = menuService.Get();
        var lines = new List<OrderLine>();
        foreach (var (itemId, qty) in quantities)
        {
            if (qty <= 0) continue;
            var item = menu.Find(itemId);
            if (item is null || !item.Available)
                throw new ArgumentException($"Il prodotto \"{itemId}\" non è più disponibile.");
            lines.Add(new OrderLine(item.Id, item.Name, item.Station, Math.Min(qty, 50), item.Price));
        }
        if (lines.Count == 0)
            throw new ArgumentException("Scegli almeno un prodotto.");

        var number = await grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
        return await grains.GetGrain<IOrderGrain>(number).Place(new PlaceOrderRequest(customerName, notes, lines));
    }
}
