using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using Xunit;

namespace JewelryStore.Tests.Auth;

internal static class AuthHttp
{
    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string username,
        string password = AuthWebFactory.TestPassword, string? returnUrl = null)
    {
        var fields = new Dictionary<string, string> { ["Username"] = username, ["Password"] = password };
        if (returnUrl is not null) fields["ReturnUrl"] = returnUrl;
        return await PostFormAsync(client, "/Account/Login", fields, "/Account/Login");
    }

    public static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string path,
        IReadOnlyDictionary<string, string> fields, string tokenPage)
    {
        var page = await client.GetAsync(tokenPage);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        var tokenInput = Regex.Matches(html, @"<input\b[^>]*>", RegexOptions.IgnoreCase)
            .Cast<Match>().Select(m => m.Value)
            .FirstOrDefault(input => Attribute(input, "name") == "__RequestVerificationToken");
        Assert.False(string.IsNullOrEmpty(tokenInput), "The form must include its antiforgery token.");
        var token = Attribute(tokenInput!, "value");
        Assert.False(string.IsNullOrEmpty(token));
        var form = fields.ToDictionary(item => item.Key, item => item.Value);
        form["__RequestVerificationToken"] = token!;
        return await client.PostAsync(path, new FormUrlEncodedContent(form));
    }

    public static async Task<string> ApiTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/Account/Antiforgery");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString();
        Assert.False(string.IsNullOrEmpty(token));
        return token!;
    }

    public static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string path, object? body, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    public static void AssertRedirect(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    public static void AssertHomeRedirect(HttpResponseMessage response)
    {
        AssertRedirect(response);
        var location = response.Headers.Location!.OriginalString;
        Assert.True(location is "/Account" or "/Account/Index", $"Expected account landing route, got {location}.");
    }

    public static async Task AssertUnauthenticatedAsync(HttpClient client)
    {
        var api = await client.GetAsync("/api/v1/purchases");
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        Assert.Null(api.Headers.Location);
    }

    public static async Task<string> FormErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
        var summaryMessages = Regex.Matches(html,
                @"<div\b[^>]*\bclass\s*=\s*[""'][^""']*\bvalidation-summary-errors\b[^""']*[""'][^>]*>(?<errors>.*?)</div>", options)
            .Cast<Match>()
            .SelectMany(summary => Regex.Matches(summary.Groups["errors"].Value,
                @"<li\b[^>]*>(?<text>.*?)</li>", options).Cast<Match>())
            .Select(message => message.Groups["text"].Value);
        var fieldMessages = Regex.Matches(html,
                @"<(?<tag>span|div)\b[^>]*\bclass\s*=\s*[""'][^""']*\bfield-validation-error\b[^""']*[""'][^>]*>(?<text>.*?)</\k<tag>>", options)
            .Cast<Match>().Select(message => message.Groups["text"].Value);
        var messages = summaryMessages.Concat(fieldMessages)
            .Select(message => WebUtility.HtmlDecode(Regex.Replace(message, "<[^>]+>", "")).Trim())
            .Where(message => message.Length > 0)
            .Distinct(StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(messages);
        return string.Join("\n", messages);
    }

    public static async Task AssertPasswordsNotEchoedAsync(HttpResponseMessage response, params string[] passwords)
    {
        var html = await response.Content.ReadAsStringAsync();
        var decodedHtml = WebUtility.HtmlDecode(html);
        foreach (var password in passwords) Assert.DoesNotContain(password, decodedHtml);
        var passwordInputs = Regex.Matches(html, @"<input\b[^>]*>", RegexOptions.IgnoreCase)
            .Cast<Match>().Select(input => input.Value)
            .Where(input => string.Equals(Attribute(input, "type"), "password", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.NotEmpty(passwordInputs);
        Assert.All(passwordInputs, input => Assert.True(string.IsNullOrEmpty(Attribute(input, "value")),
            "Rejected forms must render empty password inputs."));
    }

    private static string? Attribute(string html, string name)
    {
        var match = Regex.Match(html, $@"\b{name}\s*=\s*[""'](?<value>[^""']*)[""']", RegexOptions.IgnoreCase);
        return match.Success ? WebUtility.HtmlDecode(match.Groups["value"].Value) : null;
    }
}
