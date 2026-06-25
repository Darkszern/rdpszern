using System.Diagnostics;

namespace RDPSzern;

/// <summary>
/// Implements the "tscon" trick: redirects the current RDP session to the
/// physical console session so that closing the RDP client does NOT lock the
/// session. The desktop keeps rendering, so Roblox (and any autoclicker/macro)
/// keeps running.
///
/// tscon for the *own* session requires SYSTEM privileges, so the redirect is
/// performed through a one-shot scheduled task running as SYSTEM.
/// </summary>
internal static class RdpKeepAlive
{
    private const string TaskName = "RDPSzern_KeepAlive";

    /// <summary>True if the current process runs inside an RDP session.</summary>
    public static bool IsRemoteSession => SystemInformation.TerminalServerSession;

    public static int CurrentSessionId => Process.GetCurrentProcess().SessionId;

    public static uint ConsoleSessionId => NativeMethods.WTSGetActiveConsoleSessionId();

    /// <summary>
    /// Disconnects the RDP session but keeps it alive on the console.
    /// Returns a human readable status message.
    /// </summary>
    public static string KeepAliveAndDisconnect()
    {
        int sessionId = CurrentSessionId;

        // tscon <sessionId> /dest:console  -> moves our session to the console.
        // Run it as SYSTEM via schtasks because a normal admin cannot tscon
        // its own active session.
        string command = $"tscon {sessionId} /dest:console";

        // Create the task (run as SYSTEM, highest privileges, single run).
        Run("schtasks",
            $"/Create /TN \"{TaskName}\" /TR \"cmd.exe /c {command}\" " +
            "/SC ONCE /ST 00:00 /RU SYSTEM /RL HIGHEST /F");

        // Fire it immediately. This drops the RDP connection.
        Run("schtasks", $"/Run /TN \"{TaskName}\"");

        return $"RDP-Session {sessionId} wird auf die Konsole umgeleitet.\n" +
               "Du kannst dein RDP-Fenster jetzt schließen – Roblox läuft weiter.";
    }

    /// <summary>Removes the scheduled task created by <see cref="KeepAliveAndDisconnect"/>.</summary>
    public static void Cleanup()
    {
        try { Run("schtasks", $"/Delete /TN \"{TaskName}\" /F"); }
        catch { /* task may not exist */ }
    }

    private static void Run(string file, string args)
    {
        var psi = new ProcessStartInfo(file, args)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit(10000);
    }
}
