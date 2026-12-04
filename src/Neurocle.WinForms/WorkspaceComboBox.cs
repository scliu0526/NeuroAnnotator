using System;
using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    /// <summary>
    /// 使用共用風格顯示目前選擇，並保留 Windows 下拉選單與鍵盤操作。
    /// </summary>
    internal sealed class WorkspaceComboBox : ComboBox
    {
        private UiTheme theme = UiTheme.GraphiteBlue;
        private string readout;

        internal bool OnCanvas { get; set; }
        internal bool ShowClosedFrame { get; set; } = true;
        internal Color? FieldBackground { get; set; }
        internal Color? DisabledBackground { get; set; }

        internal WorkspaceComboBox()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            IntegralHeight = false;
            ItemHeight = 40;
            Height = 48;
            FlatStyle = FlatStyle.Flat;
        }

        internal void ApplyTheme(UiTheme value)
        {
            theme = value;
            Invalidate();
        }

        internal void UpdateReadout(string value)
        {
            if (readout == value) return;
            readout = value;
            AccessibleDescription = value;
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            UiTheme.Fill(e.Graphics, selected ? theme.Selection : theme.Input, e.Bounds);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, e.Bounds,
                selected ? theme.SelectionText : theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0014)
            {
                message.Result = (IntPtr)1;
                return;
            }
            base.WndProc(ref message);
            const int paint = 0x000F;
            const int printClient = 0x0318;
            if (!IsHandleCreated || !Visible) return;
            if (message.Msg == paint)
                using (Graphics graphics = Graphics.FromHwnd(Handle)) DrawReadout(graphics);
            else if (message.Msg == printClient && message.WParam != IntPtr.Zero)
                using (Graphics graphics = Graphics.FromHdc(message.WParam)) DrawReadout(graphics);
        }

        private void DrawReadout(Graphics graphics)
        {
            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 1 || bounds.Height <= 1) return;
            Color foreground = Enabled ? theme.Text : theme.DisabledText;
            if (!ShowClosedFrame)
            {
                UiTheme.Fill(graphics, Parent.BackColor, bounds);
                TextRenderer.DrawText(graphics, readout ?? GetItemText(SelectedItem), Font, bounds, foreground,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            Color background = theme == UiTheme.MistWhiteBlue ? OnCanvas && !Enabled ? Color.FromArgb(158, 160, 163) : theme.Input : theme.Background;
            background = (Enabled ? FieldBackground : DisabledBackground) ?? background;
            using (var frame = UiTheme.RoundedFrame(new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1), 6 * DeviceDpi / 96))
            using (var fill = new SolidBrush(background))
            using (var border = new Pen(FieldBackground.HasValue ? theme.Muted : theme.Border))
            {
                UiTheme.Fill(graphics, Parent.BackColor, bounds);
                graphics.FillPath(fill, frame);
                graphics.DrawPath(border, frame);
            }
            int inset = 14 * DeviceDpi / 96;
            bounds.Inflate(-inset, 0);
            var labelBounds = new Rectangle(bounds.Left, bounds.Top, Math.Max(0, bounds.Width - 22), bounds.Height);
            TextRenderer.DrawText(graphics, readout ?? GetItemText(SelectedItem), Font, labelBounds, foreground,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            int y = bounds.Height / 2 - 2;
            using (var arrow = new Pen(foreground))
                graphics.DrawLines(arrow, new[] { new Point(bounds.Right - 15, y), new Point(bounds.Right - 8, y + 7), new Point(bounds.Right - 1, y) });
        }
    }
}
