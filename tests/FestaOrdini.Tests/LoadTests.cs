using System.Diagnostics;
using FestaOrdini.Grains;
using FestaOrdini.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;
using Orleans.TestingHost;
using Xunit.Abstractions;

namespace FestaOrdini.Tests;

/// <summary>
/// Simula una serata da 400 ordini con il salvataggio vero su file:
/// clienti che ordinano in parallelo, telefoni che controllano la coda, postazioni e pass che lavorano.
/// Eseguire con: dotnet test --filter Category=Load
/// </summary>
[Trait("Category", "Load")]
public sealed class LoadTests(ITestOutputHelper output) : IDisposable
{
    private static readonly string DataDir = Path.Combine(Path.GetTempPath(), "festa-load-" + Guid.NewGuid().ToString("N"));

    private sealed class FileStorageConfigurator : ISiloConfigurator
    {
        public void Configure(ISiloBuilder silo)
        {
            silo.Services.AddKeyedSingleton<IGrainStorage>(GrainNames.Storage, (_, _) => new JsonFileGrainStorage(DataDir));
            silo.Services.AddSingleton<IOrderEvents, OrderEvents>();
        }
    }

    private static readonly OrderLine[][] Baskets =
    [
        [new("panino-salsiccia", "Panino con la salsiccia", "salsiccia", 2, 6m, ["con cipolle"]), new("patatine", "Patatine fritte", "fritti", 2, 4m)],
        [new("panino-pulled-pork", "Panino con pulled pork", "pulled", 1, 8m), new("casagai", "Casagai", "fritti", 1, 5m)],
        [new("panino-salsiccia", "Panino con la salsiccia", "salsiccia", 1, 6m), new("panino-pulled-pork", "Panino con pulled pork", "pulled", 1, 8m, ["senza coleslaw"]), new("patatine", "Patatine fritte", "fritti", 1, 4m)],
        [new("patatine", "Patatine fritte", "fritti", 3, 4m)],
    ];

    [Fact]
    public async Task Four_hundred_orders_in_an_evening()
    {
        const int orders = 400;
        var builder = new TestClusterBuilder { Options = { InitialSilosCount = 1 } };
        builder.AddSiloBuilderConfigurator<FileStorageConfigurator>();
        var cluster = builder.Build();
        await cluster.DeployAsync();
        var grains = cluster.GrainFactory;
        var queue = grains.GetGrain<IQueueGrain>(GrainNames.SingletonKey);

        try
        {
            // 1. 400 clienti ordinano, 25 alla volta (picco all'apertura).
            var placeTimes = new List<double>();
            var numbers = new List<int>();
            var total = Stopwatch.StartNew();
            await Parallel.ForEachAsync(Enumerable.Range(0, orders), new ParallelOptions { MaxDegreeOfParallelism = 25 }, async (i, _) =>
            {
                var sw = Stopwatch.StartNew();
                var number = await grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
                await grains.GetGrain<IOrderGrain>(number).Place(new PlaceOrderRequest($"Cliente {i}", null, Baskets[i % Baskets.Length]));
                // Il telefono del cliente apre la pagina e chiede la posizione in coda.
                await queue.OrdersAhead(number);
                lock (placeTimes) { placeTimes.Add(sw.Elapsed.TotalMilliseconds); numbers.Add(number); }
            });
            var placePhase = total.Elapsed;

            Assert.Equal(orders, numbers.Distinct().Count());
            Assert.Equal(Enumerable.Range(1, orders), numbers.Order());
            Assert.Equal(orders, (await queue.GetActive()).Count);

            // 2. La cucina lavora: ogni postazione segna "fatto", il pass "pronto" e "ritirato".
            //    Intanto 150 telefoni aperti ricontrollano la coda a ogni cambiamento.
            var kitchenTimes = new List<double>();
            var watchers = numbers.Take(150).ToArray();
            var kitchen = Stopwatch.StartNew();
            foreach (var number in numbers.Order())
            {
                var grain = grains.GetGrain<IOrderGrain>(number);
                var sw = Stopwatch.StartNew();
                var order = (await grain.Get())!;
                foreach (var station in order.Stations) await grain.MarkStationDone(station);
                await grain.MarkReady();
                kitchenTimes.Add(sw.Elapsed.TotalMilliseconds);
                await Task.WhenAll(watchers.Select(w => queue.OrdersAhead(w)));
                await grain.MarkPickedUp();
            }
            var kitchenPhase = kitchen.Elapsed;

            Assert.Empty(await queue.GetActive());

            var sizeKb = new DirectoryInfo(DataDir).EnumerateFiles().Sum(f => f.Length) / 1024.0;
            output.WriteLine($"Ordini inviati: {orders} in {placePhase.TotalSeconds:F1} s (25 in parallelo)");
            output.WriteLine($"Tempo per ordine: mediana {Percentile(placeTimes, 50):F0} ms, 95° percentile {Percentile(placeTimes, 95):F0} ms, max {placeTimes.Max():F0} ms");
            output.WriteLine($"Cucina (postazioni + pronto) per ordine: mediana {Percentile(kitchenTimes, 50):F0} ms, 95° percentile {Percentile(kitchenTimes, 95):F0} ms");
            output.WriteLine($"Ciclo completo di 400 ordini in cucina con 150 telefoni collegati: {kitchenPhase.TotalSeconds:F1} s");
            output.WriteLine($"Dati salvati su disco: {sizeKb:F0} KB");

            // Margine ampio: un cliente non deve aspettare più di 2 secondi nemmeno nel momento peggiore.
            Assert.True(Percentile(placeTimes, 95) < 2000);
        }
        finally
        {
            await cluster.StopAllSilosAsync();
            await cluster.DisposeAsync();
        }
    }

    private static double Percentile(List<double> values, int p)
    {
        var sorted = values.Order().ToList();
        return sorted[(int)Math.Ceiling(p / 100.0 * sorted.Count) - 1];
    }

    public void Dispose()
    {
        if (Directory.Exists(DataDir)) Directory.Delete(DataDir, recursive: true);
    }
}
