using System;

public partial class PowerCoreEngine {
    private void ApplyCoreParkingAndScheduler(bool batteryMode) {
        Guid[] schemes = new Guid[] { BalancedSchemeGuid, PowerSaverSchemeGuid, HighPerfSchemeGuid };
        Guid subProc = SubProcessorGuid;
        Guid cpMinGuid = CpMinCoresGuid;
        Guid cpMax1Guid = CpMaxCores1Guid;
        Guid schedGuid = SchedPolicyGuid;
        Guid shortSchedGuid = ShortSchedPolicyGuid;
        Guid heteroInitGuid = HeteroClass1InitGuid;
        Guid heteroFloorGuid = HeteroClass0FloorGuid;

        // Battery mode: park P-cores (Class 1 max=0) and steer threads to E-cores (policy 3 = Efficient).
        // Normal mode: keep every core schedulable (Class 1 max=100) with Automatic scheduler (policy 5).
        // A zero floor lets Windows park every core in a class when appropriate.
        uint cpMin = 0u;
        uint cpMax1 = batteryMode ? 0u : 100u;
        uint schedPolicy = batteryMode ? 3u : 5u;

        for (int i = 0; i < schemes.Length; i++) {
            Guid s = schemes[i];
            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMinGuid, cpMin);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMinGuid, cpMin);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMax1Guid, cpMax1);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMax1Guid, cpMax1);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref schedGuid, schedPolicy);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref schedGuid, schedPolicy);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref shortSchedGuid, schedPolicy);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref shortSchedGuid, schedPolicy);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref heteroInitGuid, 5u);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref heteroInitGuid, 5u);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref heteroFloorGuid, 5u);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref heteroFloorGuid, 5u);
        }

        // The engine activates Balanced after applying the profile.
        bool hybrid = Topology != null && Topology.Clusters.Exists(c => c.EfficiencyClass == 0)
            && Topology.Clusters.Exists(c => c.EfficiencyClass == 1);
        if (!batteryMode || hybrid) {
            string local = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            ApplyHybridParking(BalancedSchemeGuid, batteryMode,
                System.IO.Path.Combine(local, "VectorPowerHub", "balanced-parking-v1.bin"));
        }
    }
}
