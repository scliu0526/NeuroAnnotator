using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class ThemeButton : Button
    {
        private bool hovering;
        private bool pressing;
        private bool suppressFocusCue;
        private UiTheme theme = UiTheme.GraphiteBlue;

        internal UiGlyph Glyph { get; set; }
        internal bool Primary { get; set; }
        internal bool Destructive { get; set; }
        internal bool ShowBorder { get; set; } = true;
        internal int GlyphSize { get; set; } = 20;
        internal float TextSize { get; set; }
        internal bool ShowSeparator { get; set; }
        internal bool UseParentSurface { get; set; }
        internal bool OverlayOnCanvas { get; set; }
        internal bool CenterContent { get; set; }
        internal int ContentInset { get; set; }
        internal int GlyphTextGap { get; set; } = 9;
        internal Color? RestingBackground { get; set; }
        internal Color? RestingBorder { get; set; }
        internal Color? RestingForeground { get; set; }
        internal Color? DisabledBackground { get; set; }

        internal void ApplyTheme(UiTheme value)
        {
            theme = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle bounds = ClientRectangle;
            Color background = !Enabled ? DisabledBackground ?? (UseParentSurface ? theme.Background : theme.Disabled)
                : pressing ? theme.Pressed : hovering ? theme.Hover : RestingBackground ?? (Primary ? theme.Accent : UseParentSurface ? theme.Background : theme.Panel);
            if (OverlayOnCanvas && theme == UiTheme.MistWhiteBlue && !Enabled) background = Color.FromArgb(158, 160, 163);
            Color foreground = !Enabled ? theme.DisabledText : RestingForeground ?? (Primary && !hovering && !pressing ? theme.AccentText : theme.Text);
            bool outline = ShowBorder || (theme == UiTheme.MistWhiteBlue && !UseParentSurface);
            if (outline && bounds.Width > 1 && bounds.Height > 1)
            {
                UiTheme.Fill(e.Graphics, Parent?.BackColor ?? theme.Background, bounds);
                var frame = new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1);
                int radius = (theme == UiTheme.MistWhiteBlue ? 8 : 5) * DeviceDpi / 96;
                SmoothingMode smoothing = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = UiTheme.RoundedFrame(frame, radius))
                using (var fill = new SolidBrush(background))
                using (var edge = new Pen(Enabled ? RestingBorder ?? (Primary ? theme.Focus : theme.Border) : DisabledBackground.HasValue ? theme.DisabledText : theme.Border))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(edge, path);
                }
                e.Graphics.SmoothingMode = smoothing;
            }
            else UiTheme.Fill(e.Graphics, background, bounds);
            if (Focused && !suppressFocusCue && bounds.Width > 7 && bounds.Height > 7)
            {
                using (var pen = new Pen(theme.Focus, 2f))
                    e.Graphics.DrawRectangle(pen, 3, 3, bounds.Width - 7, bounds.Height - 7);
            }
            if (ShowSeparator && bounds.Height > 20)
                using (var separator = new Pen(theme.Border))
                    e.Graphics.DrawLine(separator, bounds.Right - 1, 11, bounds.Right - 1, bounds.Bottom - 11);
            int iconSize = GlyphSize * DeviceDpi / 96;
            int inset = 9 * DeviceDpi / 96;
            int glyphWidth = Glyph == UiGlyph.None ? 0 : iconSize + GlyphTextGap * DeviceDpi / 96;
            using var sizedFont = TextSize > 0 ? new Font(Font.FontFamily, TextSize) : null;
            Font font = sizedFont ?? Font;
            int textWidth = CenterContent ? TextRenderer.MeasureText(Text, font, Size.Empty, TextFormatFlags.NoPadding).Width : 0;
            int start = ContentInset > 0 ? ContentInset * DeviceDpi / 96 : CenterContent ? System.Math.Max(inset, (bounds.Width - glyphWidth - textWidth) / 2) : inset;
            Graphics graphics = e.Graphics;
            if (Glyph != UiGlyph.None)
                UiGlyphs.Draw(graphics, Glyph,
                    new Rectangle(Text.Length == 0 ? (bounds.Width - iconSize) / 2 : start, (bounds.Height - iconSize) / 2, iconSize, iconSize),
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
                    graphics.DrawImage(Image, iconBounds, 0, 0, Image.Width, Image.Height, GraphicsUnit.Pixel, tint);
                }
            }
            if (Text.Length == 0) return;
            int textStart = start + glyphWidth;
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (CenterContent) flags |= TextFormatFlags.NoPadding;
            TextRenderer.DrawText(graphics, Text, font, new Rectangle(textStart, 0, System.Math.Max(0, bounds.Width - textStart - inset), bounds.Height), foreground, flags);
        }

        protected override void OnMouseEnter(System.EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(System.EventArgs e) { hovering = false; pressing = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { suppressFocusCue = true; pressing = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressing = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressing = true; Invalidate(); } base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { pressing = false; Invalidate(); } base.OnKeyUp(e); }
        protected override void OnLostFocus(System.EventArgs e) { pressing = false; suppressFocusCue = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnGotFocus(System.EventArgs e) { if (!hovering) suppressFocusCue = false; Invalidate(); base.OnGotFocus(e); }
    }
}
