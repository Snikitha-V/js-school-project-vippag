using System.Collections.Concurrent;
using System.Threading.Channels;

namespace backend.Services;

public sealed class TagSimulationService
{
    private readonly Channel<TagSample> _broadcast;
    private readonly List<SimTag> _tags;
    private readonly Random _random = new();

    public TagSimulationService()
    {
        _broadcast = Channel.CreateUnbounded<TagSample>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = true
        });

        _tags = new List<SimTag>
        {
            new("Temperature", "Double", 20.0, 5.0),
            new("Pressure", "Double", 2.0, 0.2),
            new("ValveOpen", "Boolean", 0.0, 1.0)
        };
    }

    public ChannelReader<TagSample> Subscribe() => _broadcast.Reader;

    public IReadOnlyList<SimTag> Tags => _tags;

    public void Tick(DateTime utcNow)
    {
        foreach (var t in _tags)
        {
            object value = t.DataType switch
            {
                "Boolean" => _random.NextDouble() > 0.95 ? !(t.LastValue is bool b && b) : t.LastValue ?? false,
                _ => t.Base + Math.Sin((utcNow - DateTime.UnixEpoch).TotalSeconds / 10.0) * t.Amplitude + _random.NextDouble() * 0.1
            };
            t.LastValue = value;
            _broadcast.Writer.TryWrite(new TagSample(t.Name, value, utcNow));
        }
    }
}

public sealed record SimTag(string Name, string DataType, double Base, double Amplitude)
{
    public object? LastValue { get; set; }
}

public sealed record TagSample(string Name, object Value, DateTime TimestampUtc);
