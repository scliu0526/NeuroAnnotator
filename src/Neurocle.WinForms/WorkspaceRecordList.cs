using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    internal sealed class WorkspaceRecordList : ListBox
    {
        private UiTheme theme = UiTheme.GraphiteBlue;
        private UiGlyph rowGlyph;
        private readonly ToolTip fullRecord = new ToolTip();

        public WorkspaceRecordList()
        {
            BorderStyle = BorderStyle.None;
            DrawMode = DrawMode.OwnerDrawFixed;
            IntegralHeight = false;
        }

        internal void ApplyAppearance(UiTheme value, UiGlyph glyph)
        {
            theme = value;
            rowGlyph = glyph;
            theme.ColorSurface(this, theme.Background);
        }

        protected override void OnHandleCreated(EventArgs args)
        {
            base.OnHandleCreated(args);
            ItemHeight = 43 * DeviceDpi / 96;
        }

        protected override void OnDpiChangedAfterParent(EventArgs args)
        {
            base.OnDpiChangedAfterParent(args);
            ItemHeight = 43 * DeviceDpi / 96;
        }

        protected override void OnMouseMove(MouseEventArgs args)
        {
            base.OnMouseMove(args);
            string text = ClippedRecordText(IndexFromPoint(args.Location));
            if (fullRecord.GetToolTip(this) != text) fullRecord.SetToolTip(this, text);
        }

        protected override void OnMouseLeave(EventArgs args)
        {
            fullRecord.SetToolTip(this, string.Empty);
            base.OnMouseLeave(args);
        }

        protected override void OnSelectedIndexChanged(EventArgs args)
        {
            base.OnSelectedIndexChanged(args);
            if (!IsHandleCreated || Disposing || IsDisposed) return;
            fullRecord.Hide(this);
            fullRecord.SetToolTip(this, string.Empty);
            AccessibleDescription = SelectedItem == null ? string.Empty : GetItemText(SelectedItem);
            if (SelectedIndex < 0) return;
            string text = ClippedRecordText(SelectedIndex);
            if (text.Length > 0)
                fullRecord.Show(text, this, 12 * DeviceDpi / 96, GetItemRectangle(SelectedIndex).Bottom, 4500);
        }

        private string ClippedRecordText(int index)
        {
            if (index < 0 || index >= Items.Count) return string.Empty;
            string text = GetItemText(Items[index]);
            int available = ClientSize.Width - 62 * DeviceDpi / 96;
            return TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width > available ? text : string.Empty;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) fullRecord.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnDrawItem(DrawItemEventArgs args)
        {
            if (args.Index < 0 || args.Index >= Items.Count || args.Bounds.Width < 4) return;
            bool selected = (args.State & DrawItemState.Selected) != 0;
            Color foreground = selected ? theme.SelectionText : theme.Text;
            UiTheme.Fill(args.Graphics, theme.Background, args.Bounds);
            if (selected)
            {
                var selection = new Rectangle(args.Bounds.X + 1, args.Bounds.Y + 1, args.Bounds.Width - 3, args.Bounds.Height - 3);
                args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var frame = UiTheme.RoundedFrame(selection, 7 * DeviceDpi / 96))
                using (var background = new SolidBrush(theme == UiTheme.GraphiteBlue ? Color.FromArgb(14, 49, 75) : theme.Selection))
                using (var outline = new Pen(theme.Focus, 1.6F * DeviceDpi / 96))
                {
                    args.Graphics.FillPath(background, frame);
                    args.Graphics.DrawPath(outline, frame);
                }
                args.Graphics.SmoothingMode = SmoothingMode.Default;
            }
            int glyph = 28 * DeviceDpi / 96;
            UiGlyphs.Draw(args.Graphics, rowGlyph, new Rectangle(args.Bounds.Left + 14 * DeviceDpi / 96,
                args.Bounds.Top + (args.Bounds.Height - glyph) / 2, glyph, glyph), foreground);
            int textLeft = args.Bounds.Left + 54 * DeviceDpi / 96;
            var label = new Rectangle(textLeft, args.Bounds.Top, Math.Max(1, args.Bounds.Right - textLeft - 8), args.Bounds.Height);
            TextRenderer.DrawText(args.Graphics, GetItemText(Items[args.Index]), Font, label, foreground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class WorkspaceResizableListForm : Form
    {
        private Size? initialClientSize;

        protected override void SetClientSizeCore(int width, int height)
        {
            if (!IsHandleCreated) initialClientSize = new Size(width, height);
            base.SetClientSizeCore(width, height);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int dialogFrameStyle = 0x00400000;
                const int captionStyle = 0x00C00000;
                CreateParams parameters = base.CreateParams;
                parameters.Style &= ~(dialogFrameStyle | captionStyle);
                return parameters;
            }
        }

        protected override void OnLoad(EventArgs args)
        {
            if (initialClientSize.HasValue)
            {
                Size requested = initialClientSize.Value;
                Size = new Size(Width + requested.Width - ClientSize.Width, Height + requested.Height - ClientSize.Height);
            }
            FitToWorkingArea(Screen.FromControl(Owner ?? this).WorkingArea);
            base.OnLoad(args);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs args)
        {
            base.OnDpiChanged(args);
            if (!IsHandleCreated || Disposing || IsDisposed) return;
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed) FitToWorkingArea(Screen.FromControl(this).WorkingArea);
            }));
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0086)
            {
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == WorkspaceCaption.CalculateNonClientSize)
            {
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
            WorkspaceCaption.ApplyResizeHitTest(this, ref message, allowWidthChange: true);
        }

        private void FitToWorkingArea(Rectangle area)
        {
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Bounds = FitBounds(Bounds, area);
        }

        internal static Rectangle FitBounds(Rectangle bounds, Rectangle area)
        {
            int width = Math.Min(bounds.Width, area.Width);
            int height = Math.Min(bounds.Height, area.Height);
            return new Rectangle(Math.Max(area.Left, Math.Min(bounds.Left, area.Right - width)),
                Math.Max(area.Top, Math.Min(bounds.Top, area.Bottom - height)), width, height);
        }
    }

    internal static class WorkspaceListChrome
    {
        internal static void Apply(Form form, UiTheme theme, Panel caption, ThemeButton dismiss, Panel listFrame, Panel footer)
        {
            ApplyCaption(form, theme, caption, dismiss);
            ApplyFrame(listFrame, theme);
            ApplyFooter(footer, theme);
        }

        internal static void ApplyCaption(Form form, UiTheme theme, Panel caption, ThemeButton dismiss)
        {
            theme.ColorSurface(form, theme.Background);
            dismiss.Glyph = UiGlyph.Close;
            dismiss.ShowBorder = false;
            dismiss.UseParentSurface = true;
            dismiss.AccessibleName = Strings.Close;
            dismiss.ApplyTheme(theme);
            caption.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(form, caption.PointToScreen(args.Location));
            };
            caption.Paint += (sender, args) =>
            {
                int scale = caption.DeviceDpi;
                int iconSize = 25 * scale / 96;
                UiGlyphs.Draw(args.Graphics, UiGlyph.Brand, new Rectangle(14 * scale / 96, (caption.Height - iconSize) / 2, iconSize, iconSize), theme.Focus);
                TextRenderer.DrawText(args.Graphics, form.Text, form.Font,
                    new Rectangle(44 * scale / 96, 0, Math.Max(1, caption.Width - dismiss.Width - 50 * scale / 96), caption.Height),
                    theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawDivider(args.Graphics, theme.Border, caption.Width, caption.Height - 1);
            };
        }

        internal static void ApplyFrame(Panel listFrame, UiTheme theme)
        {
            listFrame.Paint += (sender, args) =>
            {
                if (listFrame.Width < 3 || listFrame.Height < 3) return;
                var bounds = new Rectangle(0, 0, listFrame.Width - 1, listFrame.Height - 1);
                args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var frame = UiTheme.RoundedFrame(bounds, 8 * listFrame.DeviceDpi / 96))
                using (var outline = new Pen(theme == UiTheme.GraphiteBlue ? Color.FromArgb(80, 101, 118) : theme.Border))
                    args.Graphics.DrawPath(outline, frame);
            };
        }

        internal static void ApplyFooter(Panel footer, UiTheme theme)
        {
            footer.Paint += (sender, args) => DrawDivider(args.Graphics, theme.Border, footer.Width, 0);
        }

        private static void DrawDivider(Graphics graphics, Color color, int width, int y)
        {
            using (var edge = new Pen(color))
                graphics.DrawLine(edge, 0, y, width, y);
        }
    }
}
