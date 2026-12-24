// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Net.Http;
using System.Runtime.InteropServices;

namespace HutaoIslandLauncher.Injection;

/// <summary>
/// The account check the application performs whenever the module reports a new UID. The game must
/// be closed when the service rejects the account; an unreachable service decides nothing.
/// </summary>
internal static unsafe class AccountEligibility
{
    private const string DllName = "Snap.Hutao.Remastered.Native.dll";

    private static readonly HttpClient Client = CreateClient();

    /// <returns>The rejection message, or null when the account may continue.</returns>
    /// <exception cref="HttpRequestException">The service could not be reached.</exception>
    public static async Task<string?> GetRejectionAsync(uint uid, CancellationToken token)
    {
        string identifier = ExchangeIdentifier($"{uid}");
        Exception? last = null;
        foreach (string host in (string[])["api.snaphutaorp.org", "api.hutaorp.org"])
        {
            try
            {
                using HttpRequestMessage request = new(HttpMethod.Get, $"https://{host}/mgnt/am-i-banned");
                request.Headers.Add("x-hutao-island-identifier", identifier);
                using HttpResponseMessage response = await Client.SendAsync(request, token).ConfigureAwait(false);
                byte[] body = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
                return ParseRejection(body);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !token.IsCancellationRequested))
            {
                last = ex;
            }
        }

        throw new HttpRequestException("Account verification is unavailable.", last);
    }

    /// <exception cref="JsonException">The body is not a response of the service.</exception>
    public static string? ParseRejection(ReadOnlySpan<byte> body)
    {
        Response? response = JsonSerializer.Deserialize<Response>(body);
        return response?.ReturnCode switch
        {
            null => throw new JsonException("Missing retcode."),
            0 => null,
            int code => $"{response.Message}（{code}）",
        };
    }

    public static string ExchangeIdentifier(string uid)
    {
        nint native = 0;
        nint @private = 0;
        try
        {
            Marshal.ThrowExceptionForHR(HutaoCreateInstance(&native));
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(native, new Guid("4E5D37CF-5F38-4FF2-9059-DF39CA696365"), out @private)); // IHutaoPrivate2

            byte[] identifier = new byte[uid.Length * 2];
            fixed (char* pUid = uid)
            fixed (byte* pIdentifier = identifier)
            {
                // First method after the three IUnknown slots
                delegate* unmanaged[Stdcall]<nint, char*, byte*, int> exchange = (delegate* unmanaged[Stdcall]<nint, char*, byte*, int>)(*(void***)@private)[3];
                Marshal.ThrowExceptionForHR(exchange(@private, pUid, pIdentifier));
            }

            return Convert.ToBase64String(identifier);
        }
        finally
        {
            if (@private is not 0)
            {
                Marshal.Release(@private);
            }

            if (native is not 0)
            {
                Marshal.Release(native);
            }
        }
    }

    private static HttpClient CreateClient()
    {
        HttpClient client = new() { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HutaoIslandLauncher/0.1");
        return client;
    }

    [DllImport(DllName, ExactSpelling = true)]
    private static extern int HutaoCreateInstance(nint* ppv);

    private sealed class Response
    {
        [JsonPropertyName("retcode")]
        public int? ReturnCode { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
