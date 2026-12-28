using Nutria.Application.Commons.Builders;

namespace Nutria.Application.Users.Builders;

public class UserBuilder : EntityBuilder
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    public static UserBuilder Create() => new();

    public UserBuilder SetUserId(Guid userId)
    {
        Id = userId;
        UserId = userId;
        return this;
    }

    public UserBuilder SetName(string name)
    {
        Name = name;
        return this;
    }

    public UserBuilder SetEmail(string email)
    {
        Email = email;
        return this;
    }

    public UserBuilder SetTimestamp(DateTimeOffset timestamp)
    {
        Timestamp = timestamp;
        return this;
    }
}
