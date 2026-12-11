using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace FestaOrdini.Web.Services;

/// <summary>L'indirizzo che i telefoni dei clienti usano per raggiungere il PC (va nel QR code).</summary>
public sealed class PublicAddress(IConfiguration config, IServer server)
{
    public string Resolve(Uri current)
    {
        var configured = config["PublicUrl"];
        if (!string.IsNullOrWhiteSpace(configured)) return configured.TrimEnd('/') + "/";

        // Su GitHub Codespaces l'app è raggiungibile da un indirizzo pubblico dedicato,
        // che contiene la porta locale su cui ascolta l'app (non quella vista dal browser).
        var codespace = Environment.GetEnvironmentVariable("CODESPACE_NAME");
        var domain = Environment.GetEnvironmentVariable("GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN");
        if (!string.IsNullOrEmpty(codespace) && !string.IsNullOrEmpty(domain))
            return $"https://{codespace}-{LocalPort(current)}.{domain}/";

        if (!current.IsLoopback) return $"{current.Scheme}://{current.Authority}/";

        // Aperto da localhost: proviamo a indovinare l'IP del PC nella rete Wi-Fi.
        var ip = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
        return ip is null ? current.GetLeftPart(UriPartial.Authority) + "/" : $"{current.Scheme}://{ip}:{current.Port}/";
    }

    /// <summary>La porta su cui l'app ascolta davvero (es. 5000).</summary>
    private int LocalPort(Uri current)
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        foreach (var address in addresses)
        {
            var normalized = address.Replace("://*", "://localhost").Replace("://+", "://localhost").Replace("://0.0.0.0", "://localhost");
            if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri)) return uri.Port;
        }
        return current.Port;
    }
}
