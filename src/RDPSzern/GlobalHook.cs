using static RDPSzern.NativeMethods;

namespace RDPSzern;

/// <summary>
/// Installs a low-level keyboard hook so hotkeys work even when another
/// application (e.g. Roblox) has focus. Also exposes raw key/mouse events
/// that the macro recorder consumes.
/// </summary>
internal sealed class GlobalHook : IDisposable
{
    private readonly LowLevelHookProc _keyboardProc;
    private readonly LowLevelHookProc _mouseProc;
    private IntPtr _keyboardHook = IntPtr.Zero;
    private IntPtr _mouseHook = IntPtr.Zero;

    /// <summary>Fired for every key down. Return true to swallow the key.</summary>
    public event Func<int, bool>? KeyDown;

    /// <summary>Raw keyboard events (vk, isDown) for recording.</summary>
    public event Action<int, bool>? RawKey;

    /// <summary>Raw mouse events (wParam message, x, y, mouseData) for recording.</summary>
    public event Action<int, int, int, uint>? RawMouse;

    public bool RecordKeyboard { get; set; }
    public bool RecordMouse { get; set; }

    public GlobalHook()
    {
        _keyboardProc = KeyboardCallback;
        _mouseProc = MouseCallback;
    }

    public void Install()
    {
        IntPtr hMod = GetModuleHandle(System.Diagnostics.Process.GetCurrentProcess().MainModule!.ModuleName);
        _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
    }

    private IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            var data = System.Runtime.InteropServices.Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int vk = (int)data.vkCode;
            bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;

            if (RecordKeyboard)
                RawKey?.Invoke(vk, isDown);

            if (isDown && KeyDown != null)
            {
                bool swallow = KeyDown.Invoke(vk);
                if (swallow)
                    return 1;
            }
        }
        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && RecordMouse)
        {
            var data = System.Runtime.InteropServices.Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            // ignore injected events to avoid recording our own playback
            const uint LLMHF_INJECTED = 0x00000001;
            if ((data.flags & LLMHF_INJECTED) == 0)
                RawMouse?.Invoke((int)wParam, data.pt.X, data.pt.Y, data.mouseData);
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
        if (_mouseHook != IntPtr.Zero) UnhookWindowsHookEx(_mouseHook);
        _keyboardHook = _mouseHook = IntPtr.Zero;
    }
}
