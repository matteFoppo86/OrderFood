namespace FestaOrdini.Web.Services.WhatsApp;

/// <summary>Impostazioni WhatsApp Cloud API (sezione "WhatsApp" di appsettings.json).</summary>
public sealed class WhatsAppOptions
{
    public const string Section = "WhatsApp";

    /// <summary>Se false il campo telefono non compare e non viene inviato nulla.</summary>
    public bool Enabled { get; set; }

    /// <summary>Se true i messaggi vengono solo scritti nel log, senza chiamare Meta. Utile per le prove.</summary>
    public bool DryRun { get; set; }

    public string ApiVersion { get; set; } = "v26.0";

    /// <summary>"Phone number ID" del numero WhatsApp Business (dalla console Meta for Developers).</summary>
    public string PhoneNumberId { get; set; } = "";

    /// <summary>Token di accesso permanente (System User). Non scriverlo in appsettings.json: usa la variabile d'ambiente WhatsApp__AccessToken.</summary>
    public string AccessToken { get; set; } = "";

    /// <summary>Nome del modello approvato da Meta, con due variabili: {{1}} nome, {{2}} numero ordine.</summary>
    public string TemplateName { get; set; } = "ordine_pronto";

    public string LanguageCode { get; set; } = "it";

    /// <summary>Prefisso aggiunto ai numeri scritti senza prefisso internazionale.</summary>
    public string DefaultCountryCode { get; set; } = "39";

    public bool IsConfigured => DryRun || (!string.IsNullOrWhiteSpace(PhoneNumberId) && !string.IsNullOrWhiteSpace(AccessToken));
}
