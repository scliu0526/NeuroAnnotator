using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    internal sealed class AnnotationNameDialog : Form
    {
        private readonly UiTheme theme;
        private readonly Panel caption;
        private readonly Panel inputFrame;
        private readonly TextBox input;
        private readonly FlowLayoutPanel footer;
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 13F);

        internal AnnotationNameDialog(UiTheme theme, string title, string prompt, bool deleting)
        {
            this.theme = theme;
            Text = title;
            Font = dialogFont;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, deleting ? 262 : 280);
            theme.ColorSurface(this, theme.Background);

            caption = new Panel { Dock = DockStyle.Top, Height = 34, Name = "caption", Padding = new Padding(0, 0, 0, 1) };
            var close = new ThemeButton
            {
                Name = "closeDialog", AccessibleName = Strings.Cancel, Dock = DockStyle.Right, Width = 42,
                Glyph = UiGlyph.Close, UseParentSurface = true, ShowBorder = false, TabStop = false,
                DialogResult = DialogResult.Cancel
            };
            close.ApplyTheme(theme);
            caption.Controls.Add(close);
            caption.Paint += PaintCaption;
            caption.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(this, caption.PointToScreen(args.Location));
            };

            var label = new Label { Text = prompt, Bounds = new Rectangle(22, 52, 516, 26), UseMnemonic = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            inputFrame = new Panel
            {
                Bounds = new Rectangle(20, 83, 520, 36), Name = "nameFrame", BackColor = theme.Input,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            input = new TextBox
            {
                Name = "name", AccessibleName = prompt,
                BorderStyle = BorderStyle.None, Bounds = new Rectangle(11, 7, 498, 24), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            theme.ColorSurface(input, theme.Input);
            inputFrame.Controls.Add(input);
            inputFrame.Paint += PaintInputFrame;
            input.GotFocus += (sender, args) => inputFrame.Invalidate();
            input.LostFocus += (sender, args) => inputFrame.Invalidate();
            inputFrame.Click += (sender, args) => input.Focus();

            footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Size = new Size(560, 68), Name = "footer",
                FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 13, 10, 0)
            };
            footer.Paint += (sender, args) => DrawDivider(args.Graphics, footer.Width, 0);
            var cancel = new ThemeButton
            {
                Name = "cancelButton", Text = Strings.Cancel, CenterContent = true,
                Size = new Size(deleting ? 95 : 103, 40), Margin = Padding.Empty, DialogResult = DialogResult.Cancel
            };
            var confirm = new ThemeButton
            {
                Name = "confirmButton", Text = deleting ? "刪除" : Strings.Ok, CenterContent = true,
                Size = new Size(deleting ? 115 : 104, 40), Margin = new Padding(8, 0, 0, 0), DialogResult = DialogResult.OK,
                Primary = !deleting, Destructive = deleting, Glyph = deleting ? UiGlyph.Delete : UiGlyph.None, TabIndex = 1
            };
            cancel.ApplyTheme(theme);
            confirm.ApplyTheme(theme);
            cancel.RestingBorder = theme.Muted;
            if (deleting)
            {
                confirm.RestingBorder = theme.Danger;
                confirm.RestingBackground = Color.FromArgb((theme.Panel.R * 6 + theme.Danger.R) / 7,
                    (theme.Panel.G * 6 + theme.Danger.G) / 7, (theme.Panel.B * 6 + theme.Danger.B) / 7);
            }
            else if (theme == UiTheme.GraphiteBlue) confirm.RestingBackground = theme.Focus;
            footer.Controls.AddRange(new Control[] { confirm, cancel });
            Controls.AddRange(new Control[] { inputFrame, label, caption, footer });
            AcceptButton = confirm;
            CancelButton = cancel;
            ActiveControl = input;
            ResumeLayout();
        }

        internal string EnteredName => input.Text;

        protected override void OnLoad(EventArgs args)
        {
            Rectangle area = Screen.FromControl(Owner ?? this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
            base.OnLoad(args);
        }

        private int ScaleLogical(int value) => value * DeviceDpi / 96;

        private void PaintCaption(object sender, PaintEventArgs args)
        {
            int icon = ScaleLogical(22);
            int left = ScaleLogical(12);
            UiGlyphs.Draw(args.Graphics, UiGlyph.Brand, new Rectangle(left, (caption.Height - icon) / 2, icon, icon), theme.Focus);
            TextRenderer.DrawText(args.Graphics, Text, Font, new Rectangle(ScaleLogical(42), 0, caption.Width - ScaleLogical(90), caption.Height),
                theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawDivider(args.Graphics, caption.Width, caption.Height - 1);
        }

        private void PaintInputFrame(object sender, PaintEventArgs args)
        {
            var bounds = new Rectangle(1, 1, inputFrame.Width - 3, inputFrame.Height - 3);
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var frame = UiTheme.RoundedFrame(bounds, ScaleLogical(5)))
            using (var outline = new Pen(input.Focused ? theme.Focus : theme.Border, ScaleLogical(input.Focused ? 2 : 1)))
                args.Graphics.DrawPath(outline, frame);
        }

        private void DrawDivider(Graphics graphics, int width, int y)
        {
            using (var border = new Pen(theme.Border))
                graphics.DrawLine(border, 0, y, width, y);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) dialogFont.Dispose();
        }
    }
}
