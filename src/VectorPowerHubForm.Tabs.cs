using System;
using System.Drawing;
using System.Windows.Forms;

namespace VectorPowerHub {
    public partial class VectorPowerHubForm {
        private readonly Panel viewport = new Panel { AutoScroll = true };
        private readonly TelemetryHistory history = new TelemetryHistory();
        private GlowButton[] tabs;

        private void InitializeInterface() {
            lblSubtitle = new Label {
                Text = sysCpu + "    \u00b7    " + sysGpu, AutoEllipsis = true, UseMnemonic = false,
                Font = HubFont.Text(1, true),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = ColorTextDim
            };
            lblProfileBadge = new Label {
                Font = HubFont.Text(0, true),
                TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true
            };
            telemetry = new TelemetryPanel();
            panelTabStrip = new Panel();
            Controls.AddRange(new Control[] { lblSubtitle, lblProfileBadge, telemetry, panelTabStrip, viewport });

            btnTabProfiles = NavigationButton("Profiles", (s, e) => SwitchTab(0));
            btnTabBenchmark = NavigationButton("Benchmark", (s, e) => SwitchTab(1));
            btnTabTopology = NavigationButton("CPU topology", (s, e) => SwitchTab(2));
            tabs = new[] { btnTabProfiles, btnTabBenchmark, btnTabTopology };
            btnTabOptimizations = NavigationButton("OS tweaks", (s, e) => {
                if (optimForm == null || optimForm.IsDisposed) optimForm = new VectorPowerHubOsOptimizationsForm();
                ShowTool(optimForm);
            });
            btnTabTrends = NavigationButton("Live trends", (s, e) => {
                if (graphForm == null || graphForm.IsDisposed) graphForm = new VectorPowerHubGraphForm();
                ShowTool(graphForm);
            });
            btnToggleAutoSwitch = NavigationButton("Auto-switch", (s, e) => ToggleAutoProfileSwitching());
            BuildProfilesView();
            BuildViewsAndFooter();
            topologyControl.History = history;
            Controls.Add(history);
            foreach (Control panel in new Control[] { panelCustomTuner, panelBenchmarkView, panelTopologyTuningDrawer }) {
                foreach (Control field in panel.Controls) {
                    if (field is Label || field is ComboBox || field is CheckBox)
                        field.Font = HubFont.Text(field == lblBenchHeader || field == lblTunerTitle ? 2 : -1,
                            field.Font.Bold);
                    var combo = field as ComboBox;
                    if (combo != null) {
                        combo.FlatStyle = FlatStyle.Flat;
                        combo.DrawMode = DrawMode.OwnerDrawFixed;
                        combo.ItemHeight = 24;
                        combo.DrawItem += DrawChoice;
                    }
                }
            }
            viewport.Controls.AddRange(new Control[] { panelProfilesView, panelBenchmarkView, panelTopologyView });
            panelCustomTuner.AutoScroll = true;
            SelectView(0);
        }

        private static void DrawChoice(object sender, DrawItemEventArgs e) {
            var combo = (ComboBox)sender;
            int index = e.Index < 0 ? combo.SelectedIndex : e.Index;
            if (index < 0 || index >= combo.Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var fill = new SolidBrush(selected ? ColorBorderHighlight : ColorCardBg))
                e.Graphics.FillRectangle(fill, e.Bounds);
            TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[index]), combo.Font, e.Bounds,
                ColorTextWhite, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }

        private static void ShowTool(Form tool) {
            if (tool.WindowState == FormWindowState.Minimized) tool.WindowState = FormWindowState.Normal;
            tool.Show();
            tool.Activate();
        }

        private GlowButton NavigationButton(string caption, EventHandler action) {
            var button = new GlowButton { Text = caption };
            button.Click += action;
            panelTabStrip.Controls.Add(button);
            return button;
        }

        private void SelectView(int index) {
            currentTabIndex = index;
            for (int i = 0; i < tabs.Length; i++) {
                tabs[i].ButtonColor = i == index ? ColorCardSelected : ColorBgMain;
                tabs[i].TextColor = i == index ? ColorAccentBlue : ColorTextWhite;
                tabs[i].BorderColor = i == index ? ColorAccentBlue : ColorBgMain;
                tabs[i].Invalidate();
            }
            viewport.AutoScrollPosition = Point.Empty;
            panelProfilesView.Visible = index == 0;
            panelBenchmarkView.Visible = index == 1;
            panelTopologyView.Visible = index == 2;
            btnOpenTuner.Visible = index == 0;
            if (index != 0 && panelCustomTuner.Visible) ToggleCustomTuner();
            PerformResponsiveLayout();
        }

        private void SwitchTab(int index) {
            if (index < 0 || index >= tabs.Length || currentTabIndex == index) return;
            SelectView(index);
            try { PowerCoreEngine.SaveGuiSettingsOnly(startMinimizedToTray, index); } catch { }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            if (panelCustomTuner != null && panelCustomTuner.Visible && keyData == Keys.Escape) {
                ToggleCustomTuner();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Tab) || keyData == (Keys.Control | Keys.Shift | Keys.Tab)) {
                SwitchTab((currentTabIndex + ((keyData & Keys.Shift) == 0 ? 1 : 2)) % tabs.Length);
                tabs[currentTabIndex].Focus();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
