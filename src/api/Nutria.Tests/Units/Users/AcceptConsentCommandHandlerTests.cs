using Nutria.Application.Users;
using Nutria.Application.Users.AcceptConsent;
using Nutria.Application.Users.Events;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Users;

public class AcceptConsentCommandHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("8f0f6a4e-2f5b-4a59-9d0c-6c1b8f0d7a11");
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly AcceptConsentCommand Command =
        new(Consent.CurrentTextVersion, "Ana", "ana@example.com", UserId);

    private readonly RecordingSender _sender = new();
    private readonly InMemoryUserRepository _users = new();

    [Fact]
    public async Task Creates_the_user_on_the_first_consent()
    {
        var output = await HandleAsync(Command, Now);

        var user = Assert.Single(_users.Saved).Value;
        Assert.Equal((UserId, "Ana", "ana@example.com"), (user.Id, user.Name, user.Email));
        Assert.Equal(new ConsentOutput(Consent.CurrentTextVersion, Now), output);
        Assert.Equal([new ConsentAccepted(UserId, Consent.CurrentTextVersion, Now)], _sender.Published);
    }

    [Fact]
    public async Task Returns_the_original_acceptance_when_repeated()
    {
        await HandleAsync(Command, Now);

        var output = await HandleAsync(Command, Now.AddDays(1));

        Assert.Equal(new ConsentOutput(Consent.CurrentTextVersion, Now), output);
    }

    private Task<ConsentOutput> HandleAsync(AcceptConsentCommand command, DateTimeOffset now) =>
        new AcceptConsentCommandHandler(_sender, _users, new FixedTimeProvider(now))
            .HandleAsync(command, TestContext.Current.CancellationToken);


    [Fact]
    public async Task Returns_the_new_acceptance_after_a_revocation()
    {
        await HandleAsync(Command, Now);
        _users.Saved[UserId].RevokeConsent(Now.AddDays(1));

        var output = await HandleAsync(Command, Now.AddDays(2));

        Assert.Equal(new ConsentOutput(Consent.CurrentTextVersion, Now.AddDays(2)), output);
    }
}
