using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

public partial class PowerCoreEngine : IDisposable {
    // TELEMETRY EVALUATION LOOP (RELAXED CADENCE, ZERO PROCESS SCANNING)
    // ---------------------------------------------------------------------------------------------
    private void TelemetryWorkerLoop() {
        while (_isRunning) {
            try {
                if (!_isSuspended) {
                    EvaluateCycle();
                }
            } catch { }

            int cadence = (_isGameMode || _isBenchmarking) ? 1000 : (_isTrayMinimized ? 2000 : 1000);
            if (_stopEvent.WaitOne(cadence)) {
                break;
            }
        }
    }

    private void EvaluateCycle() {
        DateTime now = DateTime.UtcNow;

        // 1. Calculate Elapsed Time
        double elapsed = (now - _lastFpsCalcTime).TotalSeconds;
        if (elapsed <= 0.001) elapsed = 1.0;
        _lastFpsCalcTime = now;

        // Periodic refresh of GameConfigStore cache
        RefreshGameConfigStore(false);

        int detectedGamePid = 0;
        string detectedGameName = "";
        // Frame rate is never synthesized: no FPS source is wired into the engine, so the
        // snapshot reports 0.0 (= "not captured") until a real capture backend exists.
        int foregroundPid = Win32Native.GetForegroundProcessId();

        // Push-hook tracks _currentGamePid directly. Only a focused, alive game keeps
        // game mode armed; an unfocused running game is handled by the exit grace timer.
        int focusedGamePid;
        string focusedGameName;
        if (TryGetFocusedTrackedGame(foregroundPid, out focusedGamePid, out focusedGameName)) {
            detectedGamePid = focusedGamePid;
            detectedGameName = focusedGameName;
        }

        // Fast fallback: If foreground window is currently a game
        if (detectedGamePid == 0 && foregroundPid > 4 && foregroundPid != _currentHubPid) {
            string fgName;
            if (IsGameProcess(foregroundPid, false, out fgName)) {
                detectedGamePid = foregroundPid;
                detectedGameName = fgName;
                OnGameForegroundDetected(foregroundPid, fgName);
            }
        }

        EvaluateCycleEnforcement(elapsed, detectedGamePid, detectedGameName);
    }

    private bool TryGetFocusedTrackedGame(int foregroundPid, out int gamePid, out string gameName) {
        gamePid = 0;
        gameName = "";
        if (!_isGameMode || _currentGamePid <= 0 || foregroundPid != _currentGamePid) return false;

        bool isAlive = false;
        try {
            using (Process curP = Process.GetProcessById(_currentGamePid)) {
                if (!curP.HasExited) isAlive = true;
            }
        } catch { }

        if (!isAlive) {
            _currentGamePid = 0;
            _currentGameName = "";
            return false;
        }
        gamePid = _currentGamePid;
        gameName = _currentGameName;
        return true;
    }
}
