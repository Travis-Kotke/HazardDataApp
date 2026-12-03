using Supabase.Gotrue.Exceptions;
using System.Text.Json;

namespace HazardDataApp.Database.Repositories;

// Auth and report queries share the same initialized Supabase client/session.
internal sealed class AuthRepository(SupabaseConnection connection) : IAuthRepository
{
    public async Task<bool> SignInAsync(string email, string password)
    {
        var client = await connection.GetClientAsync();
        try
        {
            var session = await client.Auth.SignIn(email, password);
            if (session?.User is null || string.IsNullOrEmpty(session.AccessToken))
                throw new UnauthorizedAccessException("Sign-in didn't complete. Please try again.");

            // app_metadata is managed by the server; never trust user_metadata for admin access.
            return HasAdminClaim(session.User);
        }
        catch (GotrueException)
        {
            throw new UnauthorizedAccessException(
                "Couldn't sign in. Check your email and password and make sure your account is confirmed.");
        }
    }

    internal static bool HasAdminClaim(Supabase.Gotrue.User user) =>
        user.AppMetadata is { } metadata
        && metadata.TryGetValue("is_admin", out var isAdmin)
        && (isAdmin is true || isAdmin is JsonElement { ValueKind: JsonValueKind.True });

    public async Task SignOutAsync()
    {
        var client = await connection.GetClientAsync();
        // Clear this app's session without signing the admin out of the student app.
        await client.Auth.SignOut(Supabase.Gotrue.Constants.SignOutScope.Local);
    }
}
