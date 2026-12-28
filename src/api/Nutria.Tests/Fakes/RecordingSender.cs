using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Ports;

namespace Nutria.Tests.Fakes;

public class RecordingSender : ISender
{
    public List<Event> Published { get; } = [];

    public Task<TOutput> SendAsync<TOutput>(Command<TOutput> command, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Call the handler directly in these tests.");

    public Task PublishAsync(IReadOnlyList<Event> events, CancellationToken cancellationToken)
    {
        Published.AddRange(events);
        return Task.CompletedTask;
    }
}
