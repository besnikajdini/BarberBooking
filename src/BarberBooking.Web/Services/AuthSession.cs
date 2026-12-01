using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace BarberBooking.Web.Services;

public record SessionData(string Token, string ShopName, string ShopSlug, DateTimeOffset ExpiresAt);

/// <summary>Tiene il token del barbiere, salvato cifrato nel browser (ProtectedLocalStorage).</summary>
public class AuthSession(ProtectedLocalStorage storage)
{
    private const string StorageKey = "bb_session";
    private bool restored;

    public SessionData? Current { get; private set; }
    public bool IsLoggedIn => Current is not null && Current.ExpiresAt > DateTimeOffset.UtcNow;

    public async Task RestoreAsync()
    {
        if (restored) return;
        restored = true;

        try
        {
            var result = await storage.GetAsync<SessionData>(StorageKey);
            Current = result.Success ? result.Value : null;
        }
        catch
        {
            Current = null; // dati vecchi o non leggibili: si rifà il login
        }

        if (Current is not null && !IsLoggedIn)
            await LogoutAsync();
    }

    public async Task LoginAsync(SessionData data)
    {
        Current = data;
        await storage.SetAsync(StorageKey, data);
    }

    public async Task LogoutAsync()
    {
        Current = null;
        await storage.DeleteAsync(StorageKey);
    }
}
