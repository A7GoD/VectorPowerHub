using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net.NetworkInformation;
using System.Linq;

namespace VectorPowerHub {
    public partial class VectorPowerHubOsOptimizationsForm : Form {
        public VectorPowerHubOsOptimizationsForm() {
            InitializeComponent();
            LoadOptimizationsUI();
            
            // UI Constraint Logic (Performance Increase must be < Core Parking Threshold)
            numCoreParking.ValueChanged += (s, e) => {
                if (numProcPerfInc.Value >= numCoreParking.Value) {
                    numProcPerfInc.Value = Math.Max(0, numCoreParking.Value - 1);
                }
            };
            numProcPerfInc.ValueChanged += (s, e) => {
                if (numProcPerfInc.Value >= numCoreParking.Value) {
                    numProcPerfInc.Value = Math.Max(0, numCoreParking.Value - 1);
                }
            };
        }

        private void LoadOptimizationsUI() {
            OsOptimizationsManager.Load();
            var c = OsOptimizationsManager.Config;
            
            comboWifiMimo.SelectedIndex = c.WifiMimoMode;
            chkWifiThroughput.Checked = c.WifiThroughputBooster;
            chkWifiEee.Checked = c.WifiEee;
            chkWifiPacketCoal.Checked = c.WifiPacketCoalescing;
            
            chkUsbSuspend.Checked = c.UsbSelectiveSuspend;
            
            if (c.AudioIdleTimeout == 0) comboAudioTimeout.SelectedIndex = 0;
            else if (c.AudioIdleTimeout == 5) comboAudioTimeout.SelectedIndex = 1;
            else if (c.AudioIdleTimeout == 30) comboAudioTimeout.SelectedIndex = 2;
            else if (c.AudioIdleTimeout == 60) comboAudioTimeout.SelectedIndex = 3;
            else comboAudioTimeout.SelectedIndex = 1;
            
            comboAspm.SelectedIndex = c.PcieAspm;
            
            if (c.DiskSleepTimeout == 30) comboDiskSleep.SelectedIndex = 0;
            else if (c.DiskSleepTimeout == 60) comboDiskSleep.SelectedIndex = 1;
            else if (c.DiskSleepTimeout == 300) comboDiskSleep.SelectedIndex = 2;
            else comboDiskSleep.SelectedIndex = 3;
            chkNvmeNoppme.Checked = c.NvmeNoppme;

            numProcAutoActivity.Value = (decimal)c.ProcAutoActivityWindow;
            numCoreParking.Value = (decimal)c.CoreParkingThreshold;
            numProcPerfInc.Value = (decimal)c.ProcPerfIncreaseThreshold;
            numProcPerfDec.Value = (decimal)c.ProcPerfDecreaseThreshold;
            numCoreParkingIncTime.Value = (decimal)c.CoreParkingIncreaseTime;
            numCoreParkingDec.Value = (decimal)c.CoreParkingDecreasePolicy;
            numAutoHwp.Value = (decimal)c.AutonomousHwp;
            numIntelGraphics.Value = (decimal)c.IntelGraphicsPowerPlan;
            numHibernate.Value = (decimal)c.HibernateAfterSleep;

            chkDisableBloatware.Checked = c.DisableBloatware;
        }

        private void SaveAndApplyOptimizations() {
            var c = OsOptimizationsManager.Config;
            c.WifiMimoMode = comboWifiMimo.SelectedIndex;
            c.WifiThroughputBooster = chkWifiThroughput.Checked;
            c.WifiEee = chkWifiEee.Checked;
            c.WifiPacketCoalescing = chkWifiPacketCoal.Checked;
            
            c.UsbSelectiveSuspend = chkUsbSuspend.Checked;
            
            if (comboAudioTimeout.SelectedIndex == 0) c.AudioIdleTimeout = 0;
            else if (comboAudioTimeout.SelectedIndex == 1) c.AudioIdleTimeout = 5;
            else if (comboAudioTimeout.SelectedIndex == 2) c.AudioIdleTimeout = 30;
            else if (comboAudioTimeout.SelectedIndex == 3) c.AudioIdleTimeout = 60;
            
            c.PcieAspm = comboAspm.SelectedIndex;
            
            if (comboDiskSleep.SelectedIndex == 0) c.DiskSleepTimeout = 30;
            else if (comboDiskSleep.SelectedIndex == 1) c.DiskSleepTimeout = 60;
            else if (comboDiskSleep.SelectedIndex == 2) c.DiskSleepTimeout = 300;
            else c.DiskSleepTimeout = 0;
            c.NvmeNoppme = chkNvmeNoppme.Checked;

            c.ProcAutoActivityWindow = (int)numProcAutoActivity.Value;
            c.CoreParkingThreshold = (int)numCoreParking.Value;
            c.ProcPerfIncreaseThreshold = (int)numProcPerfInc.Value;
            c.ProcPerfDecreaseThreshold = (int)numProcPerfDec.Value;
            c.CoreParkingIncreaseTime = (int)numCoreParkingIncTime.Value;
            c.CoreParkingDecreasePolicy = (int)numCoreParkingDec.Value;
            c.AutonomousHwp = (int)numAutoHwp.Value;
            c.IntelGraphicsPowerPlan = (int)numIntelGraphics.Value;
            c.HibernateAfterSleep = (int)numHibernate.Value;

            c.DisableBloatware = chkDisableBloatware.Checked;

            OsOptimizationsManager.Save();
            OsOptimizationsManager.ApplyAll();
            
            MessageBox.Show("OS Power settings successfully saved and injected into Windows.", "Optimizations Applied", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
