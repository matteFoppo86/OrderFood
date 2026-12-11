using FestaOrdini.Grains;
using FestaOrdini.Web.Components;
using FestaOrdini.Web.Services;
using FestaOrdini.Web.Services.WhatsApp;
using Orleans.Storage;

var builder = WebApplication.CreateBuilder(args);

// Orleans gira nello stesso processo dell'app web: un solo programma da avviare sul PC.
builder.UseOrleans(silo =>
{
    silo.UseLocalhostClustering();
    var dataPath = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["Data:Path"] ?? "dati");
    silo.Services.AddKeyedSingleton<IGrainStorage>(GrainNames.Storage, (_, _) => new JsonFileGrainStorage(dataPath));
});

builder.Services.AddSingleton<IOrderEvents, OrderEvents>();
builder.Services.AddSingleton<MenuService>();
builder.Services.AddSingleton<PublicAddress>();
builder.Services.AddScoped<OrderingService>();

// Avviso WhatsApp "ordine pronto" (facoltativo, vedi docs/whatsapp.md).
builder.Services.Configure<WhatsAppOptions>(builder.Configuration.GetSection(WhatsAppOptions.Section));
builder.Services.AddHttpClient<WhatsAppSender>(c => c.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddHostedService<WhatsAppNotifier>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// Niente HTTPS: l'app gira su una rete Wi-Fi locale e un certificato non valido
// farebbe comparire avvisi di sicurezza sui telefoni dei clienti.

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
