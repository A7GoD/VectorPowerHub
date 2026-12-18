using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

public partial class PowerCoreEngine : IDisposable {
    // PROCESS INSPECTION & GAME FILTERING
    // ---------------------------------------------------------------------------------------------
    private bool IsGameProcess(int pid, out string friendlyName) {
        friendlyName = "";
        if (pid <= 4 || pid == _currentHubPid) return false;

        try {
            using (Process p = Process.GetProcessById(pid)) {
                string procName = p.ProcessName;
                if (EXCLUDE_NAMES.Contains(procName)) return false;

                string fullPath = GetProcessPath(pid);
                string lowerPath = (!string.IsNullOrEmpty(fullPath)) ? fullPath.ToLowerInvariant() : "";
                if (!string.IsNullOrEmpty(fullPath) && EXCLUDE_NAMES.Contains(Path.GetFileNameWithoutExtension(fullPath))) return false;

                // Disregard system and Windows background directories
                if (!string.IsNullOrEmpty(lowerPath)) {
                    if (lowerPath.Contains(@"\windows\system32\") ||
                        lowerPath.Contains(@"\windows\syswow64\") ||
                        lowerPath.Contains(@"\windows\systemapps\") ||
                        lowerPath.Contains(@"\windows\microsoft.net\")) {
                        return false;
                    }
                }

                if (!GameEvidence.Matches(procName, fullPath, IsRegisteredInGameConfigStore(fullPath))) return false;

                // Extract friendly game title from Steam directory structure if present
                if (!string.IsNullOrEmpty(fullPath) && lowerPath.Contains(@"steamapps\common\")) {
                    int idx = lowerPath.IndexOf(@"steamapps\common\") + @"steamapps\common\".Length;
                    string sub = fullPath.Substring(idx);
                    int slash = sub.IndexOf('\\');
                    if (slash > 0) {
                        friendlyName = sub.Substring(0, slash);
                    }
                }

                if (string.IsNullOrEmpty(friendlyName)) {
                    try {
                        string desc = p.MainModule.FileVersionInfo.FileDescription;
                        if (!string.IsNullOrEmpty(desc) && desc.Length > 2 && !desc.Equals(procName, StringComparison.OrdinalIgnoreCase)) {
                            friendlyName = desc;
                        }
                    } catch { }
                }

                if (string.IsNullOrEmpty(friendlyName)) {
                    try {
                        string winTitle = p.MainWindowTitle;
                        if (!string.IsNullOrEmpty(winTitle) && winTitle.Length > 2) {
                            friendlyName = winTitle.Trim();
                        }
                    } catch { }
                }

                if (string.IsNullOrEmpty(friendlyName)) {
                    friendlyName = procName;
                }

                return true;
            }
        } catch {
            return false;
        }
    }

    private static string GetProcessPath(int pid) {
        IntPtr h = Win32Native.OpenProcess(Win32Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return "";
        try {
            uint size = 1024;
            StringBuilder sb = new StringBuilder((int)size);
            if (Win32Native.QueryFullProcessImageNameW(h, 0, sb, ref size)) {
                return sb.ToString();
            }
        } finally {
            Win32Native.CloseHandle(h);
        }
        return "";
    }

}
