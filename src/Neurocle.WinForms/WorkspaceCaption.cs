using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal static class WorkspaceCaption
    {
        internal const int CalculateNonClientSize = 0x0083;

        internal static void ApplyResizeHitTest(Form window, ref Message message, bool allowWidthChange)
        {
            const int hitTest = 0x0084;
            if (message.Msg != hitTest || window.WindowState != FormWindowState.Normal) return;
            long packed = message.LParam.ToInt64();
            Point point = window.PointToClient(new Point((short)packed, (short)(packed >> 16)));
            if (!window.ClientRectangle.Contains(point)) return;
            int edge = Math.Max(4, 6 * window.DeviceDpi / 96);
            bool left = allowWidthChange && point.X < edge;
            bool right = allowWidthChange && point.X >= window.ClientSize.Width - edge;
            bool top = point.Y < edge;
            bool bottom = point.Y >= window.ClientSize.Height - edge;
            if (top) message.Result = new IntPtr(left ? 13 : right ? 14 : 12);
            else if (bottom) message.Result = new IntPtr(left ? 16 : right ? 17 : 15);
            else if (left || right) message.Result = new IntPtr(left ? 10 : 11);
        }

        internal static void BeginDrag(Form window, Point position)
        {
            const int nonClientLeftButtonDown = 0x00A1;
            const int caption = 2;
            ReleaseCapture();
            long screenPoint = (ushort)position.X | ((long)(ushort)position.Y << 16);
            SendMessage(window.Handle, nonClientLeftButtonDown, new IntPtr(caption), new IntPtr(screenPoint));
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr hitTest, IntPtr location);
    }
}
