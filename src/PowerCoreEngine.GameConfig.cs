using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

public partial class PowerCoreEngine : IDisposable {
    // WINDOWS GAME SERVICE / GAMECONFIGSTORE INTEGRATION
    // Only exact executable paths are trusted. Registry data is refreshed on cadence,
    // never queried while classifying a foreground process.
    private void LoadGameConfigStore() {
        RefreshGameConfigStore(true);
    }

    private void RefreshGameConfigStore(bool force) {
        DateTime now = DateTime.UtcNow;
        if (!force && (now - _lastGameStoreScan).TotalSeconds < 30.0) return;
        _lastGameStoreScan = now;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try {
            ScanGameConfigStoreKey(@"System\GameConfigStore\Children", paths);
            ScanGameConfigStoreKey(@"System\GameConfigStore\Parents", paths);
            lock (_syncLock) {
                _knownGamePaths.Clear();
                _knownGamePaths.UnionWith(paths);
            }
        } catch { }
    }

    private void ScanGameConfigStoreKey(string keyPath, HashSet<string> paths) {
        using (RegistryKey root = Registry.CurrentUser.OpenSubKey(keyPath)) {
            if (root == null) return;
            foreach (string name in root.GetSubKeyNames()) {
                using (RegistryKey key = root.OpenSubKey(name)) {
                    if (key == null || !IsGameConfigEntry(key)) continue;
                    object path = key.GetValue("MatchedExeFullPath");
                    if (path != null) RegisterGamePath(paths, path.ToString());
                }
            }
        }
    }

    private bool IsGameConfigEntry(RegistryKey key) {
        object value = key.GetValue("Flags");
        int flags = 0;
        if (value is int) flags = (int)value;
        else if (value != null) int.TryParse(value.ToString(), out flags);
        return flags > 0 && (flags & 1) != 0;
    }

    private static void RegisterGamePath(HashSet<string> paths, string rawPath) {
        if (string.IsNullOrEmpty(rawPath)) return;
        string path = rawPath.Trim();
        try { path = Environment.ExpandEnvironmentVariables(path); } catch { }
        if (string.IsNullOrEmpty(path)) return;
        try { if (Path.IsPathRooted(path)) paths.Add(Path.GetFullPath(path)); } catch { }
    }

    private bool IsRegisteredInGameConfigStore(string fullPath) {
        if (string.IsNullOrEmpty(fullPath)) return false;
        string path = fullPath;
        try { path = Path.GetFullPath(path); } catch { }
        lock (_syncLock) {
            return _knownGamePaths.Contains(path);
        }
    }
}
