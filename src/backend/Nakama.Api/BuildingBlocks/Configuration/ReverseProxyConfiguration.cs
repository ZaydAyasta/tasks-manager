using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Nakama.Api.BuildingBlocks.Configuration;

internal static class ReverseProxyConfiguration
{
    public static ForwardedHeadersOptions? CreateOptions(IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("ASPNETCORE_FORWARDEDHEADERS_ENABLED") || configuration.GetValue<bool>("FORWARDEDHEADERS_ENABLED"))
            throw new InvalidOperationException("Configure ReverseProxy explicitly instead of enabling unrestricted forwarded headers.");

        var mode = configuration["ReverseProxy:Mode"]?.Trim() ?? "None";
        if (mode.Equals("None", StringComparison.OrdinalIgnoreCase)) return null;

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        if (mode.Equals("Railway", StringComparison.OrdinalIgnoreCase))
        {
            // The Railway HTTP edge sets X-Real-IP. Opt in only for an isolated, trusted
            // Railway environment without a public TCP path to the API listener.
            options.ForwardedForHeaderName = "X-Real-IP";
            return options;
        }

        if (!mode.Equals("Trusted", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("ReverseProxy:Mode must be None, Trusted, or Railway.");

        foreach (var value in configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
        {
            if (!IPAddress.TryParse(value, out var address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
                throw new InvalidOperationException("ReverseProxy:KnownProxies must contain specific IP addresses.");
            options.KnownProxies.Add(address);
        }

        foreach (var value in configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
        {
            if (!System.Net.IPNetwork.TryParse(value, out var network) || network.PrefixLength == 0)
                throw new InvalidOperationException("ReverseProxy:KnownNetworks must contain specific CIDR networks.");
            options.KnownIPNetworks.Add(network);
        }

        if (options.KnownProxies.Count == 0 && options.KnownIPNetworks.Count == 0)
            throw new InvalidOperationException("ReverseProxy:Mode=Trusted requires a known proxy IP or network.");

        return options;
    }
}
