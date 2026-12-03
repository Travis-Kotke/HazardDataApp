using System.Net.Mail;
using HazardDataApp.Database.Repositories;

namespace HazardDataApp.BusinessLogic.Services;

// Validate inputs and enforce the admin rule before UI opens the app's Shell.
internal sealed class AuthService(IAuthRepository repository) : IAuthService
{
    public Task SignOutAsync() => repository.SignOutAsync();

    public async Task SignInAsync(string email, string password)
    {
        email = email?.Trim() ?? "";
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Enter a valid email address.");
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Enter your password.");

        var isAdmin = await repository.SignInAsync(email, password);
        if (!isAdmin)
        {
            await repository.SignOutAsync();
            throw new UnauthorizedAccessException("This account doesn't have admin access. Sign in with an administrator account.");
        }
    }
}
