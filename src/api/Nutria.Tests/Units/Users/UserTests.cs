using Nutria.Application.Users;
using Nutria.Application.Users.Builders;
using Nutria.Application.Users.Events;
using Nutria.Application.Users.Exceptions;

namespace Nutria.Tests.Units.Users;

public class UserTests
{
    private static readonly Guid UserId = Guid.Parse("8f0f6a4e-2f5b-4a59-9d0c-6c1b8f0d7a11");
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Starts_without_consent()
    {
        var user = CreateUser();

        Assert.False(user.HasCurrentConsent());
    }

    [Fact]
    public void Records_the_accepted_consent()
    {
        var user = CreateUser();

        user.AcceptConsent(Consent.CurrentTextVersion, Now);

        Assert.True(user.HasCurrentConsent());
        Assert.Equal([new Consent(Consent.CurrentTextVersion, Now)], user.Consents);
        Assert.Equal([new ConsentAccepted(UserId, Consent.CurrentTextVersion, Now)], user.GetEvents());
    }

    [Fact]
    public void Keeps_the_first_acceptance_of_the_same_text()
    {
        var user = CreateUser();
        user.AcceptConsent(Consent.CurrentTextVersion, Now);

        user.AcceptConsent(Consent.CurrentTextVersion, Now.AddDays(1));

        Assert.Equal([new Consent(Consent.CurrentTextVersion, Now)], user.Consents);
    }

    [Fact]
    public void Rejects_consent_to_an_outdated_text()
    {
        var user = CreateUser();

        var exception = Record.Exception(() => user.AcceptConsent("0", Now));

        Assert.IsType<UserException>(exception);
        Assert.False(user.HasCurrentConsent());
    }

    [Theory]
    [InlineData("", "ana@example.com")]
    [InlineData("Ana", " ")]
    public void Requires_name_and_email(string name, string email)
    {
        var exception = Record.Exception(() => CreateUser(name, email));

        Assert.IsType<UserException>(exception);
    }

    private static User CreateUser(string name = "Ana", string email = "ana@example.com") =>
        new(UserBuilder.Create().SetUserId(UserId).SetName(name).SetEmail(email).SetTimestamp(Now));


    [Fact]
    public void Loses_consent_when_it_is_revoked()
    {
        var user = CreateUser();
        user.AcceptConsent(Consent.CurrentTextVersion, Now);

        user.RevokeConsent(Now.AddDays(1));

        Assert.False(user.HasCurrentConsent());
        Assert.Equal([new Consent(Consent.CurrentTextVersion, Now, RevokedAt: Now.AddDays(1))], user.Consents);
        Assert.Contains(new ConsentRevoked(UserId, Consent.CurrentTextVersion, Now.AddDays(1)), user.GetEvents());
    }

    [Fact]
    public void Can_consent_again_after_revoking()
    {
        var user = CreateUser();
        user.AcceptConsent(Consent.CurrentTextVersion, Now);
        user.RevokeConsent(Now.AddDays(1));

        user.AcceptConsent(Consent.CurrentTextVersion, Now.AddDays(2));

        Assert.True(user.HasCurrentConsent());
        Assert.Equal(
            [
                new Consent(Consent.CurrentTextVersion, Now, RevokedAt: Now.AddDays(1)),
                new Consent(Consent.CurrentTextVersion, Now.AddDays(2))
            ],
            user.Consents);
    }

    [Fact]
    public void Ignores_a_revocation_without_consent()
    {
        var user = CreateUser();

        user.RevokeConsent(Now);

        Assert.Empty(user.Consents);
        Assert.Empty(user.GetEvents());
    }
}
