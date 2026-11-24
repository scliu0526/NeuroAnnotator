using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class AppearanceDialog : Form
    {
        private readonly ThemeButton apply = new ThemeButton { Name = "applyAppearance", Text = "套用", Primary = true, DialogResult = DialogResult.OK };
        private readonly ThemeButton cancel = new ThemeButton { Name = "cancelAppearance", Text = "取消", DialogResult = DialogResult.Cancel };

        internal AppearanceDialog(UiTheme current)
        {
            Text = "外觀設定";
            ClientSize = new Size(660, 218);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;

            var choices = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(13, 5, 13, 10) };
            foreach (UiTheme theme in UiTheme.Choices)
            {
                choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / UiTheme.Choices.Length));
                var card = new ThemeCard(theme) { Margin = new Padding(7), Dock = DockStyle.Fill };
                card.CheckedChanged += (sender, args) =>
                {
                    if (card.Checked) PreviewTheme(theme);
                };
                choices.Controls.Add(card);
                if (ReferenceEquals(current, theme)) card.Checked = true;
            }

            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 55, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(13, 6, 13, 8) };
            apply.Size = cancel.Size = new Size(90, 34);
            actions.Controls.Add(cancel);
            actions.Controls.Add(apply);
            Controls.Add(choices);
            Controls.Add(actions);
            AcceptButton = apply;
            CancelButton = cancel;
            PreviewTheme(current);
        }

        internal UiTheme Selection { get; private set; }

        private void PreviewTheme(UiTheme theme)
        {
            Selection = theme;
            theme.ColorSurface(this, theme.Background);
            apply.ApplyTheme(theme);
            cancel.ApplyTheme(theme);
        }

        private sealed class ThemeCard : RadioButton
        {
            private readonly UiTheme sample;

            internal ThemeCard(UiTheme theme)
            {
                sample = theme;
                Name = theme.Key;
                Text = theme.Name;
                AccessibleName = theme.Name;
            }

            protected override void OnCheckedChanged(System.EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Rectangle bounds = ClientRectangle;
                int padding = 10 * DeviceDpi / 96;
                int icon = 19 * DeviceDpi / 96;
                UiTheme.Fill(e.Graphics, sample.Panel, bounds);
                using (var outline = new Pen(Checked || Focused ? sample.Focus : sample.Border, Checked ? 2f : 1f))
                    e.Graphics.DrawRectangle(outline, 1, 1, bounds.Width - 3, bounds.Height - 3);
                TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(padding, padding, bounds.Width - 2 * padding, icon + 3),
                    sample.Text, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                int swatchY = 3 * padding + icon;
                int swatchWidth = (bounds.Width - 4 * padding) / 3;
                Color[] colors = { sample.Background, sample.Accent, sample.Input };
                for (int index = 0; index < colors.Length; index++)
                    UiTheme.Fill(e.Graphics, colors[index], new Rectangle(padding + index * (swatchWidth + padding), swatchY, swatchWidth, 3 * padding));
                if (Checked)
                    UiGlyphs.Draw(e.Graphics, UiGlyph.Check, new Rectangle(bounds.Right - padding - icon, bounds.Bottom - padding - icon, icon, icon), sample.Focus);
            }
        }
    }
}
