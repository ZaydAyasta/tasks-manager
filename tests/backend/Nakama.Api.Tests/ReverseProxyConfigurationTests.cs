using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nakama.Api.BuildingBlocks.Configuration;
using Xunit;

namespace Nakama.Api.Tests;

public sealed class ReverseProxyConfigurationTests
{
    [Fact]
    public void Forwarding_is_disabled_by_default() => Assert.Null(OptionsFor());

    [Fact]
    public void Trusted_mode_requires_explicit_non_wildcard_proxy_networks()
    {
        Assert.Throws<InvalidOperationException>(() => OptionsFor(("ReverseProxy:Mode", "Trusted")));
        Assert.Throws<InvalidOperationException>(() => OptionsFor(("ReverseProxy:Mode", "Trusted"), ("ReverseProxy:KnownNetworks:0", "0.0.0.0/0")));
        Assert.Throws<InvalidOperationException>(() => OptionsFor(("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")));
    }

    [Fact]
    public async Task Trusted_proxy_rewrites_client_ip_but_untrusted_peer_cannot_spoof_it()
    {
        var options = OptionsFor(("ReverseProxy:Mode", "Trusted"), ("ReverseProxy:KnownProxies:0", "192.0.2.10"))!;
        Assert.Equal(IPAddress.Parse("198.51.100.1"), await ForwardAsync(options, "192.0.2.10", "X-Forwarded-For", "198.51.100.1"));
        Assert.Equal(IPAddress.Parse("192.0.2.11"), await ForwardAsync(options, "192.0.2.11", "X-Forwarded-For", "198.51.100.1"));
    }

    [Fact]
    public async Task Explicit_railway_mode_reads_real_ip_and_ignores_unrelated_forwarded_for()
    {
        var options = OptionsFor(("ReverseProxy:Mode", "Railway"))!;
        Assert.Equal(IPAddress.Parse("198.51.100.1"), await ForwardAsync(options, "192.0.2.10", "X-Real-IP", "198.51.100.1"));
        Assert.Equal(IPAddress.Parse("192.0.2.10"), await ForwardAsync(options, "192.0.2.10", "X-Forwarded-For", "198.51.100.1"));
    }

    private static ForwardedHeadersOptions? OptionsFor(params (string Key, string Value)[] settings) =>
        ReverseProxyConfiguration.CreateOptions(new ConfigurationBuilder().AddInMemoryCollection(
            settings.ToDictionary(item => item.Key, item => (string?)item.Value)).Build());

    private static async Task<IPAddress?> ForwardAsync(ForwardedHeadersOptions options, string peer, string header, string value)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
        context.Request.Headers[header] = value;
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options));
        await middleware.Invoke(context);
        return context.Connection.RemoteIpAddress;
    }
}
