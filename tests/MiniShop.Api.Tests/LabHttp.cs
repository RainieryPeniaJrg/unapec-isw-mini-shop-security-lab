using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using MiniShop.Api.Models;
using Xunit;

namespace MiniShop.Api.Tests;

internal static class LabHttp
{
    public static Task<HttpResponseMessage> SignIn(
        HttpClient client, string username, string password, string? totp) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password, totp));

    public static async Task<SessionResponse> Bearer(
        HttpClient client, LabFactory factory, string username = "cliente-a", string password = "LabClienteA2026!")
    {
        var totp = await factory.Enroll(username);
        using var response = await SignIn(client, username, password, totp.ComputeTotp(factory.Clock.GetUtcNow().UtcDateTime));
        var session = await ReadSession(response);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return session;
    }

    public static async Task<SessionResponse> ReadSession(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SessionResponse>())!;
    }

    public static async Task<HttpResponseMessage> Cookie(HttpClient client, string username, string password, string totp)
    {
        var page = await client.GetStringAsync("/Account/Login");
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success);
        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username, ["Password"] = password, ["Totp"] = totp,
            ["__RequestVerificationToken"] = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value)
        }));
    }
}
