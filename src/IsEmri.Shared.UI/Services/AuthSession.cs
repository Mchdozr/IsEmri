using System.Text.Json;
using Microsoft.JSInterop;

namespace IsEmri.Shared.UI.Services;

public class AuthSession
{
    private const string StorageKey = "isemri.auth";
    private readonly IJSRuntime _js;
    private readonly ApiClient _api;
    private bool _restored;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AuthSession(IJSRuntime js, ApiClient api)
    {
        _js = js;
        _api = api;
    }

    public async Task PersistAsync(string token, Guid userId, string role, string? fullName)
    {
        _api.SetAuth(token, userId, role, fullName);
        var payload = JsonSerializer.Serialize(new AuthPayload(token, userId, role, fullName));
        await _js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, payload);
        _restored = true;
    }

    public async Task<bool> EnsureAsync()
    {
        if (_api.Token is not null)
        {
            return true;
        }

        if (_restored)
        {
            return false;
        }

        _restored = true;
        try
        {
            var json = await _js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var payload = JsonSerializer.Deserialize<AuthPayload>(json, JsonOptions);
            if (payload is null || string.IsNullOrWhiteSpace(payload.Token))
            {
                return false;
            }

            _api.SetAuth(payload.Token, payload.UserId, payload.Role, payload.FullName);
            return true;
        }
        catch (InvalidOperationException)
        {
            // prerender / JS henüz yok
            return false;
        }
    }

    public async Task ClearAsync()
    {
        _api.ClearAuth();
        try
        {
            await _js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);
        }
        catch (InvalidOperationException)
        {
            // ignore
        }
    }

    private sealed record AuthPayload(string Token, Guid UserId, string Role, string? FullName);
}
