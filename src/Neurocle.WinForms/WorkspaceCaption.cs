using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal static class WorkspaceCaption
    {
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
