using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TASK3_GUI
{
    /// <summary>
    /// Base WinForms class providing consistent KiwiBank corporate branding,
    /// header banner, logo emblem, color palette, and typography across all application forms.
    /// </summary>
    public class BaseForm : Form
    {
        protected static readonly Color BrandTeal = Color.FromArgb(0, 105, 92);
        protected static readonly Color BrandTealDark = Color.FromArgb(0, 77, 64);
        protected static readonly Color BrandTealLight = Color.FromArgb(224, 242, 241);
        protected static readonly Color BrandAccent = Color.FromArgb(0, 137, 123);
        protected static readonly Color BrandBackground = Color.FromArgb(240, 244, 248);
        protected static readonly Color BrandSlate = Color.FromArgb(120, 144, 156);
        protected static readonly Color BrandDanger = Color.FromArgb(198, 40, 40);
        protected static readonly Color BrandBlue = Color.FromArgb(21, 101, 192);

        protected Panel pnlHeader = null!;
        protected Panel pnlLogo = null!;
        protected Label lblBankName = null!;
        protected Label lblSubtitle = null!;

        /// <summary>
        /// Gets or sets the subtitle displayed next to the KiwiBank logo in the header bar.
        /// </summary>
        protected string HeaderSubtitle
        {
            get => lblSubtitle.Text;
            set => lblSubtitle.Text = value;
        }

        public BaseForm()
        {
            InitializeBaseBranding();
        }

        private void InitializeBaseBranding()
        {
            this.BackColor = BrandBackground;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            pnlHeader = new Panel
            {
                BackColor = BrandTeal,
                Dock = DockStyle.Top,
                Height = 65,
                Name = "pnlHeader"
            };

            pnlLogo = new Panel
            {
                BackColor = Color.White,
                Location = new Point(16, 13),
                Size = new Size(38, 38),
                Name = "pnlLogo"
            };
            pnlLogo.Paint += PnlLogo_Paint;

            lblBankName = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.White,
                Location = new Point(62, 12),
                Name = "lblBankName",
                Text = "KiwiBank"
            };

            lblSubtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = BrandTealLight,
                Location = new Point(205, 24),
                Name = "lblSubtitle",
                Text = "| Banking Management System"
            };

            pnlHeader.Controls.Add(pnlLogo);
            pnlHeader.Controls.Add(lblBankName);
            pnlHeader.Controls.Add(lblSubtitle);
            this.Controls.Add(pnlHeader);
        }

        private void PnlLogo_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(BrandTeal);
            using var font = new Font("Segoe UI", 12F, FontStyle.Bold);
            var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            e.Graphics.DrawString("KB", font, brush, new RectangleF(0, 0, pnlLogo.Width, pnlLogo.Height), sf);
        }

        /// <summary>
        /// Applies consistent flat corporate styling to an action button.
        /// </summary>
        protected void StyleActionButton(Button button, Color backColor)
        {
            button.BackColor = backColor;
            button.ForeColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
        }
    }
}
