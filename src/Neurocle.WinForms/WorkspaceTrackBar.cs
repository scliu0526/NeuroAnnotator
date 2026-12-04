using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class WorkspaceTrackBar : TrackBar
    {
        private const int GetThumbRectangle = 0x419;
        private UiTheme theme = UiTheme.GraphiteBlue;
        private bool pointerAdjusting;

        public WorkspaceTrackBar()
        {
            TickStyle = TickStyle.None;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        internal void ApplyTheme(UiTheme value)
        {
            theme = value;
            Invalidate();
        }

        protected override void OnValueChanged(EventArgs e)
        {
            base.OnValueChanged(e);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                SendMessage(Handle, GetThumbRectangle, IntPtr.Zero, out NativeRectangle thumb);
                pointerAdjusting = !new Rectangle(thumb.Left, thumb.Top, thumb.Right - thumb.Left, thumb.Bottom - thumb.Top).Contains(e.Location);
                if (pointerAdjusting) SetValueFromPointer(e.X);
                if (pointerAdjusting) return;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (pointerAdjusting && (e.Button & MouseButtons.Left) != 0) SetValueFromPointer(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && pointerAdjusting) { pointerAdjusting = false; return; }
            base.OnMouseUp(e);
        }

        private void SetValueFromPointer(int x)
        {
            int inset = Math.Max(1, 10 * DeviceDpi / 96);
            int track = Math.Max(1, Width - inset * 2);
            int clamped = Math.Max(0, Math.Min(track, x - inset));
            int range = Maximum - Minimum;
            Value = Minimum + (int)Math.Round(range * clamped / (double)track);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            SendMessage(Handle, GetThumbRectangle, IntPtr.Zero, out NativeRectangle thumb);
            int radius = 10 * DeviceDpi / 96;
            int left = radius;
            int right = Width - radius;
            if (left >= right) return;
            int position = Math.Max(left, Math.Min(right, (thumb.Left + thumb.Right) / 2));
            int center = ClientSize.Height / 2;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color accent = Enabled ? theme.Focus : theme.DisabledText;
            int thickness = Math.Max(2, 6 * DeviceDpi / 96);
            using (var track = new Pen(theme.Border, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                e.Graphics.DrawLine(track, left, center, right, center);
            using (var progress = new Pen(accent, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                e.Graphics.DrawLine(progress, left, center, position, center);
            using (var marker = new SolidBrush(accent))
                e.Graphics.FillEllipse(marker, position - radius, center - radius, radius * 2, radius * 2);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, theme.Text, theme.Panel);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            internal int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr parameter, out NativeRectangle rectangle);
    }
}
