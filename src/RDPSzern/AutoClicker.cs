namespace RDPSzern;

internal enum ClickButton { Left, Right }

/// <summary>
/// Simple background autoclicker. Runs on its own thread and clicks at the
/// configured rate until stopped. Designed to keep working while RDP is
/// disconnected (relies only on SendInput + the console session staying alive).
/// </summary>
internal sealed class AutoClicker
{
    private Thread? _thread;
    private volatile bool _running;

    public int ClicksPerSecond { get; set; } = 10;
    public ClickButton Button { get; set; } = ClickButton.Left;

    public bool IsRunning => _running;

    public event Action<bool>? StateChanged;

    public void Toggle()
    {
        if (_running) Stop();
        else Start();
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        _thread = new Thread(Loop) { IsBackground = true };
        _thread.Start();
        StateChanged?.Invoke(true);
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        StateChanged?.Invoke(false);
    }

    private void Loop()
    {
        while (_running)
        {
            int cps = Math.Max(1, ClicksPerSecond);
            int delay = Math.Max(1, 1000 / cps);

            if (Button == ClickButton.Left) InputSimulator.LeftClick();
            else InputSimulator.RightClick();

            Thread.Sleep(delay);
        }
    }
}
