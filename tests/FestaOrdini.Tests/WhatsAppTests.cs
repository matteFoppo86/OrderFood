using System.Net;
using System.Text.Json;
using FestaOrdini.Grains;
using FestaOrdini.Web.Services.WhatsApp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FestaOrdini.Tests;

public sealed class WhatsAppTests
{
    [Theory]
    [InlineData("333 123 4567", "393331234567")]
    [InlineData("+39 333 1234567", "393331234567")]
    [InlineData("0039 3331234567", "393331234567")]
    [InlineData("393331234567", "393331234567")]
    [InlineData("391 1234567", "393911234567")]
    [InlineData("+41 79 123 45 67", "41791234567")]
    [InlineData("123", null)]
    [InlineData("", null)]
    public void Phone_numbers_are_normalized(string input, string? expected) =>
        Assert.Equal(expected, PhoneNumber.Normalize(input, "39"));

    private sealed class FakeHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];
        public TaskCompletionSource Called { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls.Add((request, await request.Content!.ReadAsStringAsync(ct)));
            Called.TrySetResult();
            return new HttpResponseMessage(status) { Content = new StringContent("{}") };
        }
    }

    private static WhatsAppOptions Options() => new()
    {
        Enabled = true,
        PhoneNumberId = "12345",
        AccessToken = "token-di-prova",
        TemplateName = "ordine_pronto",
    };

    private static OrderSnapshot Order(int number, OrderStatus status, string? phone) =>
        new(number, "Mario", null, [new OrderLine("patatine", "Patatine", "fritti", 1, 4m)], status, DateTimeOffset.Now, null, Phone: phone);

    [Fact]
    public async Task Sends_template_when_order_with_phone_becomes_ready_only_once()
    {
        var handler = new FakeHandler(HttpStatusCode.OK);
        var options = Microsoft.Extensions.Options.Options.Create(Options());
        var sender = new WhatsAppSender(new HttpClient(handler), options, NullLogger<WhatsAppSender>.Instance);
        var events = new OrderEvents();
        var notifier = new WhatsAppNotifier(events, sender, options, NullLogger<WhatsAppNotifier>.Instance);

        await notifier.StartAsync(CancellationToken.None);
        await Task.Delay(100);

        events.Publish(Order(7, OrderStatus.InQueue, "393331234567")); // non ancora pronto
        events.Publish(Order(8, OrderStatus.Ready, null));             // senza telefono
        events.Publish(Order(7, OrderStatus.Ready, "393331234567"));
        events.Publish(Order(7, OrderStatus.Ready, "393331234567"));   // ripubblicato: niente doppione

        await handler.Called.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(300);
        await notifier.StopAsync(CancellationToken.None);

        var (request, body) = Assert.Single(handler.Calls);
        Assert.Equal("https://graph.facebook.com/v26.0/12345/messages", request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal("token-di-prova", request.Headers.Authorization.Parameter);

        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        Assert.Equal("whatsapp", root.GetProperty("messaging_product").GetString());
        Assert.Equal("393331234567", root.GetProperty("to").GetString());
        Assert.Equal("template", root.GetProperty("type").GetString());
        var template = root.GetProperty("template");
        Assert.Equal("ordine_pronto", template.GetProperty("name").GetString());
        Assert.Equal("it", template.GetProperty("language").GetProperty("code").GetString());
        var parameters = template.GetProperty("components")[0].GetProperty("parameters");
        Assert.Equal("Mario", parameters[0].GetProperty("text").GetString());
        Assert.Equal("7", parameters[1].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Permanent_errors_are_not_retried()
    {
        var handler = new FakeHandler(HttpStatusCode.BadRequest);
        var options = Microsoft.Extensions.Options.Options.Create(Options());
        var sender = new WhatsAppSender(new HttpClient(handler), options, NullLogger<WhatsAppSender>.Instance);
        var events = new OrderEvents();
        var notifier = new WhatsAppNotifier(events, sender, options, NullLogger<WhatsAppNotifier>.Instance);

        await notifier.StartAsync(CancellationToken.None);
        await Task.Delay(100);
        events.Publish(Order(9, OrderStatus.Ready, "393331234567"));
        await handler.Called.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(500);
        await notifier.StopAsync(CancellationToken.None);

        Assert.Single(handler.Calls);
    }
}
