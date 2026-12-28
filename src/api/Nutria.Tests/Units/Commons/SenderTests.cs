using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nutria.Adapters.Commons;
using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;

namespace Nutria.Tests.Units.Commons;

public class SenderTests
{
    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sends_a_command_to_its_handler()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<EventQueue>()
            .AddScoped<ISender, Sender>()
            .AddScoped<ICommandHandler<Greet, string>, GreetHandler>()
            .BuildServiceProvider();

        var output = await services.GetRequiredService<ISender>().SendAsync(new Greet("Ana", Guid.NewGuid()), Cancellation);

        Assert.Equal("Hello, Ana", output);
    }

    [Fact]
    public async Task Delivers_events_in_order_even_after_a_handler_fails()
    {
        var recorder = new GreetedRecorder(expectedCount: 2);
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<EventQueue>()
            .AddScoped<ISender, Sender>()
            .AddScoped<IEventHandler<Greeted>, FailingGreetedHandler>()
            .AddSingleton<IEventHandler<Greeted>>(recorder)
            .AddHostedService<EventDispatcher>()
            .BuildServiceProvider();
        var dispatcher = services.GetRequiredService<IHostedService>();
        await dispatcher.StartAsync(Cancellation);
        var first = new Greeted("first");
        var second = new Greeted("second");

        await services.GetRequiredService<ISender>().PublishAsync([first, second], Cancellation);

        var received = await recorder.Completion.WaitAsync(TimeSpan.FromSeconds(5), Cancellation);
        await dispatcher.StopAsync(Cancellation);
        Assert.Equal([first, second], received);
    }

    [Fact]
    public async Task Keeps_delivering_after_a_handler_cannot_be_created()
    {
        var recorder = new GreetedRecorder(expectedCount: 1);
        var attempts = 0;
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<EventQueue>()
            .AddScoped<ISender, Sender>()
            .AddScoped<IEventHandler<Greeted>>(_ => attempts++ == 0
                ? throw new InvalidOperationException("This handler has a missing dependency.")
                : recorder)
            .AddHostedService<EventDispatcher>()
            .BuildServiceProvider();
        var dispatcher = services.GetRequiredService<IHostedService>();
        await dispatcher.StartAsync(Cancellation);
        var second = new Greeted("second");

        await services.GetRequiredService<ISender>().PublishAsync([new Greeted("first"), second], Cancellation);

        var received = await recorder.Completion.WaitAsync(TimeSpan.FromSeconds(5), Cancellation);
        await dispatcher.StopAsync(Cancellation);
        Assert.Equal([second], received);
    }

    public record Greet(string Name, Guid UserId) : Command<string>(UserId);

    public record Greeted(string Name) : Event(Guid.Empty, Guid.Empty, DateTimeOffset.UnixEpoch);

    public class GreetHandler : ICommandHandler<Greet, string>
    {
        public Task<string> HandleAsync(Greet command, CancellationToken cancellationToken) =>
            Task.FromResult($"Hello, {command.Name}");
    }

    public class FailingGreetedHandler : IEventHandler<Greeted>
    {
        public Task HandleAsync(Greeted @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("This handler always fails.");
    }

    public class GreetedRecorder(int expectedCount) : IEventHandler<Greeted>
    {
        private readonly List<Greeted> _received = [];
        private readonly TaskCompletionSource<IReadOnlyList<Greeted>> _completion = new();

        public Task<IReadOnlyList<Greeted>> Completion => _completion.Task;

        public Task HandleAsync(Greeted @event, CancellationToken cancellationToken)
        {
            _received.Add(@event);

            if (_received.Count == expectedCount)
                _completion.SetResult(_received);

            return Task.CompletedTask;
        }
    }
}
