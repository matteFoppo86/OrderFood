using System.Text.Json;

namespace FestaOrdini.Web.Services;

public sealed record Station(string Id, string Name);

/// <summary>
/// Una personalizzazione di un prodotto.
/// Se <paramref name="Default"/> è true l'ingrediente è già compreso e il cliente può toglierlo ("senza ...");
/// altrimenti è un'aggiunta che il cliente può scegliere ("con ...").
/// </summary>
public sealed record MenuOption(string Id, string Name, decimal Price = 0, bool Default = false);

public sealed record MenuItem(
    string Id,
    string Name,
    decimal Price,
    string Station,
    string? Description = null,
    bool Available = true,
    IReadOnlyList<MenuOption>? Options = null)
{
    public bool HasOptions => Options is { Count: > 0 };

    public IReadOnlySet<string> DefaultOptionIds =>
        (Options ?? []).Where(o => o.Default).Select(o => o.Id).ToHashSet();

    /// <summary>Prezzo unitario con le opzioni scelte.</summary>
    public decimal PriceWith(IReadOnlySet<string> selected) =>
        Price + (Options ?? []).Where(o => selected.Contains(o.Id)).Sum(o => o.Price);

    /// <summary>Descrizione leggibile della personalizzazione, per cucina e cliente.</summary>
    public IReadOnlyList<string> Describe(IReadOnlySet<string> selected)
    {
        var text = new List<string>();
        foreach (var o in Options ?? [])
        {
            var chosen = selected.Contains(o.Id);
            if (o.Default && !chosen) text.Add($"senza {o.Name}");
            else if (!o.Default && chosen) text.Add($"con {o.Name}");
        }
        return text;
    }
}

public sealed record MenuCategory(string Name, IReadOnlyList<MenuItem> Items);

/// <param name="EventInfo">Riga facoltativa sotto il titolo, es. data e luogo.</param>
public sealed record Menu(string EventName, IReadOnlyList<Station> Stations, IReadOnlyList<MenuCategory> Categories, string? EventInfo = null)
{
    public MenuItem? Find(string id) =>
        Categories.SelectMany(c => c.Items).FirstOrDefault(i => i.Id == id);
}

/// <summary>
/// Legge il menu da un file JSON. Se il file cambia, il nuovo menu vale per i nuovi ordini
/// senza riavviare l'app (utile per segnare un piatto come esaurito).
/// </summary>
public sealed class MenuService(IConfiguration config, IWebHostEnvironment env)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private readonly Lock _lock = new();
    private Menu? _cached;
    private DateTime _cachedAt;

    private string MenuPath => Path.Combine(env.ContentRootPath, config["Menu:Path"] ?? "menu.json");

    public Menu Get()
    {
        var path = MenuPath;
        var modified = File.GetLastWriteTimeUtc(path);
        lock (_lock)
        {
            if (_cached is null || modified != _cachedAt)
            {
                var text = File.ReadAllText(path);
                _cached = JsonSerializer.Deserialize<Menu>(text, Json)
                    ?? throw new InvalidOperationException($"Menu non valido: {path}");
                _cachedAt = modified;
            }
            return _cached;
        }
    }
}
