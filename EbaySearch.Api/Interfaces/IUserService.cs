public interface IUserService
{
    Task<bool> SignUpAsync(User user);
    Task<string?> LoginAsync(User user);
}