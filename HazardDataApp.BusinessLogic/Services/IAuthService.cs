namespace HazardDataApp.BusinessLogic.Services;

public interface IAuthService
{
    Task SignInAsync(string email, string password);
    Task SignOutAsync();
}
