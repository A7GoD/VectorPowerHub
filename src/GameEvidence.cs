using System;
using System.IO;

internal static class GameEvidence {
    private static readonly string[] Libraries = {
        @"\steamapps\common\", @"\XboxGames\", @"\Epic Games\", @"\Riot Games\",
        @"\Ubisoft Game Launcher\games\", @"\GOG Galaxy\games\", @"\GOG Games\",
        @"\Origin Games\", @"\EA Games\", @"\Games\"
    };

    internal static bool Matches(string name, string path, bool registered) {
        const StringComparison ignoreCase = StringComparison.OrdinalIgnoreCase;
        if (string.Equals(name, "ChatGPT", ignoreCase) ||
            string.Equals(Path.GetFileName(path), "ChatGPT.exe", ignoreCase)) return false;
        if (name.EndsWith("-Win64-Shipping", ignoreCase) || name.EndsWith("-Win32-Shipping", ignoreCase))
            return true;
        if (string.IsNullOrEmpty(path)) return false;
        string dir = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(dir)) return false;
        if (File.Exists(Path.Combine(dir, "UnityPlayer.dll"))) return true;

        // WindowsApps hosts ordinary desktop apps too. Require a game-specific signal.
        if (path.IndexOf(@"\WindowsApps\", ignoreCase) < 0) {
            foreach (string library in Libraries)
                if (path.IndexOf(library, ignoreCase) >= 0) return true;
        }
        if (!registered) return false;
        // Game Bar can record non-game desktop clients. Keep Electron apps out of
        // the registry-only fallback even if the user has captured their window.
        return !File.Exists(Path.Combine(dir, @"resources\app.asar")) &&
               !File.Exists(Path.Combine(dir, "node.dll")) &&
               !(File.Exists(Path.Combine(dir, "icudtl.dat")) && File.Exists(Path.Combine(dir, "v8_context_snapshot.bin"))) &&
               !(File.Exists(Path.Combine(dir, "d3dcompiler_47.dll")) && File.Exists(Path.Combine(dir, "ffmpeg.dll")));
    }
}
