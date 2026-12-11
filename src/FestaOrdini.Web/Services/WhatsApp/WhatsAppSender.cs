using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace FestaOrdini.Web.Services.WhatsApp;

/// <summary>Invia il messaggio "ordine pronto" tramite WhatsApp Cloud API usando un modello approvato.</summary>
public sealed class WhatsAppSender(HttpClient http, IOptions<WhatsAppOptions> options, ILogger<WhatsAppSender> logger)
{
    private WhatsAppOptions Options => options.Value;

    public async Task SendOrderReadyAsync(string phone, string customerName, int orderNumber, CancellationToken ct)
    {
        var payload = BuildPayload(phone, customerName, orderNumber);

        if (Options.DryRun)
        {
            logger.LogInformation("[WhatsApp prova] a {Phone}: ordine {Number} pronto per {Name}", phone, orderNumber, customerName);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://graph.facebook.com/{Options.ApiVersion}/{Options.PhoneNumberId}/messages")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Authorization = new("Bearer", Options.AccessToken);

        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new WhatsAppException((int)response.StatusCode, body);
        }
    }

    public TemplateMessage BuildPayload(string phone, string customerName, int orderNumber) => new(
        To: phone,
        Template: new Template(
            Options.TemplateName,
            new Language(Options.LanguageCode),
            [new Component("body", [new Parameter("text", customerName), new Parameter("text", orderNumber.ToString())])]));

    public sealed record TemplateMessage(
        [property: JsonPropertyName("to")] string To,
        [property: JsonPropertyName("template")] Template Template)
    {
        [JsonPropertyName("messaging_product")] public string MessagingProduct => "whatsapp";
        [JsonPropertyName("recipient_type")] public string RecipientType => "individual";
        [JsonPropertyName("type")] public string Type => "template";
    }

    public sealed record Template(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("language")] Language Language,
        [property: JsonPropertyName("components")] IReadOnlyList<Component> Components);

    public sealed record Language([property: JsonPropertyName("code")] string Code);

    public sealed record Component(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("parameters")] IReadOnlyList<Parameter> Parameters);

    public sealed record Parameter(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("text")] string Text);
}

public sealed class WhatsAppException(int status, string body)
    : Exception($"WhatsApp ha risposto {status}: {body}")
{
    public int Status { get; } = status;

    /// <summary>Errori 4xx (numero non valido, modello non approvato…) non migliorano riprovando.</summary>
    public bool IsPermanent => Status is >= 400 and < 500 and not 429;
}
