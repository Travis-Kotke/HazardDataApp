namespace HazardDataApp.Database.Repositories;

public interface IAuthRepository
{
    // Returns the server-provided admin claim for the newly signed-in account.
    Task<bool> SignInAsync(string email, string password);
    Task SignOutAsync();
}
