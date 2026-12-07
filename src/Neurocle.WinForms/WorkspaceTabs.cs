using System;
using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    /// <summary>
    /// 使用共用風格繪製頁籤與整條列帶，保留 WinForms 的鍵盤與頁面切換。
    /// </summary>
    internal sealed class WorkspaceTabs : TabControl
    {
        internal bool KeyboardFocusVisible { get { return false; } }
        internal UiTheme Theme { get; set; } = UiTheme.GraphiteBlue;
        private int hoveredIndex = -1;
        internal int HoveredIndex { get { return hoveredIndex; } }

        internal WorkspaceTabs()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiTheme.Fill(e.Graphics, Theme.Background, ClientRectangle);
            for (int index = 0; index < TabCount; index++)
            {
                Rectangle bounds = GetTabRect(index);
                var state = index == SelectedIndex ? DrawItemState.Selected : DrawItemState.Default;
                OnDrawItem(new DrawItemEventArgs(e.Graphics, Font, bounds, index, state));
            }
            using (var border = new Pen(Theme.Border))
                e.Graphics.DrawLine(border, 0, DisplayRectangle.Top - 3, ClientSize.Width, DisplayRectangle.Top - 3);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            AlignPages();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int next = -1;
            for (int index = 0; index < TabCount; index++) if (GetTabRect(index).Contains(e.Location)) { next = index; break; }
            if (next != hoveredIndex) { int previous = hoveredIndex; hoveredIndex = next; if (previous >= 0) Invalidate(GetTabRect(previous)); if (next >= 0) Invalidate(GetTabRect(next)); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hoveredIndex >= 0) { Rectangle previous = GetTabRect(hoveredIndex); hoveredIndex = -1; Invalidate(previous); }
            base.OnMouseLeave(e);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            AlignPages();
        }

        private void AlignPages()
        {
            if (TabCount == 0 || !IsHandleCreated) return;
            Rectangle display = DisplayRectangle;
            if (display.Width <= 0 || display.Height <= 0) return;
            foreach (TabPage page in TabPages)
                if (page.Bounds != display) page.Bounds = display;
        }
    }
}
