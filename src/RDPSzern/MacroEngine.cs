using System.Text.Json;
using static RDPSzern.NativeMethods;

namespace RDPSzern;

internal enum MacroEventType { Key, MouseMove, MouseButton, MouseWheel }

internal sealed class MacroEvent
{
    public MacroEventType Type { get; set; }
    public long DelayMs { get; set; }   // delay before this event, relative to previous
    public int Code { get; set; }       // vk for keys, win message for mouse buttons
    public bool Down { get; set; }      // key/button state
    public int X { get; set; }
    public int Y { get; set; }
    public int WheelDelta { get; set; }
}

/// <summary>
/// Records mouse + keyboard events with timing and replays them, optionally in
/// a loop. Recording is driven by <see cref="GlobalHook"/>.
/// </summary>
internal sealed class MacroEngine
{
    private readonly GlobalHook _hook;
    private readonly List<MacroEvent> _events = new();
    private long _lastTick;
    private bool _recording;

    private Thread? _playThread;
    private volatile bool _playing;

    public bool Loop { get; set; } = true;
    public bool RecordMouseMoves { get; set; } = false; // can produce huge macros
    public bool IsRecording => _recording;
    public bool IsPlaying => _playing;
    public int EventCount => _events.Count;

    public event Action? Changed;

    public MacroEngine(GlobalHook hook)
    {
        _hook = hook;
        _hook.RawKey += OnRawKey;
        _hook.RawMouse += OnRawMouse;
    }

    // ---- Recording ----------------------------------------------------------

    public void StartRecording()
    {
        _events.Clear();
        _lastTick = Environment.TickCount64;
        _recording = true;
        _hook.RecordKeyboard = true;
        _hook.RecordMouse = true;
        Changed?.Invoke();
    }

    public void StopRecording()
    {
        _recording = false;
        _hook.RecordKeyboard = false;
        _hook.RecordMouse = false;
        Changed?.Invoke();
    }

    private long NextDelay()
    {
        long now = Environment.TickCount64;
        long d = now - _lastTick;
        _lastTick = now;
        return d;
    }

    private void OnRawKey(int vk, bool down)
    {
        if (!_recording) return;
        _events.Add(new MacroEvent { Type = MacroEventType.Key, DelayMs = NextDelay(), Code = vk, Down = down });
    }

    private void OnRawMouse(int msg, int x, int y, uint mouseData)
    {
        if (!_recording) return;

        switch (msg)
        {
            case WM_MOUSEMOVE:
                if (!RecordMouseMoves) return;
                _events.Add(new MacroEvent { Type = MacroEventType.MouseMove, DelayMs = NextDelay(), X = x, Y = y });
                break;
            case WM_LBUTTONDOWN:
            case WM_LBUTTONUP:
            case WM_RBUTTONDOWN:
            case WM_RBUTTONUP:
            case WM_MBUTTONDOWN:
            case WM_MBUTTONUP:
                bool down = msg is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN;
                _events.Add(new MacroEvent { Type = MacroEventType.MouseButton, DelayMs = NextDelay(), Code = msg, Down = down, X = x, Y = y });
                break;
            case WM_MOUSEWHEEL:
                short delta = (short)((mouseData >> 16) & 0xffff);
                _events.Add(new MacroEvent { Type = MacroEventType.MouseWheel, DelayMs = NextDelay(), WheelDelta = delta, X = x, Y = y });
                break;
        }
    }

    // ---- Playback -----------------------------------------------------------

    public void StartPlayback()
    {
        if (_playing || _events.Count == 0) return;
        _playing = true;
        _playThread = new Thread(PlayLoop) { IsBackground = true };
        _playThread.Start();
        Changed?.Invoke();
    }

    public void StopPlayback()
    {
        _playing = false;
        Changed?.Invoke();
    }

    private void PlayLoop()
    {
        do
        {
            foreach (var e in _events)
            {
                if (!_playing) break;
                if (e.DelayMs > 0) Thread.Sleep((int)Math.Min(e.DelayMs, int.MaxValue));
                Replay(e);
            }
        } while (_playing && Loop);

        _playing = false;
        Changed?.Invoke();
    }

    private static void Replay(MacroEvent e)
    {
        switch (e.Type)
        {
            case MacroEventType.Key:
                InputSimulator.Key((ushort)e.Code, e.Down);
                break;
            case MacroEventType.MouseMove:
                InputSimulator.MoveAbsolute(e.X, e.Y);
                break;
            case MacroEventType.MouseButton:
                InputSimulator.MoveAbsolute(e.X, e.Y);
                uint flag = e.Code switch
                {
                    WM_LBUTTONDOWN => MOUSEEVENTF_LEFTDOWN,
                    WM_LBUTTONUP => MOUSEEVENTF_LEFTUP,
                    WM_RBUTTONDOWN => MOUSEEVENTF_RIGHTDOWN,
                    WM_RBUTTONUP => MOUSEEVENTF_RIGHTUP,
                    WM_MBUTTONDOWN => MOUSEEVENTF_MIDDLEDOWN,
                    WM_MBUTTONUP => MOUSEEVENTF_MIDDLEUP,
                    _ => 0
                };
                if (flag != 0) InputSimulator.Mouse(flag);
                break;
            case MacroEventType.MouseWheel:
                InputSimulator.Mouse(MOUSEEVENTF_WHEEL, mouseData: (uint)e.WheelDelta);
                break;
        }
    }

    // ---- Persistence --------------------------------------------------------

    public void Save(string path)
    {
        string json = JsonSerializer.Serialize(_events, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    public void Load(string path)
    {
        string json = File.ReadAllText(path);
        var list = JsonSerializer.Deserialize<List<MacroEvent>>(json) ?? new();
        _events.Clear();
        _events.AddRange(list);
        Changed?.Invoke();
    }

    public void Clear()
    {
        _events.Clear();
        Changed?.Invoke();
    }
}
