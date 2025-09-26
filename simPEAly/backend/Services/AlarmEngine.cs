namespace backend.Services;

public sealed class AlarmEngine
{
    private readonly Dictionary<string, AlarmState> _active = new();

    public IReadOnlyCollection<AlarmState> GetActive() => _active.Values.ToList();

    public void Evaluate(DateTime nowUtc, IEnumerable<SimTag> tags)
    {
        foreach (var t in tags)
        {
            if (t.Name == "Temperature" && t.LastValue is double temp)
            {
                SetState("HighTemperature", temp > 50.0, nowUtc, $"Temp {temp:F1} > 50");
            }
            if (t.Name == "Pressure" && t.LastValue is double p)
            {
                SetState("LowPressure", p < 1.5, nowUtc, $"Pressure {p:F2} < 1.5");
            }
        }
    }

    private void SetState(string key, bool active, DateTime now, string message)
    {
        if (active)
        {
            if (!_active.TryGetValue(key, out var state))
            {
                state = new AlarmState(key, message, now, null);
                _active[key] = state;
            }
            else
            {
                state.Message = message;
            }
        }
        else
        {
            if (_active.TryGetValue(key, out var state))
            {
                state.ClearedUtc = now;
                _active.Remove(key);
            }
        }
    }
}

public sealed class AlarmState
{
    public string Key { get; }
    public string Message { get; set; }
    public DateTime RaisedUtc { get; }
    public DateTime? ClearedUtc { get; set; }

    public AlarmState(string key, string message, DateTime raisedUtc, DateTime? clearedUtc)
    {
        Key = key;
        Message = message;
        RaisedUtc = raisedUtc;
        ClearedUtc = clearedUtc;
    }
}
