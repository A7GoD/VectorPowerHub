using System;
using System.Diagnostics;

public partial class PowerCoreEngine : IDisposable {
    public void InitForegroundHook() {
        lock (_syncLock) {
            if (_hWinEventHook != IntPtr.Zero) return;
            _winEventProc = new Win32Native.WinEventDelegate(OnForegroundWindowChanged);
            _hWinEventHook = Win32Native.SetWinEventHook(
                Win32Native.EVENT_SYSTEM_FOREGROUND,
                Win32Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero,
                _winEventProc,
                0,
                0,
                Win32Native.WINEVENT_OUTOFCONTEXT | Win32Native.WINEVENT_SKIPOWNPROCESS
            );
        }
    }

    public void UnhookForeground() {
        lock (_syncLock) {
            if (_hWinEventHook != IntPtr.Zero) {
                Win32Native.UnhookWinEvent(_hWinEventHook);
                _hWinEventHook = IntPtr.Zero;
            }
            DetachMonitoredGameProcess();
        }
    }

    private void OnForegroundWindowChanged(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime) {
        if (eventType != Win32Native.EVENT_SYSTEM_FOREGROUND || hwnd == IntPtr.Zero) return;

        uint pid = 0;
        Win32Native.GetWindowThreadProcessId(hwnd, out pid);
        if (pid <= 4 || (int)pid == _currentHubPid) return;

        string gameName = "";
        if (IsGameProcess((int)pid, out gameName)) {
            OnGameForegroundDetected((int)pid, gameName);
        }
    }

    private void OnGameForegroundDetected(int pid, string gameName) {
        lock (_syncLock) {
            if (_currentGamePid == pid && _isGameMode) return;

            _currentGamePid = pid;
            _currentGameName = gameName;
            _isGameMode = true;
            _gameModeExitTimer = 0.0;
            _zeroFpsCycleCount = 0;

            if (_autoProfileSwitching) {
                ApplyProfileInternal(_selectedGamingProfile);
            }
            EnsureNvmlInitialized();

            AttachMonitoredGameProcess(pid);
        }
    }

    private void AttachMonitoredGameProcess(int pid) {
        DetachMonitoredGameProcess();
        try {
            Process p = Process.GetProcessById(pid);
            p.EnableRaisingEvents = true;
            p.Exited += OnGameProcessExited;
            _monitoredGameProcess = p;
        } catch { }
    }

    private void DetachMonitoredGameProcess() {
        if (_monitoredGameProcess != null) {
            try {
                _monitoredGameProcess.Exited -= OnGameProcessExited;
                _monitoredGameProcess.Dispose();
            } catch { }
            _monitoredGameProcess = null;
        }
    }

    private void OnGameProcessExited(object sender, EventArgs e) {
        lock (_syncLock) {
            DetachMonitoredGameProcess();
            _isGameMode = false;
            _currentGamePid = 0;
            _currentGameName = "";
            _currentFps = 0.0;
            _gameModeExitTimer = 0.0;

            if (_autoProfileSwitching) {
                ApplyProfileInternal(_selectedDesktopProfile);
            }
            ShutdownNvml();
        }
    }
}
