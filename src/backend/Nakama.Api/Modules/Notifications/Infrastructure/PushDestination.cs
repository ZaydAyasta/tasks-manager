using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace Nakama.Api.Modules.Notifications.Infrastructure;

internal static class PushDestination
{
    public static Uri? Parse(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 2048 ||
            value.Any(ch => ch <= ' ' || ch >= '\u007f' || ch == '\\') ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort ||
            uri.HostNameType != UriHostNameType.Dns || uri.UserInfo.Length > 0 || uri.Fragment.Length > 0 ||
            !AllowedHost(uri.IdnHost) || uri.AbsoluteUri.Length > 2048)
            return null;

        return uri.IdnHost switch
        {
            "fcm.googleapis.com" when !uri.AbsolutePath.StartsWith("/fcm/send/", StringComparison.Ordinal) => null,
            "updates.push.services.mozilla.com" when !uri.AbsolutePath.StartsWith("/wpush/", StringComparison.Ordinal) => null,
            _ when uri.PathAndQuery.Length <= 1 => null,
            _ => uri
        };
    }

    private static bool AllowedHost(string host) =>
        host is "fcm.googleapis.com" or "updates.push.services.mozilla.com" ||
        host.EndsWith(".notify.windows.com", StringComparison.Ordinal) ||
        host.EndsWith(".push.apple.com", StringComparison.Ordinal);

    public static bool IsBase64Key(string? value, int size)
    {
        if (value?.Length != (size * 8 + 5) / 6 || value.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('-' or '_')))
            return false;
        var bytes = WebEncoders.Base64UrlDecode(value);
        return bytes.Length == size && WebEncoders.Base64UrlEncode(bytes) == value;
    }

    public static bool IsPublicKey(string? value)
    {
        if (!IsBase64Key(value, 65)) return false;
        var bytes = WebEncoders.Base64UrlDecode(value!);
        if (bytes[0] != 4) return false;
        try
        {
            using var key = ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = bytes[1..33], Y = bytes[33..] }
            });
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        MaxResponseDrainSize = 0,
        ConnectTimeout = TimeSpan.FromSeconds(4),
        ConnectCallback = ConnectAsync
    };

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var endpoint = context.DnsEndPoint;
        if (endpoint.Port != 443 || !AllowedHost(endpoint.Host))
            throw new HttpRequestException("Unexpected push service.");

        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, ct);
        if (addresses.Length == 0 || addresses.Any(address => !IsPublicAddress(address)))
            throw new HttpRequestException("The push service did not resolve to public addresses.");

        // Connect to the addresses already checked while preserving the HTTP client's TLS host validation.
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            // Current global unicast, excluding special assignments and deprecated 6to4.
            return (bytes[0] & 0xe0) == 0x20 &&
                !(bytes[0] == 0x20 && bytes[1] is 0x01 or 0x02) &&
                !(bytes[0] == 0x3f && (bytes[1] & 0xf0) == 0xf0);
        }
        return bytes[0] is > 0 and < 224 and not (10 or 127) &&
            !(bytes[0] == 100 && bytes[1] is >= 64 and <= 127) &&
            !(bytes[0] == 169 && bytes[1] == 254) &&
            !(bytes[0] == 172 && bytes[1] is >= 16 and <= 31) &&
            !(bytes[0] == 192 && bytes[1] is 0 or 168) &&
            !(bytes[0] == 192 && bytes[1] == 88 && bytes[2] == 99) &&
            !(bytes[0] == 198 && (bytes[1] is 18 or 19 || bytes[1] == 51 && bytes[2] == 100)) &&
            !(bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113);
    }
}
