using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class AppearanceDialog : Form
    {
        private readonly ThemeButton apply = new ThemeButton { Name = "applyAppearance", Text = "套用", Primary = true, CenterContent = true, DialogResult = DialogResult.OK };
        private readonly ThemeButton cancel = new ThemeButton { Name = "cancelAppearance", Text = "取消", CenterContent = true, DialogResult = DialogResult.Cancel };
        private readonly ThemeButton dismiss = new ThemeButton { AccessibleName = "關閉", Glyph = UiGlyph.Close, GlyphSize = 29, ShowBorder = false, UseParentSurface = true, Dock = DockStyle.Right, DialogResult = DialogResult.Cancel };
        private readonly Panel title = new Panel { Dock = DockStyle.Top };
        private readonly Label prompt = new Label { Text = "選擇 NeuroAnnotator 的外觀風格。", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TableLayoutPanel choices = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        private readonly FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft };
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 12F);
        private Font promptFont;
        private UiTheme shell = UiTheme.GraphiteBlue;
        private readonly AppearancePreference preference;
        private readonly bool firstSelection;

        internal AppearanceDialog(UiTheme current, AppearancePreference preference = null)
        {
            this.preference = preference;
            firstSelection = current == null;
            Text = firstSelection ? "選擇 NeuroAnnotator 外觀" : "外觀設定";
            ClientSize = new Size(1000, 562);
            StartPosition = firstSelection ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = dialogFont;

            title.Controls.Add(dismiss);
            title.Paint += DrawTitle;
            title.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(this, title.PointToScreen(args.Location));
            };
            actions.Controls.Add(apply);
            if (firstSelection)
            {
                prompt.Text = "選擇一種風格開始使用 NeuroAnnotator。";
                apply.Text = "開始使用";
                apply.Enabled = false;
                dismiss.TabStop = false;
            }
            else
            {
                actions.Controls.Add(cancel);
            }
            foreach (UiTheme theme in UiTheme.Choices)
            {
                choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / UiTheme.Choices.Length));
                var card = new ThemeCard(theme, firstSelection) { Margin = new Padding(5, 7, 5, 7), Dock = DockStyle.Fill, TabStop = !firstSelection };
                card.CheckedChanged += (sender, args) =>
                {
                    if (card.Checked) PreviewTheme(theme);
                };
                choices.Controls.Add(card);
                if (ReferenceEquals(current, theme)) card.Checked = true;
            }

            Controls.Add(choices);
            Controls.Add(prompt);
            Controls.Add(title);
            Controls.Add(actions);
            AcceptButton = apply;
            CancelButton = firstSelection ? dismiss : cancel;
            actions.Paint += DrawActionEdge;
            SizeDialogContent();
            if (firstSelection) ApplyShell(shell);
            else PreviewTheme(current);
        }

        internal UiTheme Selection { get; private set; }

        private void PreviewTheme(UiTheme theme)
        {
            Selection = theme;
            apply.Enabled = true;
            ApplyShell(theme);
        }

        private void ApplyShell(UiTheme theme)
        {
            shell = theme;
            Color background = theme == UiTheme.GraphiteBlue ? Color.FromArgb(16, 28, 40) : theme.Background;
            theme.ColorSurface(this, background);
            foreach (Control surface in new Control[] { title, prompt, actions, choices }) theme.ColorSurface(surface, background);
            apply.RestingBackground = theme == UiTheme.HighContrast ? background : ConfirmColor(theme);
            apply.RestingForeground = Color.White;
            apply.RestingBorder = ConfirmColor(theme);
            dismiss.RestingBackground = background;
            apply.ApplyTheme(theme);
            cancel.ApplyTheme(theme);
            dismiss.ApplyTheme(theme);
            foreach (ThemeCard card in choices.Controls.OfType<ThemeCard>()) card.ApplyShell(theme);
        }

        private static Color ConfirmColor(UiTheme theme) =>
            theme == UiTheme.GraphiteBlue ? Color.FromArgb(37, 138, 254) : theme.Accent;

        protected override void OnShown(EventArgs e)
        {
            Rectangle area = Screen.FromControl(Owner ?? this).WorkingArea;
            int width = Math.Min(920 * DeviceDpi / 96, Math.Min(Owner?.Width ?? area.Width, area.Width - 16));
            int height = Math.Min(width * 941 / 1672, area.Height - 16);
            ClientSize = new Size(width, height);
            Left = area.Left + (area.Width - Width) / 2;
            Top = area.Top + (area.Height - Height) / 2;
            SizeDialogContent();
            if (firstSelection)
            {
                choices.Controls[0].TabStop = true;
                dismiss.TabStop = true;
            }
            base.OnShown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || DialogResult != DialogResult.OK || preference == null) return;

            try { preference.Save(Selection); }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                DialogResult = DialogResult.None;
                e.Cancel = true;
                MessageBox.Show(this, "無法儲存外觀偏好。請確認 Windows 使用者設定目錄可寫入後再試一次。",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SizeDialogContent()
        {
            float scale = ClientSize.Width / 1672F;
            title.Height = Math.Max(34, (int)(69 * scale));
            title.Padding = new Padding(0, 0, 0, 1);
            int baselinePrompt = Math.Max(55, (int)(140 * scale));
            prompt.Height = baselinePrompt;
            prompt.Padding = new Padding((int)(47 * scale), 0, 0, 0);
            actions.Height = Math.Max(58, (int)(123 * scale));
            actions.Padding = new Padding(8, (int)(20 * scale), (int)(10 * scale), 0);
            choices.Padding = new Padding((int)(10 * scale), 0, (int)(10 * scale), (int)(73 * scale));
            apply.Size = new Size(Math.Max(94, (int)((firstSelection ? 269 : 247) * scale)), Math.Max(36, (int)(76 * scale)));
            cancel.Size = apply.Size;
            apply.TextSize = cancel.TextSize = Math.Max(12F, 24F * scale);
            dismiss.Width = Math.Max(36, (int)(83 * scale));
            Font previousFont = promptFont;
            prompt.Font = promptFont = new Font(Font.FontFamily, Math.Max(13F, 23F * scale));
            previousFont?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            if (firstSelection) cancel.Dispose();
            promptFont?.Dispose();
            dialogFont.Dispose();
        }

        private void DrawTitle(object sender, PaintEventArgs e)
        {
            int icon = title.Height * 3 / 5;
            int left = title.Height * 2 / 5;
            UiGlyphs.Draw(e.Graphics, UiGlyph.Brand, new Rectangle(left, (title.Height - icon) / 2, icon, icon), shell.Focus);
            using (var font = new Font(Font.FontFamily, Math.Max(14F, 23F * ClientSize.Width / 1672F)))
                TextRenderer.DrawText(e.Graphics, Text, font, new Rectangle(left + icon + 12, 0, title.Width / 2, title.Height),
                    shell.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            using (var line = new Pen(shell.Border)) e.Graphics.DrawLine(line, 0, title.Height - 1, title.Width, title.Height - 1);
        }

        private void DrawActionEdge(object sender, PaintEventArgs e)
        {
            using (var line = new Pen(shell.Border)) e.Graphics.DrawLine(line, 0, 0, actions.Width, 0);
        }

        private sealed class ThemeCard : RadioButton
        {
            private readonly UiTheme sample;
            private readonly bool requireActivation;
            private UiTheme shell = UiTheme.GraphiteBlue;
            private bool entering;

            internal ThemeCard(UiTheme theme, bool requireActivation)
            {
                sample = theme;
                this.requireActivation = requireActivation;
                Name = theme.Key;
                Text = theme.Name;
                AccessibleName = theme.Name;
            }

            protected override void OnCheckedChanged(System.EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

            protected override void OnEnter(EventArgs e)
            {
                entering = true;
                try { base.OnEnter(e); }
                finally { entering = false; }
            }

            protected override void OnClick(EventArgs e)
            {
                // WinForms 進入單選控制項時可能自行觸發 Click。首次選擇須由使用者操作。
                if (!requireActivation || !entering) base.OnClick(e);
            }

            internal void ApplyShell(UiTheme current)
            {
                shell = current;
                BackColor = Parent?.BackColor ?? current.Background;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width <= 2 || Height <= 2) return;
                Graphics graphics = e.Graphics;
                GraphicsState state = graphics.Save();
                try
                {
                    graphics.Clear(BackColor);
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.ScaleTransform(Width / 540F, Height / 520F);
                    Color sampleBackground = sample == UiTheme.GraphiteBlue ? Color.FromArgb(21, 33, 45) :
                        sample == UiTheme.MistWhiteBlue ? Color.FromArgb(238, 241, 246) : Color.FromArgb(16, 17, 19);
                    Color sampleText = sample == UiTheme.GraphiteBlue ? sample.Muted : sample.Text;
                    Color selectedBackground = sample == UiTheme.GraphiteBlue ? Color.FromArgb(29, 45, 58) :
                        sample == UiTheme.MistWhiteBlue ? sample.Selection : sampleBackground;
                    DrawCardSurface(graphics, BackColor, Checked || Focused ? ConfirmColor(shell) : shell.Border, new Rectangle(2, 2, 536, 516), 22, 3F);
                    DrawCardSurface(graphics, sampleBackground, sampleBackground, new Rectangle(17, 26, 506, 392), 20, 1F);
                    DrawCardSurface(graphics, sampleText, sampleText, new Rectangle(72, 91, 235, 22), 11, 1F);
                    DrawCardSurface(graphics, sampleText, sampleText, new Rectangle(72, 137, 165, 20), 10, 1F);
                    DrawCardSurface(graphics, sampleBackground, sampleText, new Rectangle(371, 73, 105, 104), 16, 4F);
                    using (var pointer = new SolidBrush(sample.Text))
                        graphics.FillPolygon(pointer, new[] { new Point(412, 101), new Point(412, 143), new Point(425, 132), new Point(438, 151), new Point(446, 146), new Point(435, 128), new Point(449, 126) });
                    Color sampleAccent = sample == UiTheme.GraphiteBlue ? Color.FromArgb(57, 174, 254) :
                        sample == UiTheme.MistWhiteBlue ? Color.FromArgb(10, 69, 173) : Color.FromArgb(255, 218, 59);
                    DrawCardSurface(graphics, selectedBackground, sampleAccent, new Rectangle(51, 211, 440, 82), 19, 6F);
                    DrawCheck(graphics, sample == UiTheme.MistWhiteBlue ? sampleAccent : Color.White, 94, 237, 39, 28, 7F);
                    DrawCardSurface(graphics, sampleText, sampleText, new Rectangle(165, 244, 214, 19), 10, 1F);
                    Color[] swatches = { sampleAccent, sample.DisabledText,
                        sample == UiTheme.MistWhiteBlue ? Color.FromArgb(189, 195, 207) : sample.Text };
                    for (int index = 0; index < swatches.Length; index++)
                        DrawCardSurface(graphics, swatches[index], swatches[index], new Rectangle(71 + index * 82, 329, 60, 56), 11, 1F);
                    using (var font = new Font(Font.FontFamily, 35F, GraphicsUnit.Pixel))
                    using (var text = new SolidBrush(shell.Text))
                        graphics.DrawString(Text, font, text, 28, 439);
                    if (Checked)
                    {
                        using (var fill = new SolidBrush(ConfirmColor(shell))) graphics.FillEllipse(fill, 467, 440, 48, 48);
                        DrawCheck(graphics, shell.AccentText, 479, 454, 24, 16, 4F);
                    }
                }
                finally { graphics.Restore(state); }
            }

            private static void DrawCheck(Graphics graphics, Color color, int x, int y, int width, int height, float thickness)
            {
                using (var pen = new Pen(color, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    graphics.DrawLines(pen, new[] { new Point(x, y + height / 2), new Point(x + width / 3, y + height), new Point(x + width, y) });
            }

            private static void DrawCardSurface(Graphics graphics, Color fill, Color outline, Rectangle bounds, int radius, float lineWidth)
            {
                using (GraphicsPath path = UiTheme.RoundedFrame(bounds, radius))
                using (var brush = new SolidBrush(fill))
                using (var pen = new Pen(outline, lineWidth))
                {
                    graphics.FillPath(brush, path);
                    graphics.DrawPath(pen, path);
                }
            }
        }
    }
}
