using System;

public partial class PowerCoreEngine : IDisposable {
    // ---------------------------------------------------------------------------------------------
    // PLATFORM POWER CEILING ENFORCEMENT
    //
    // The ceiling is a fixed hardware budget for CPU + GPU. While a game is running (never during
    // benchmarks), a sustained over-budget draw steps the active gaming profile down one notch on
    // the power ladder. The ladder stops at Cold & Quiet: P-cores are never parked while gaming.
    // The user's selected profile is not modified, and the step is dropped when game mode ends.
    //
    // Auto-detected ceilings describe the machine's own maximum, so enforcement is disabled while
    // AutoPowerCeiling is on (there is no fixed budget to enforce).
    // ---------------------------------------------------------------------------------------------
    private static readonly string[] CeilingProfileLadder = { "snappy", "guaranteed", "clamped", "cold" };
    private const int CeilingOverSamplesRequired = 10; // 10 sustained seconds over budget

    private int _ceilingOverSamples;
    private int _ceilingStep;
    private string _ceilingBaseSelection = "";
    private bool _enforcePowerCeiling = true;

    public bool EnforcePowerCeiling {
        get { return _enforcePowerCeiling; }
        set {
            _enforcePowerCeiling = value;
            ResetPowerCeilingGovernor();
            SaveUserSettings();
        }
    }

    private void ResetPowerCeilingGovernor() {
        _ceilingOverSamples = 0;
        _ceilingStep = 0;
        _ceilingBaseSelection = "";
    }

    private void EvaluatePowerCeilingGovernor(double totalW) {
        string nextProfile = AdvanceCeilingGovernor(totalW);
        if (nextProfile == null) return;

        lock (_syncLock) {
            // Re-check the selection: a manual profile change may have landed while the sample
            // was being evaluated, and the step belongs to the selection that was measured.
            if (!string.Equals(_ceilingBaseSelection, _selectedGamingProfile, StringComparison.OrdinalIgnoreCase)) {
                ResetPowerCeilingGovernor();
                return;
            }
            ApplyProfileInternal(nextProfile);
        }
    }

    // Counting and ladder math live here so they can be exercised without touching the hardware.
    // Returns the profile to apply next, or null when the current profile should stay active.
    private string AdvanceCeilingGovernor(double totalW) {
        if (!_enforcePowerCeiling || _autoPowerCeiling || !_isGameMode || _isBenchmarking || !_autoProfileSwitching) {
            ResetPowerCeilingGovernor();
            return null;
        }

        int ceilingW = _platformPowerCeilingW;
        if (ceilingW <= 0) {
            ResetPowerCeilingGovernor();
            return null;
        }

        // A manual profile change invalidates any step the governor already applied.
        if (!string.Equals(_ceilingBaseSelection, _selectedGamingProfile, StringComparison.OrdinalIgnoreCase)) {
            _ceilingBaseSelection = _selectedGamingProfile;
            _ceilingStep = 0;
            _ceilingOverSamples = 0;
        }

        if (totalW <= (double)ceilingW) {
            _ceilingOverSamples = 0;
            return null;
        }

        _ceilingOverSamples++;
        if (_ceilingOverSamples < CeilingOverSamplesRequired) return null;
        _ceilingOverSamples = 0;

        // Unknown selections (custom / manual tuning) start from the efficiency profile.
        int baseIdx = 2;
        for (int i = 0; i < CeilingProfileLadder.Length; i++) {
            if (string.Equals(CeilingProfileLadder[i], _selectedGamingProfile, StringComparison.OrdinalIgnoreCase)) {
                baseIdx = i;
                break;
            }
        }

        int maxStep = CeilingProfileLadder.Length - 1 - baseIdx;
        int next = _ceilingStep + 1;
        if (next > maxStep) next = maxStep;
        if (next == _ceilingStep) return null;

        _ceilingStep = next;
        return CeilingProfileLadder[baseIdx + next];
    }
}
