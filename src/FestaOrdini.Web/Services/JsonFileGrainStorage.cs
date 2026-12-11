using System.Text.Json;
using Orleans.Runtime;
using Orleans.Storage;

namespace FestaOrdini.Web.Services;

/// <summary>
/// Salva lo stato dei grain come file JSON in una cartella del PC.
/// Così, se il PC si riavvia durante la festa, ordini e numerazione non si perdono,
/// senza dover installare un database.
/// </summary>
public sealed class JsonFileGrainStorage : IGrainStorage
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _root;

    public JsonFileGrainStorage(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var path = PathFor(stateName, grainId);
        if (!File.Exists(path))
        {
            grainState.State = Activator.CreateInstance<T>();
            grainState.RecordExists = false;
            grainState.ETag = null;
            return;
        }

        await using var stream = File.OpenRead(path);
        grainState.State = await JsonSerializer.DeserializeAsync<T>(stream, Json) ?? Activator.CreateInstance<T>();
        grainState.RecordExists = true;
        grainState.ETag = File.GetLastWriteTimeUtc(path).Ticks.ToString();
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var path = PathFor(stateName, grainId);
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, grainState.State, Json);
        }
        // Scrittura atomica: un'interruzione di corrente non lascia un file a metà.
        File.Move(temp, path, overwrite: true);
        grainState.RecordExists = true;
        grainState.ETag = File.GetLastWriteTimeUtc(path).Ticks.ToString();
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var path = PathFor(stateName, grainId);
        if (File.Exists(path)) File.Delete(path);
        grainState.State = Activator.CreateInstance<T>();
        grainState.RecordExists = false;
        grainState.ETag = null;
        return Task.CompletedTask;
    }

    private string PathFor(string stateName, GrainId grainId)
    {
        var name = $"{grainId.Type}_{grainId.Key}_{stateName}";
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return Path.Combine(_root, name + ".json");
    }
}
