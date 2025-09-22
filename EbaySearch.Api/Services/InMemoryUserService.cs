using System.Collections.Concurrent;

public class InMemoryUserService : IUserService
{
    // In-memory storage for users: Username -> (Password, Token)
    private readonly ConcurrentDictionary<string, (string Password, string Token)> _users = new();

    public Task<bool> SignUpAsync(User user)
    {
        if (!_users.TryAdd(user.Username, (user.Password, Guid.NewGuid().ToString())))
            return Task.FromResult(false);
        return Task.FromResult(true);
    }

    public Task<string?> LoginAsync(User user)
    {
        if (_users.TryGetValue(user.Username, out var data) && data.Password == user.Password)
            return Task.FromResult<string?>(data.Token);
        return Task.FromResult<string?>(null);
    }
}

