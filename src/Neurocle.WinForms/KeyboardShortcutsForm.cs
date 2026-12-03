using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    // 顯示應用程式支援的鍵盤與畫布操作快捷鍵。
    internal sealed partial class KeyboardShortcutsForm : WorkspaceResizableListForm
    {
        private readonly UiTheme theme;
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 13F);
        private readonly Font metricsFont = new Font("Microsoft JhengHei UI", 18F);
        private readonly ImageList rowSpacing = new ImageList();
        private readonly ShortcutScrollBar scrollBar;

        // 取得顯示快捷鍵、動作及適用範圍的清單。
        internal ListView Shortcuts { get { return shortcutsList; } }

        /// <summary>
        /// 初始化快捷鍵清單並填入各操作的適用範圍。
        /// </summary>
        internal KeyboardShortcutsForm() : this(UiTheme.GraphiteBlue) { }

        internal KeyboardShortcutsForm(UiTheme theme)
        {
            this.theme = theme;
            Font = dialogFont;
            InitializeComponent();
            WorkspaceListChrome.ApplyCaption(this, theme, caption, closeCaption);
            WorkspaceListChrome.ApplyFrame(listFrame, theme);
            theme.ColorSurface(shortcutsList, theme.Background);
            shortcutsList.Font = metricsFont;
            shortcutsList.OwnerDraw = true;
            shortcutsList.DrawColumnHeader += DrawHeader;
            shortcutsList.DrawSubItem += DrawCell;
            shortcutsList.SizeChanged += (sender, args) => ResizeColumns();
            shortcutsList.DpiChangedAfterParent += (sender, args) => UpdateRowHeight();
            scrollBar = new ShortcutScrollBar(shortcutsList, theme);
            listFrame.Controls.Add(scrollBar);
            scrollBar.BringToFront();
            Add("Ctrl+Z", "復原", "目前標註集；文字輸入時由文字欄位處理", "目前標註集");
            Add("Ctrl+Shift+Z", "重做", "目前標註集；文字輸入時由文字欄位處理", "目前標註集");
            Add("Ctrl+Y", "重做", "目前標註集；文字輸入時由文字欄位處理", "目前標註集");
            Add("Ctrl+C", "複製選取的標註", "標註頁的 OBD／SEG 選取模式；文字輸入時保留文字複製", "OBD／SEG 選取模式");
            Add("Ctrl+V", "貼上標註到已選圖片", "標註頁；複製快照須屬於目前 OBD／SEG 標註集；套用到目前選取的一張或多張圖片；文字輸入時保留文字貼上", "標註頁");
            Add("Ctrl+A", "全選標註", "標註頁的 OBD／SEG 標註集；不限制目前工具；文字輸入時不觸發", "OBD／SEG 標註集");
            Add("F", "適合視窗", "圖片頁與標註頁；文字輸入時不觸發，並取消未完成手勢", "圖片頁與標註頁");
            Add("[", "顯示／隱藏標註", "標註頁；文字輸入時不觸發", "標註頁");
            Add("Z", "減少筆刷寬度 1", "SEG 標註頁；所有 SEG 工具；範圍 1–100；文字輸入時不觸發", "SEG 標註頁");
            Add("X", "增加筆刷寬度 1", "SEG 標註頁；所有 SEG 工具；範圍 1–100；文字輸入時不觸發", "SEG 標註頁");
            Add("↑／↓", "切換上一張／下一張圖片", "圖片頁與標註頁；文字輸入時不觸發");
            Add("↑／↓／←／→", "移動選取的標註", "標註頁的 OBD／SEG 已選取標註時；放開方向鍵後提交移動");
            Add("Delete", "刪除選取的標註", "標註畫布取得焦點且有已選取的 OBD／SEG 標註時可用；不限制目前工具");
            Add("Esc", "取消未完成的標註", "標註畫布");
            Add("V", "切換選取工具", "OBD／SEG 標註頁，文字輸入時不觸發");
            Add("R", "切換矩形工具", "OBD／SEG 標註頁，文字輸入時不觸發");
            Add("P", "切換畫筆工具", "SEG 標註頁，文字輸入時不觸發");
            Add("C", "切換橢圓工具", "SEG 標註頁，文字輸入時不觸發");
            Add("B", "切換筆刷工具", "SEG 標註頁，文字輸入時不觸發");
            Add("L", "切換線段工具", "SEG 標註頁，文字輸入時不觸發");
            Add("E", "切換橡皮擦工具", "SEG 標註頁，文字輸入時不觸發");
            Add("Ctrl + 繪製", "扣除標註區域", "SEG 標註頁的畫筆、矩形、橢圓、筆刷、線段工具");
            Add("滑鼠右鍵拖曳", "平移畫布", "圖片頁與標註頁；位置受圖片邊界限制");
            Add("Space+滑鼠左鍵拖曳", "平移畫布", "圖片頁與標註頁；位置受圖片邊界限制");
            Add("Ctrl+滑鼠滾輪", "縮放畫布", "圖片頁與標註頁；以滑鼠位置為縮放中心");
            Add("Shift+滑鼠滾輪", "水平平移畫布", "圖片頁與標註頁");
            Add("滑鼠滾輪", "垂直平移畫布", "圖片頁與標註頁");
        }

        protected override void OnLoad(EventArgs args)
        {
            UpdateRowHeight();
            ResizeColumns();
            base.OnLoad(args);
        }

        protected override void OnShown(EventArgs args)
        {
            shortcutsList.Items[0].Selected = true;
            shortcutsList.Items[0].Focused = true;
            base.OnShown(args);
        }

        private void UpdateRowHeight()
        {
            rowSpacing.ImageSize = new Size(1, Math.Min(256, ScaleLogical(34)));
            shortcutsList.SmallImageList = rowSpacing;
            ResizeColumns();
        }

        private int ScaleLogical(int logical) => logical * DeviceDpi / 96;

        private void ResizeColumns()
        {
            int available = Math.Max(1, shortcutsList.ClientSize.Width);
            int keys = available * 21 / 100;
            int action = available * 30 / 100;
            shortcutsList.Columns[0].Width = keys;
            shortcutsList.Columns[1].Width = action;
            shortcutsList.Columns[2].Width = Math.Max(1, available - keys - action - 1);
        }

        private void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs args)
        {
            UiTheme.Fill(args.Graphics, theme.ListHeader, args.Bounds);
            DrawCellEdge(args.Graphics, args.Bounds, theme.Border);
            DrawText(args.Graphics, args.Header.Text, args.Bounds, theme.Text);
        }

        private void DrawCell(object sender, DrawListViewSubItemEventArgs args)
        {
            Rectangle cell = args.Bounds;
            bool selected = args.Item.Selected;
            Color foreground = selected ? theme.SelectionText : theme.Text;
            UiTheme.Fill(args.Graphics, selected ? theme.Selection : theme.Background, cell);
            DrawCellEdge(args.Graphics, cell, selected ? theme.Focus : theme.Border);
            if (selected)
            {
                using (var line = new Pen(theme.Focus))
                    args.Graphics.DrawLine(line, cell.Left, cell.Top, cell.Right, cell.Top);
            }
            if (args.ColumnIndex != 0)
            {
                string text = args.ColumnIndex == 2 ? args.Item.Tag as string ?? args.SubItem.Text : args.SubItem.Text;
                DrawText(args.Graphics, text, cell, foreground);
                return;
            }

            int height = Math.Min(cell.Height - 4, ScaleLogical(24));
            int inset = ScaleLogical(12);
            int maxWidth = cell.Width - 2 * inset;
            if (height < 2 || maxWidth < 4) return;
            int textWidth = TextRenderer.MeasureText(args.SubItem.Text, Font, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            int width = Math.Min(maxWidth, Math.Max(ScaleLogical(35), textWidth + 2 * ScaleLogical(8)));
            var keycap = new Rectangle(cell.Left + inset, cell.Top + (cell.Height - height) / 2, width, height);
            SmoothingMode previous = args.Graphics.SmoothingMode;
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var border = new Pen(theme.Muted))
            using (var frame = UiTheme.RoundedFrame(keycap, ScaleLogical(4)))
            using (var background = new SolidBrush(theme.Panel))
            {
                args.Graphics.FillPath(background, frame);
                args.Graphics.DrawPath(border, frame);
            }
            args.Graphics.SmoothingMode = previous;
            TextRenderer.DrawText(args.Graphics, args.SubItem.Text, Font, keycap, theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void DrawText(Graphics graphics, string text, Rectangle cell, Color color)
        {
            cell.Inflate(-ScaleLogical(13), 0);
            if (cell.Width > 0)
                TextRenderer.DrawText(graphics, text, Font, cell, color, TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private static void DrawCellEdge(Graphics graphics, Rectangle cell, Color color)
        {
            using (var edge = new Pen(color))
            {
                graphics.DrawLine(edge, cell.Right - 1, cell.Top, cell.Right - 1, cell.Bottom);
                graphics.DrawLine(edge, cell.Left, cell.Bottom - 1, cell.Right, cell.Bottom - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            rowSpacing.Dispose();
            metricsFont.Dispose();
            dialogFont.Dispose();
        }

        /// <summary>
        /// 新增一列快捷鍵、動作及適用範圍到清單。
        /// </summary>
        /// <param name="key">要處理的按鍵。</param>
        /// <param name="action">要執行的操作。</param>
        /// <param name="scope">快捷鍵適用範圍。</param>
        private void Add(string key, string action, string scope, string shortScope = null)
        {
            var row = new ListViewItem(key);
            row.SubItems.Add(action);
            row.SubItems.Add(scope);
            row.ToolTipText = key + "  " + action + Environment.NewLine + scope;
            row.Tag = shortScope;
            Shortcuts.Items.Add(row);
        }
    }

    internal sealed class ShortcutList : ListView
    {
        internal event EventHandler ViewportChanged;

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            const int paint = 0x000F;
            const int verticalScroll = 0x0115;
            const int mouseWheel = 0x020A;
            const int listScroll = 0x1014;
            const int listEnsureVisible = 0x1013;
            if (message.Msg == paint || message.Msg == verticalScroll || message.Msg == mouseWheel ||
                message.Msg == listScroll || message.Msg == listEnsureVisible)
                ViewportChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal sealed class ShortcutScrollBar : Control
    {
        private readonly ShortcutList list;
        private readonly UiTheme theme;
        private int arrowHeight;
        private Rectangle thumb;

        internal ShortcutScrollBar(ShortcutList list, UiTheme theme)
        {
            this.list = list;
            this.theme = theme;
            TabStop = false;
            Visible = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            list.ViewportChanged += Sync;
            list.SizeChanged += Sync;
        }

        private void Sync(object sender, EventArgs args)
        {
            if (IsDisposed || Disposing || Parent == null || !list.IsHandleCreated || list.IsDisposed) return;
            const int verticalBarId = -5;
            const uint hidden = 0x00018000;
            var info = new ScrollBarInfo { Size = (uint)Marshal.SizeOf(typeof(ScrollBarInfo)), State = new uint[6] };
            bool scrollable = GetScrollBarInfo(list.Handle, verticalBarId, ref info) && (info.State[0] & hidden) == 0 &&
                info.Right > info.Left && info.Bottom > info.Top;
            if (!scrollable)
            {
                if (Visible) Visible = false;
                return;
            }
            var size = new Rectangle(Parent.PointToClient(new Point(info.Left, info.Top)), new Size(info.Right - info.Left, info.Bottom - info.Top));
            var newThumb = new Rectangle(3, info.ThumbTop, Math.Max(1, size.Width - 6), Math.Max(0, info.ThumbBottom - info.ThumbTop));
            bool repaint = Bounds != size || !Visible || arrowHeight != info.ArrowHeight || thumb != newThumb;
            arrowHeight = info.ArrowHeight;
            thumb = newThumb;
            if (Bounds != size) Bounds = size;
            if (!Visible) Visible = true;
            if (repaint) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs args)
        {
            UiTheme.Fill(args.Graphics, theme.Panel, ClientRectangle);
            int arrow = Math.Max(1, Width - 4);
            int inset = Math.Max(0, (arrowHeight - arrow) / 2);
            UiGlyphs.Draw(args.Graphics, UiGlyph.ChevronUp, new Rectangle(2, inset, arrow, arrow), theme.Muted);
            UiGlyphs.Draw(args.Graphics, UiGlyph.ChevronDown, new Rectangle(2, Height - arrowHeight + inset, arrow, arrow), theme.Muted);
            if (thumb.Height == 0) return;
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = UiTheme.RoundedFrame(thumb, Math.Max(1, thumb.Width / 2)))
            using (var fill = new SolidBrush(theme == UiTheme.GraphiteBlue ? Color.FromArgb(100, 121, 138) : theme.Muted))
                args.Graphics.FillPath(fill, shape);
        }

        protected override void WndProc(ref Message message)
        {
            const int hitTest = 0x0084;
            const int transparent = -1;
            if (message.Msg == hitTest)
            {
                // Keep Windows in charge of clicking, dragging and repeating the actual scrollbar.
                message.Result = new IntPtr(transparent);
                return;
            }
            base.WndProc(ref message);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                list.ViewportChanged -= Sync;
                list.SizeChanged -= Sync;
            }
            base.Dispose(disposing);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ScrollBarInfo
        {
            public uint Size;
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
            public int ArrowHeight;
            public int ThumbTop;
            public int ThumbBottom;
            public int Reserved;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
            public uint[] State;
        }

        [DllImport("user32.dll")]
        private static extern bool GetScrollBarInfo(IntPtr window, int objectId, ref ScrollBarInfo info);
    }
}
