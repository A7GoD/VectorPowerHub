using System;
using System.Drawing;
using System.Windows.Forms;
using Hub = VectorPowerHub.VectorPowerHubForm;

namespace VectorPowerHub {
    // A profile row has two independent, keyboard-accessible actions.
    internal sealed class ProfileCard : Panel {
        private readonly Label title, description;
        private readonly CheckBox gaming, desktop;
        internal const int GamingOffset = 250, IdleOffset = 144;
        private readonly Color accent;
        public bool IsActive, IsDesignatedGamingProfile, IsDesignatedIdleProfile;

        public ProfileCard(string name, string detail, Color color, string idleName,
                           EventHandler selectGame, EventHandler selectDesktop) {
            DoubleBuffered = ResizeRedraw = true;
            accent = color;
            title = new Label {
                Text = name, UseMnemonic = false, AutoEllipsis = true, ForeColor = Hub.ColorTextWhite,
                Font = HubFont.Text(2, true)
            };
            description = new Label {
                Text = detail, UseMnemonic = false, AutoEllipsis = true, ForeColor = Hub.ColorTextDim,
                Font = HubFont.Text()
            };
            gaming = Choice("Gaming: " + name);
            desktop = Choice("Idle: " + idleName);
            if (idleName != name) desktop.Text = idleName;
            gaming.Click += selectGame;
            desktop.Click += selectDesktop;
            foreach (Control target in new Control[] { this, title, description }) {
                target.Cursor = Cursors.Hand;
                target.Click += selectGame;
            }
            Controls.AddRange(new Control[] { title, description, gaming, desktop });
            RefreshSelection();
        }

        private static CheckBox Choice(string name) {
            // Selection follows the saved target, never a transient unchecked state.
            return new CheckBox {
                AccessibleName = name, AutoCheck = false, AutoSize = false,
                CheckAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0), Cursor = Cursors.Hand,
                Font = HubFont.Text(-1), ForeColor = Hub.ColorTextDim, UseMnemonic = false
            };
        }

        internal void RefreshSelection() {
            BackColor = IsActive ? Hub.ColorCardSelected : Hub.ColorCardBg;
            title.ForeColor = IsActive ? accent : Hub.ColorTextWhite;
            gaming.Checked = IsDesignatedGamingProfile;
            desktop.Checked = IsDesignatedIdleProfile;
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            if (desktop == null) return;
            int y = (Height - 36) / 2;
            desktop.SetBounds(Width - IdleOffset - 20, y - 4, IdleOffset + 16, 44);
            gaming.SetBounds(Width - GamingOffset - 20, y - 4, 44, 44);
            title.SetBounds(18, y - 10, gaming.Left - 30, 29);
            description.SetBounds(18, y + 19, gaming.Left - 30, 27);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if (IsActive) using (var brush = new SolidBrush(accent))
                e.Graphics.FillRectangle(brush, 0, 12, 4, Height - 24);
        }
    }
}
