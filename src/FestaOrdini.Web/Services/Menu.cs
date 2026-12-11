using System.Text.Json;

namespace FestaOrdini.Web.Services;

public sealed record Station(string Id, string Name);

public sealed record MenuItem(string Id, string Name, decimal Price, string Station, string? Description = null, bool Available = true);

public sealed record MenuCategory(string Name, IReadOnlyList<MenuItem> Items);

public sealed record Menu(string EventName, IReadOnlyList<Station> Stations, IReadOnlyList<MenuCategory> Categories)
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
