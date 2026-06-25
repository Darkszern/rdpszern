using System.Runtime.InteropServices;
using static RDPSzern.NativeMethods;

namespace RDPSzern;

/// <summary>Thin wrapper around SendInput for synthesising mouse/keyboard input.</summary>
internal static class InputSimulator
{
    private static readonly int InputSize = Marshal.SizeOf<INPUT>();

    public static void Mouse(uint flags, int dx = 0, int dy = 0, uint mouseData = 0)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            u = new INPUTUNION
            {
                mi = new MOUSEINPUT
                {
                    dx = dx,
                    dy = dy,
                    mouseData = mouseData,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                }
            }
        };
        SendInput(1, new[] { input }, InputSize);
    }

    public static void MoveAbsolute(int x, int y)
    {
        int sw = GetSystemMetrics(SM_CXSCREEN);
        int sh = GetSystemMetrics(SM_CYSCREEN);
        if (sw <= 1 || sh <= 1) { SetCursorPos(x, y); return; }
        int ax = (int)(x * 65535.0 / (sw - 1));
        int ay = (int)(y * 65535.0 / (sh - 1));
        Mouse(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE, ax, ay);
    }

    public static void Key(ushort vk, bool down)
    {
        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = 0,
                    dwFlags = down ? 0 : KEYEVENTF_KEYUP,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                }
            }
        };
        SendInput(1, new[] { input }, InputSize);
    }

    public static void LeftClick()
    {
        Mouse(MOUSEEVENTF_LEFTDOWN);
        Mouse(MOUSEEVENTF_LEFTUP);
    }

    public static void RightClick()
    {
        Mouse(MOUSEEVENTF_RIGHTDOWN);
        Mouse(MOUSEEVENTF_RIGHTUP);
    }
}
