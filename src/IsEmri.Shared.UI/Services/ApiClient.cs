using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace IsEmri.Shared.UI.Services;

public class ApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public string? Token { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Role { get; private set; }
    public string? FullName { get; private set; }

    public ApiClient(HttpClient http) => _http = http;

    public void SetAuth(string token, Guid userId, string role, string? fullName)
    {
        Token = token;
        UserId = userId;
        Role = role;
        FullName = fullName;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public void ClearAuth()
    {
        Token = null;
        UserId = null;
        Role = null;
        FullName = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<T?> GetAsync<T>(string url)
    {
        var res = await _http.GetAsync(url);
        await EnsureSuccessAsync(res);
        var text = await res.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(text, JsonOptions);
    }

    public async Task<T?> PostAsync<T>(string url, object? body = null)
    {
        var res = await SendPostAsync(url, body);
        await EnsureSuccessAsync(res);
        var text = await res.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(text, JsonOptions);
    }

    public async Task PostAsync(string url, object? body = null)
    {
        var res = await SendPostAsync(url, body);
        await EnsureSuccessAsync(res);
    }

    private Task<HttpResponseMessage> SendPostAsync(string url, object? body)
    {
        if (body is string s)
        {
            return _http.PostAsync(url, new StringContent(JsonSerializer.Serialize(s), Encoding.UTF8, "application/json"));
        }

        return _http.PostAsJsonAsync(url, body ?? new { }, JsonOptions);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode)
        {
            return;
        }

        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("Oturum gerekli. Lütfen tekrar giriş yapın.");
        }

        var body = await res.Content.ReadAsStringAsync();
        throw new HttpRequestException(string.IsNullOrWhiteSpace(body)
            ? $"HTTP {(int)res.StatusCode}"
            : body);
    }
}
