namespace backend.Services;

public sealed class SimulationHostedService : BackgroundService
{
    private readonly TagSimulationService _sim;
    private readonly HistoryStore _history;
    private readonly AlarmEngine _alarms;

    public SimulationHostedService(TagSimulationService sim, HistoryStore history, AlarmEngine alarms)
    {
        _sim = sim;
        _history = history;
        _alarms = alarms;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            _sim.Tick(now);
            await _history.AppendAsync(now, _sim.Tags.Select(t => new TagSample(t.Name, t.LastValue!, now)), stoppingToken);
            _alarms.Evaluate(now, _sim.Tags);
            await Task.Delay(500, stoppingToken);
        }
    }
}
