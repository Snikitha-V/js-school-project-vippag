using backend.Services;
using Microsoft.AspNetCore.SignalR;
using System.Runtime.CompilerServices;

namespace backend.Hubs;

public sealed class TagsHub : Hub
{
    private readonly TagSimulationService _simulation;

    public TagsHub(TagSimulationService simulation)
    {
        _simulation = simulation;
    }

    public async IAsyncEnumerable<TagSample> Stream([EnumeratorCancellation] CancellationToken ct)
    {
        var channel = _simulation.Subscribe();
        await foreach (var sample in channel.ReadAllAsync(ct))
        {
            yield return sample;
        }
    }
}
