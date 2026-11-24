using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class ThemeButton : Button
    {
        private bool hovering;
        private bool pressing;
        private UiTheme theme = UiTheme.GraphiteBlue;

        internal UiGlyph Glyph { get; set; }
        internal bool Primary { get; set; }
        internal bool Destructive { get; set; }

        internal void ApplyTheme(UiTheme value)
        {
            theme = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle bounds = ClientRectangle;
            Color background = !Enabled ? theme.Disabled
                : pressing ? theme.Pressed : hovering ? theme.Hover : Primary ? theme.Accent : theme.Panel;
            Color foreground = !Enabled ? theme.DisabledText : Primary && !hovering && !pressing ? theme.AccentText : theme.Text;
            UiTheme.Fill(e.Graphics, background, bounds);
            if (bounds.Width > 1 && bounds.Height > 1)
            {
                using (var pen = new Pen(Enabled && Primary ? theme.Focus : theme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, bounds.Width - 1, bounds.Height - 1);
            }
            if (Focused && bounds.Width > 7 && bounds.Height > 7)
            {
                using (var pen = new Pen(theme.Focus, 2f))
                    e.Graphics.DrawRectangle(pen, 3, 3, bounds.Width - 7, bounds.Height - 7);
            }
            int iconSize = 20 * DeviceDpi / 96;
            int inset = 9 * DeviceDpi / 96;
            if (Glyph != UiGlyph.None)
                UiGlyphs.Draw(e.Graphics, Glyph,
                    new Rectangle(Text.Length == 0 ? (bounds.Width - iconSize) / 2 : inset, (bounds.Height - iconSize) / 2, iconSize, iconSize),
                    Enabled && Destructive ? theme.Danger : foreground);
            else if (Image != null)
            {
                Rectangle iconBounds = new Rectangle((bounds.Width - iconSize) / 2, (bounds.Height - iconSize) / 2, iconSize, iconSize);
                using (var tint = new ImageAttributes())
                {
                    var matrix = new ColorMatrix(new[]
                    {
                        new float[5], new float[5], new float[5],
                        new[] { 0f, 0f, 0f, 1f, 0f },
                        new[] { foreground.R / 255f, foreground.G / 255f, foreground.B / 255f, 0f, 1f }
                    });
                    tint.SetColorMatrix(matrix);
                    e.Graphics.DrawImage(Image, iconBounds, 0, 0, Image.Width, Image.Height, GraphicsUnit.Pixel, tint);
                }
            }
            if (Text.Length == 0) return;
            int start = Glyph == UiGlyph.None ? inset : iconSize + 2 * inset;
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(start, 0, System.Math.Max(0, bounds.Width - start - inset), bounds.Height),
                foreground, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseEnter(System.EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(System.EventArgs e) { hovering = false; pressing = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressing = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressing = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressing = true; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressing = false; Invalidate(); } base.OnKeyUp(e); }
        protected override void OnLostFocus(System.EventArgs e) { pressing = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnGotFocus(System.EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    }
}
