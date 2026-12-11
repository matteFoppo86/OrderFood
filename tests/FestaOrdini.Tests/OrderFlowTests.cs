using FestaOrdini.Grains;

namespace FestaOrdini.Tests;

[Collection(ClusterCollection.Name)]
public sealed class OrderFlowTests(ClusterFixture fixture)
{
    private IGrainFactory Grains => fixture.Cluster.GrainFactory;

    private static PlaceOrderRequest Request(string name) => new(name, null,
    [
        new OrderLine("panino-salsiccia", "Panino con la salsiccia", "griglia", 2, 5m, ["con cipolle"]),
        new OrderLine("birra", "Birra media", "bar", 1, 4m),
    ]);

    private async Task<OrderSnapshot> Place(string name)
    {
        var number = await Grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
        return await Grains.GetGrain<IOrderGrain>(number).Place(Request(name));
    }

    [Fact]
    public async Task Orders_get_sequential_numbers_and_queue_positions()
    {
        var queue = Grains.GetGrain<IQueueGrain>(GrainNames.SingletonKey);
        var a = await Place("Anna");
        var b = await Place("Bruno");
        var c = await Place("Carla");

        Assert.Equal(a.Number + 1, b.Number);
        Assert.Equal(b.Number + 1, c.Number);
        Assert.Equal(14m, a.Total);
        Assert.Equal("con cipolle", a.Lines[0].OptionsText);
        Assert.False(a.Lines[1].HasOptions);

        var aheadOfC = await queue.OrdersAhead(c.Number);
        Assert.Equal(await queue.OrdersAhead(a.Number) + 2, aheadOfC);

        // Quando la cucina finisce B, C ha un ordine in meno davanti.
        await Grains.GetGrain<IOrderGrain>(b.Number).MarkReady();
        Assert.Equal(aheadOfC - 1, await queue.OrdersAhead(c.Number));
        Assert.Equal(0, await queue.OrdersAhead(b.Number));

        var readyB = await Grains.GetGrain<IOrderGrain>(b.Number).Get();
        Assert.Equal(OrderStatus.Ready, readyB!.Status);
        Assert.NotNull(readyB.ReadyAt);

        // Ritirato: esce dalla lista degli ordini attivi.
        await Grains.GetGrain<IOrderGrain>(b.Number).MarkPickedUp();
        var active = await queue.GetActive();
        Assert.DoesNotContain(active, o => o.Number == b.Number);
        Assert.Contains(active, o => o.Number == c.Number);
    }

    [Fact]
    public async Task Empty_order_is_rejected()
    {
        var number = await Grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
        var empty = new PlaceOrderRequest("Dario", null, [new OrderLine("acqua", "Acqua", "bar", 0, 1m)]);
        await Assert.ThrowsAsync<ArgumentException>(() => Grains.GetGrain<IOrderGrain>(number).Place(empty));
    }

    [Fact]
    public async Task Same_number_cannot_be_placed_twice()
    {
        var order = await Place("Elena");
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Grains.GetGrain<IOrderGrain>(order.Number).Place(Request("Franco")));
    }
}

[Collection(ClusterCollection.Name)]
public sealed class StationTests(ClusterFixture fixture)
{
    private IGrainFactory Grains => fixture.Cluster.GrainFactory;

    [Fact]
    public async Task Order_is_complete_only_when_every_station_is_done()
    {
        var number = await Grains.GetGrain<IOrderNumberGrain>(GrainNames.SingletonKey).Next();
        var grain = Grains.GetGrain<IOrderGrain>(number);
        var order = await grain.Place(new PlaceOrderRequest("Gianni", null,
        [
            new OrderLine("panino-salsiccia", "Panino con la salsiccia", "salsiccia", 1, 6m),
            new OrderLine("patatine", "Patatine fritte", "fritti", 1, 4m),
            new OrderLine("casagai", "Casagai", "fritti", 2, 5m),
        ]));

        Assert.Equal(["salsiccia", "fritti"], order.Stations);
        Assert.False(order.AllStationsDone);

        order = await grain.MarkStationDone("fritti");
        Assert.True(order.IsStationDone("fritti"));
        Assert.False(order.AllStationsDone);

        // Un secondo "fatto" non duplica la postazione.
        order = await grain.MarkStationDone("fritti");
        Assert.Single(order.DoneStations!);

        // Errore di tocco: si torna indietro.
        order = await grain.MarkStationNotDone("fritti");
        Assert.False(order.IsStationDone("fritti"));

        await grain.MarkStationDone("fritti");
        order = await grain.MarkStationDone("salsiccia");
        Assert.True(order.AllStationsDone);
        Assert.Equal(OrderStatus.InQueue, order.Status);

        order = await grain.MarkReady();
        Assert.Equal(OrderStatus.Ready, order.Status);
        order = await grain.Reopen();
        Assert.Equal(OrderStatus.InQueue, order.Status);
        Assert.Null(order.ReadyAt);

        await Assert.ThrowsAsync<ArgumentException>(() => grain.MarkStationDone("pulled"));
    }
}
