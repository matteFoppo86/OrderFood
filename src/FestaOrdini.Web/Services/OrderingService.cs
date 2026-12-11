using FestaOrdini.Grains;
using FestaOrdini.Web.Services.WhatsApp;
using Microsoft.Extensions.Options;

namespace FestaOrdini.Web.Services;

/// <summary>Un prodotto nel carrello del cliente, con le opzioni scelte.</summary>
public sealed record CartLine(string ItemId, IReadOnlySet<string> SelectedOptions, int Quantity)
{
    /// <summary>Due righe con lo stesso prodotto e le stesse opzioni si sommano.</summary>
    public string Key => ItemId + "|" + string.Join(",", SelectedOptions.Order());
}

/// <summary>Crea gli ordini dei clienti usando i prezzi del menu (mai quelli inviati dal browser).</summary>
public sealed class OrderingService(IGrainFactory grains, MenuService menuService, IOptions<WhatsAppOptions> whatsApp)
{
    public async Task<OrderSnapshot> PlaceAsync(string customerName, string? notes, IEnumerable<CartLine> cart, string? phone = null)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Inserisci un nome per la chiamata.");

        string? normalizedPhone = null;
        if (whatsApp.Value.Enabled && !string.IsNullOrWhiteSpace(phone))
        {
            normalizedPhone = PhoneNumber.Normalize(phone, whatsApp.Value.DefaultCountryCode)
                ?? throw new ArgumentException("Il numero di telefono non sembra valido.");
        }

        var menu = menuService.Get();
        var lines = new List<OrderLine>();
        foreach (var entry in cart)
        {
            if (entry.Quantity <= 0) continue;
            var item = menu.Find(entry.ItemId);
            if (item is null || !item.Available)
                throw new ArgumentException($"Il prodotto \"{entry.ItemId}\" non è più disponibile.");

            // Teniamo solo opzioni che esistono davvero nel menu.
            var valid = (item.Options ?? []).Select(o => o.Id).Where(entry.SelectedOptions.Contains).ToHashSet();
            lines.Add(new OrderLine(
                item.Id,
                item.Name,
                item.Station,
                Math.Min(entry.Quantity, 50),
                item.PriceWith(valid),
                item.Describe(valid)));
        }
        if (lines.Count == 0)
            throw new ArgumentException("Scegli almeno un prodotto.");

        var number = await grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
        return await grains.GetGrain<IOrderGrain>(number).Place(new PlaceOrderRequest(customerName, notes, lines, normalizedPhone));
    }
}
