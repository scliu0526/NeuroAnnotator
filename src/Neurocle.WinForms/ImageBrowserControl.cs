using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Neurocle.Application.Projects;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    // 以虛擬清單顯示圖片，並提供篩選、排序與選取通知。
    internal sealed partial class ImageBrowserControl : UserControl
    {
        private const int MaximumColumnCount = 6;
        // 保存完整圖片列，作為篩選與排序的來源資料。
        private readonly List<ImageListRow> source = new List<ImageListRow>();
        // 保存目前篩選及排序後的圖片列。
        private IReadOnlyList<ImageListRow> visible = new List<ImageListRow>();
        // 保存圖片檔案所在目錄，用於建立選取事件的完整路徑。
        private string imagesDirectory;
        // 記錄目前清單的排序欄位。
        private ImageListSortColumn column = ImageListSortColumn.Sequence;
        // 記錄目前清單的排序方向。
        private ImageListSortDirection direction = ImageListSortDirection.Ascending;
        // 避免重新整理清單時觸發使用者選取通知。
        private bool refreshing;
        private IReadOnlyList<string> contextImageIds = new string[0];
        private UiTheme appearance;
        private readonly ImageList rowSpacing = new ImageList { ImageSize = new Size(1, 44) };
        private readonly ImageList exportRowSpacing = new ImageList { ImageSize = new Size(1, 42) };
        private readonly Label searchHint = new Label { Text = Strings.ImageSearchPlaceholder + "…", AutoSize = true, TabStop = false };
        private readonly Font imageListFont;
        private readonly Font detailListFont;
        private readonly Font listMetricsFont;
        private readonly Font exportMetricsFont;
        private readonly Font clearMenuFont;
        private bool showWorkflowSequence;
        private bool showExportEmptyState;
        private bool sizingColumns;
        private string columnWidthProfile = "images";
        private int automaticRightmostFill;
        private readonly Dictionary<string, Dictionary<string, int>> columnWidthProfiles = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        private readonly Panel exportEmptyState = new Panel { Name = "exportEmptyState", AccessibleName = "專案尚無圖片", TabStop = false, Visible = false };
        private readonly Panel searchEmptyState = new Panel { Name = "searchEmptyState", AccessibleName = "沒有符合搜尋條件的圖片", TabStop = false, Visible = false };

        internal bool ShowWorkflowSequence
        {
            set
            {
                if (showWorkflowSequence == value) return;
                showWorkflowSequence = value;
                searchBar.Height = (value ? 71 : 74) * DeviceDpi / 96;
                ImageList spacing = value ? exportRowSpacing : rowSpacing;
                spacing.ImageSize = new Size(1, Math.Min(256, (value ? 42 : 44) * DeviceDpi / 96));
                if (list.OwnerDraw)
                {
                    list.SmallImageList = spacing;
                    list.Font = value ? exportMetricsFont : listMetricsFont;
                }
                LayoutSearch();
                SizeBrowserColumns();
                LayoutExportEmptyState();
            }
        }

        internal string ColumnWidthProfile
        {
            get { return columnWidthProfile; }
            set { columnWidthProfile = string.IsNullOrEmpty(value) ? "images" : value; }
        }

        internal bool ShowExportEmptyState
        {
            set
            {
                showExportEmptyState = value;
                LayoutExportEmptyState();
            }
        }
        private readonly ContextMenuStrip imageMenu = new ContextMenuStrip();
        private readonly ToolStripMenuItem clearRetestItem = new ToolStripMenuItem(Strings.DatasetClearRetest);
        private readonly ToolStripMenuItem clearClassItem = new ToolStripMenuItem(Strings.DatasetClearClass);
        private readonly ToolStripMenuItem clearSetItem = new ToolStripMenuItem(Strings.DatasetClearSet);

        // 通知主視窗目前清單所選圖片及其受管理檔案路徑。
        public event EventHandler<ImageSelectedEventArgs> ImageSelected;
        internal event EventHandler SelectionChanged;
        public event Action<IReadOnlyList<string>> ClearRetestRequested;
        public event Action<IReadOnlyList<string>> ClearClassRequested;
        // 通知主視窗要求清除所選圖片的資料集狀態。
        public event Action<IReadOnlyList<string>> ClearDatasetRequested;

        internal bool RetestContextMenuEnabled
        {
            get { return list.ContextMenuStrip != null; }
            set { list.ContextMenuStrip = value ? imageMenu : null; }
        }

        // 取得目前選取圖片的識別碼。
        public IReadOnlyList<string> SelectedImageIds { get { return list.SelectedIndices.Cast<int>().Select(index => visible[index].Image.Id).ToArray(); } }
        internal int SelectedImageCount { get { return list.SelectedIndices.Count; } }
        // 取得尚未篩選與排序的圖片列。
        internal IReadOnlyList<ImageListRow> Rows { get { return source; } }

        /// <summary>
        /// 將目前選取項目移動指定列數並確保目標列可見。
        /// </summary>
        /// <param name="direction">選取或移動的方向。</param>
        internal void MoveSelection(int direction)
        {
            if (visible.Count == 0) return;
            int selected = list.SelectedIndices.Count == 0 ? (direction < 0 ? visible.Count : -1) : list.SelectedIndices[0];
            int target = Math.Max(0, Math.Min(visible.Count - 1, selected + direction));
            if (target == selected) return;
            list.SelectedIndices.Clear();
            list.SelectedIndices.Add(target);
            list.EnsureVisible(target);
        }

        /// <summary>
        /// 依圖片識別碼選取清單中對應的圖片列。
        /// </summary>
        /// <param name="imageId">圖片的識別碼。</param>
        internal void SelectImage(string imageId)
        {
            int index = visible.Select((row, current) => new { row, current }).Where(item => item.row.Image.Id == imageId).Select(item => item.current).DefaultIfEmpty(-1).Single();
            list.SelectedIndices.Clear();
            if (index >= 0) list.SelectedIndices.Add(index);
        }

        internal void ResetSearch()
        {
            if (search.TextLength > 0) search.Clear();
        }

        /// <summary>
        /// 清除搜尋並取代目前選取，選取仍存在的指定圖片且確保第一張可見。
        /// </summary>
        /// <param name="imageIds">圖片識別碼清單。</param>
        internal void SelectImages(IReadOnlyCollection<string> imageIds)
        {
            if (imageIds == null || imageIds.Count == 0) return;
            search.Clear();
            var selectedIds = new HashSet<string>(imageIds, StringComparer.Ordinal);
            var indices = visible.Select((row, index) => new { row, index })
                .Where(item => selectedIds.Contains(item.row.Image.Id))
                .Select(item => item.index)
                .ToArray();
            list.SelectedIndices.Clear();
            foreach (int index in indices) list.SelectedIndices.Add(index);
            if (indices.Length > 0) list.EnsureVisible(indices[0]);
        }

        /// <summary>
        /// 初始化搜尋欄、虛擬清單及選取排序事件。
        /// </summary>
        public ImageBrowserControl()
        {
            InitializeComponent();
            imageListFont = new Font("Microsoft JhengHei UI", 13.5F);
            detailListFont = new Font(imageListFont.FontFamily, 12F);
            listMetricsFont = new Font(imageListFont.FontFamily, 25F);
            exportMetricsFont = new Font(imageListFont.FontFamily, 24F);
            clearMenuFont = new Font(imageListFont.FontFamily, 15F);
            search.Font = searchHint.Font = detailListFont;
            searchBar.Layout += (sender, args) => LayoutSearch();
            searchBar.Paint += DrawSearch;
            searchBar.MouseDown += (sender, args) => search.Focus();
            searchBar.Controls.Add(searchHint);
            searchHint.BringToFront();
            searchHint.MouseDown += (sender, args) => search.Focus();
            search.GotFocus += (sender, args) => UpdateSearchHint();
            search.LostFocus += (sender, args) => UpdateSearchHint();
            search.TextChanged += (sender, args) => UpdateSearchHint();
            list.ClientSizeChanged += (sender, args) => { SizeBrowserColumns(); LayoutExportEmptyState(); LayoutSearchEmptyState(); };
            list.ColumnWidthChanged += (sender, args) =>
            {
                if (sizingColumns) return;
                SaveColumnWidths();
                SizeBrowserColumns();
            };
            list.MinimumColumnWidth = index => MinimumColumnWidth(list.Columns[index]);
            list.LocationChanged += (sender, args) => { LayoutExportEmptyState(); LayoutSearchEmptyState(); };
            Controls.Add(exportEmptyState);
            exportEmptyState.BringToFront();
            exportEmptyState.Paint += DrawExportEmptyState;
            Controls.Add(searchEmptyState);
            searchEmptyState.BringToFront();
            searchEmptyState.Paint += DrawSearchEmptyState;
            LayoutSearch();
            Disposed += (sender, args) =>
            {
                rowSpacing.Dispose();
                exportRowSpacing.Dispose();
                imageListFont.Dispose();
                detailListFont.Dispose();
                listMetricsFont.Dispose();
                exportMetricsFont.Dispose();
                imageMenu.Dispose();
                clearMenuFont.Dispose();
            };
            imageMenu.Items.Add(clearRetestItem);
            imageMenu.Items.Add(clearClassItem);
            imageMenu.Items.Add(clearSetItem);
            imageMenu.Opening += ImageMenu_Opening;
            clearRetestItem.Click += ClearRetestItem_Click;
            clearClassItem.Click += (sender, args) => { if (contextImageIds.Count > 0) ClearClassRequested?.Invoke(contextImageIds); };
            clearSetItem.Click += (sender, args) => { if (contextImageIds.Count > 0) ClearDatasetRequested?.Invoke(contextImageIds); };
        }

        private void ImageMenu_Opening(object sender, System.ComponentModel.CancelEventArgs args)
        {
            Point location = list.ContextMenuPoint ?? list.PointToClient(Cursor.Position);
            ListViewItem item = list.HitTest(location).Item;
            if (item == null || !item.Selected)
            {
                args.Cancel = true;
                contextImageIds = new string[0];
                return;
            }
            contextImageIds = SelectedImageIds.ToArray();
            clearRetestItem.Text = string.Format("{0} ({1})", Strings.DatasetClearRetest, contextImageIds.Count);
            clearClassItem.Text = string.Format("{0} ({1})", Strings.DatasetClearClass, contextImageIds.Count);
            clearSetItem.Text = string.Format("{0} ({1})", Strings.DatasetClearSet, contextImageIds.Count);
        }

        private void ClearRetestItem_Click(object sender, EventArgs args)
        {
            if (contextImageIds.Count > 0) ClearRetestRequested?.Invoke(contextImageIds);
        }

        /// <summary>
        /// 依搜尋欄內容重新篩選圖片清單。
        /// </summary>
        /// <param name="sender">內容已變更的搜尋欄。</param>
        /// <param name="args">文字變更事件資料。</param>
        private void Search_TextChanged(object sender, EventArgs args) { RefreshList(); }

        /// <summary>
        /// 將目前圖片清單選取狀態通知外層控制項。
        /// </summary>
        /// <param name="sender">選取項目已變更的圖片清單。</param>
        /// <param name="args">選取項目變更事件資料。</param>
        private void List_SelectedIndexChanged(object sender, EventArgs args)
        {
            if (refreshing) return;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            ShowSelectionAsync();
        }

        /// <summary>
        /// 依點擊欄位切換圖片清單的排序欄位與方向。
        /// </summary>
        /// <param name="sender">欄位標題被點擊的圖片清單。</param>
        /// <param name="args">指出被點擊欄位索引的事件資料。</param>
        private void List_ColumnClick(object sender, ColumnClickEventArgs args)
        {
            ColumnHeader selected = list.Columns[args.Column];
            ChangeSort(selected == sequenceColumn ? ImageListSortColumn.Sequence
                : selected == fileNameColumn ? ImageListSortColumn.FileName
                : selected == classColumn ? ImageListSortColumn.Classes
                : selected == annotationCountColumn ? ImageListSortColumn.AnnotationCount
                : selected == datasetColumn ? ImageListSortColumn.Dataset
                : ImageListSortColumn.Retest);
        }

        /// <summary>
        /// 將圖片資料轉成清單列並載入受管理圖片目錄。
        /// </summary>
        /// <param name="images">要載入或處理的圖片資料。</param>
        /// <param name="managedImagesDirectory">圖片實際檔案所在的受管理目錄。</param>
        public void LoadImages(IReadOnlyList<ProjectImage> images, string managedImagesDirectory)
        {
            LoadRows((images ?? new ProjectImage[0]).Select(image => new ImageListRow(image, new string[0], 0, false, false)), managedImagesDirectory);
        }

        /// <summary>
        /// 載入完整圖片列並重設可見欄位與搜尋結果。
        /// </summary>
        /// <param name="rows">要載入或篩選的資料列。</param>
        /// <param name="managedImagesDirectory">圖片實際檔案所在的受管理目錄。</param>
        /// <param name="showEmptyWorkflowColumns">匯出頁有標註集時保留資料欄位。</param>
        public void LoadRows(IEnumerable<ImageListRow> rows, string managedImagesDirectory, bool showEmptyWorkflowColumns = false)
        {
            source.Clear();
            if (rows != null) source.AddRange(rows);
            imagesDirectory = managedImagesDirectory;
            bool showClass = showEmptyWorkflowColumns || source.Any(row => row.ShowClass);
            bool showAnnotationCount = source.Any(row => row.ShowAnnotationCount);
            bool showDataset = showEmptyWorkflowColumns || source.Any(row => row.ShowDataset);
            bool showRetest = showEmptyWorkflowColumns || source.Any(row => row.ShowRetest);
            if ((!showClass && column == ImageListSortColumn.Classes) || (!showAnnotationCount && column == ImageListSortColumn.AnnotationCount)
                || (!showDataset && column == ImageListSortColumn.Dataset) || (!showRetest && column == ImageListSortColumn.Retest))
            {
                column = ImageListSortColumn.Sequence;
                direction = ImageListSortDirection.Ascending;
            }
            ColumnHeader[] desiredColumns = new[] { sequenceColumn, fileNameColumn }
                .Concat(showClass ? new[] { classColumn } : new ColumnHeader[0])
                .Concat(showAnnotationCount ? new[] { annotationCountColumn } : new ColumnHeader[0])
                .Concat(showDataset ? new[] { datasetColumn } : new ColumnHeader[0])
                .Concat(showRetest ? new[] { retestColumn } : new ColumnHeader[0])
                .ToArray();
            bool columnsChanged = list.Columns.Count != desiredColumns.Length
                || list.Columns.Cast<ColumnHeader>().Where((header, index) => header != desiredColumns[index]).Any();
            list.BeginUpdate();
            try
            {
                if (columnsChanged)
                {
                    sizingColumns = true;
                    try
                    {
                        list.Columns.Clear();
                        list.Columns.AddRange(desiredColumns);
                        ResizeBrowserColumns();
                    }
                    finally { sizingColumns = false; }
                }
                refreshing = true;
                RefreshList();
            }
            finally { refreshing = false; list.EndUpdate(); }
        }

        /// <summary>
        /// 切換指定排序欄位的升降冪方向並更新清單。
        /// </summary>
        /// <param name="requestedColumn">要求排序的欄位。</param>
        private void ChangeSort(ImageListSortColumn requestedColumn)
        {
            if (column == requestedColumn) direction = direction == ImageListSortDirection.Ascending ? ImageListSortDirection.Descending : ImageListSortDirection.Ascending;
            else
            {
                column = requestedColumn;
                direction = ImageListSortDirection.Ascending;
            }
            RefreshList();
        }

        /// <summary>
        /// 套用搜尋與排序，保留仍可見圖片的既有選取。
        /// </summary>
        private void RefreshList()
        {
            int[] previousSelection = list.SelectedIndices.Cast<int>().ToArray();
            var selectedIds = new HashSet<string>(previousSelection.Where(index => index >= 0 && index < visible.Count).Select(index => visible[index].Image.Id), StringComparer.Ordinal);
            visible = ImageListProjection.FilterAndSort(source, search.Text, column, direction);
            list.VirtualListSize = visible.Count;
            int[] nextSelection = visible.Select((row, index) => new { row, index }).Where(item => selectedIds.Contains(item.row.Image.Id)).Select(item => item.index).ToArray();
            if (!nextSelection.SequenceEqual(list.SelectedIndices.Cast<int>()))
            {
                list.SelectedIndices.Clear();
                foreach (int selectedIndex in nextSelection) list.SelectedIndices.Add(selectedIndex);
            }
            list.Invalidate();
            LayoutSearchEmptyState();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        internal void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            Padding = new Padding(1);
            theme.ColorSurface(this, theme.Border);
            theme.ColorSurface(searchBar, theme.Panel);
            theme.ColorSurface(list, theme.Input);
            theme.ColorSurface(exportEmptyState, theme.Input);
            exportEmptyState.Invalidate();
            theme.ColorSurface(searchEmptyState, theme.Input);
            searchEmptyState.Invalidate();
            theme.ColorSurface(search, theme.Input);
            theme.ColorSurface(searchHint, theme.Input);
            searchHint.ForeColor = theme.Muted;
            WorkspaceMenuRenderer.ApplyClearCommands(imageMenu, clearRetestItem, clearClassItem, clearSetItem, theme, clearMenuFont, DeviceDpi);
            if (!list.OwnerDraw)
            {
                list.DrawColumnHeader += DrawImageHeader;
                list.DrawSubItem += DrawImageCell;
                list.SmallImageList = rowSpacing;
                list.Font = listMetricsFont;
                list.OwnerDraw = true;
            }
            SizeBrowserColumns();
            searchBar.Invalidate();
            list.Invalidate();
        }

        private void SizeBrowserColumns()
        {
            if (sizingColumns) return;
            sizingColumns = true;
            try { ResizeBrowserColumns(); }
            finally { sizingColumns = false; }
        }

        private void ResizeBrowserColumns()
        {
            Dictionary<string, int> widths = GetColumnWidths();
            automaticRightmostFill = 0;
            int[] targetWidths = list.Columns.Cast<ColumnHeader>()
                .Select(column => Math.Max(MinimumColumnWidth(column), widths[ColumnKey(column)])).ToArray();
            int total = targetWidths.Sum();
            int available = Math.Max(1, list.ClientSize.Width);
            for (int index = 0; index < list.Columns.Count; index++)
            {
                ColumnHeader column = list.Columns[index];
                int width = targetWidths[index];
                widths[ColumnKey(column)] = width;
                if (index == list.Columns.Count - 1 && total < available)
                {
                    automaticRightmostFill = available - total;
                    width += automaticRightmostFill;
                }
                SetColumnWidth(column, width);
            }
        }

        private Dictionary<string, int> GetColumnWidths()
        {
            Dictionary<string, int> widths;
            if (!columnWidthProfiles.TryGetValue(columnWidthProfile, out widths))
            {
                widths = new Dictionary<string, int>(StringComparer.Ordinal);
                columnWidthProfiles[columnWidthProfile] = widths;
            }
            foreach (ColumnHeader column in list.Columns)
                if (!widths.ContainsKey(ColumnKey(column))) widths[ColumnKey(column)] = DefaultColumnWidth(column);
            return widths;
        }

        private string ColumnKey(ColumnHeader column)
        {
            if (column == sequenceColumn) return "sequence";
            if (column == fileNameColumn) return "fileName";
            if (column == classColumn) return "class";
            if (column == annotationCountColumn) return "annotationCount";
            if (column == datasetColumn) return "dataset";
            return "retest";
        }

        private int DefaultColumnWidth(ColumnHeader column)
        {
            if (column == sequenceColumn) return (list.Columns.Count == 2 ? 92 : 72) * DeviceDpi / 96;
            if (column == fileNameColumn) return 130 * DeviceDpi / 96;
            if (column == classColumn) return 85 * DeviceDpi / 96;
            if (column == annotationCountColumn) return 65 * DeviceDpi / 96;
            if (column == datasetColumn) return 80 * DeviceDpi / 96;
            return 60 * DeviceDpi / 96;
        }

        private int MinimumColumnWidth(ColumnHeader column)
        {
            if (column == sequenceColumn) return 64 * DeviceDpi / 96;
            if (column == fileNameColumn) return 120 * DeviceDpi / 96;
            if (column == classColumn) return 80 * DeviceDpi / 96;
            if (column == datasetColumn) return 88 * DeviceDpi / 96;
            if (column == annotationCountColumn) return 96 * DeviceDpi / 96;
            return 80 * DeviceDpi / 96;
        }

        private void SaveColumnWidths()
        {
            Dictionary<string, int> widths = GetColumnWidths();
            ColumnHeader rightmost = list.Columns.Count == 0 ? null : list.Columns[list.Columns.Count - 1];
            foreach (ColumnHeader column in list.Columns)
            {
                int width = column.Width;
                if (column == rightmost && automaticRightmostFill > 0) width = Math.Max(1, width - automaticRightmostFill);
                widths[ColumnKey(column)] = width;
            }
            automaticRightmostFill = 0;
        }

        private void LayoutExportEmptyState()
        {
            exportEmptyState.Visible = showWorkflowSequence && showExportEmptyState;
            if (!showWorkflowSequence || !showExportEmptyState) return;
            int headingHeight = 47 * DeviceDpi / 96;
            exportEmptyState.SetBounds(list.Left, list.Top + headingHeight, list.ClientSize.Width, Math.Max(0, list.ClientSize.Height - headingHeight));
        }

        private void LayoutSearchEmptyState()
        {
            searchEmptyState.Visible = source.Count > 0 && visible.Count == 0 && search.Text.Length > 0;
            if (!searchEmptyState.Visible) return;
            int headingHeight = 47 * DeviceDpi / 96;
            searchEmptyState.SetBounds(list.Left, list.Top + headingHeight, list.ClientSize.Width, Math.Max(0, list.ClientSize.Height - headingHeight));
        }

        private void DrawExportEmptyState(object sender, PaintEventArgs e)
        {
            if (appearance == null) return;
            int size = 26 * DeviceDpi / 96;
            int middle = exportEmptyState.Height / 2;
            var icon = new Rectangle((exportEmptyState.Width - size) / 2, middle - size - 7, size, size);
            UiGlyphs.Draw(e.Graphics, UiGlyph.Images, icon, appearance.Muted);
            TextRenderer.DrawText(e.Graphics, exportEmptyState.AccessibleName, imageListFont, new Rectangle(0, middle, exportEmptyState.Width, size),
                appearance.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void DrawSearchEmptyState(object sender, PaintEventArgs e)
        {
            if (appearance == null) return;
            int size = 26 * DeviceDpi / 96;
            int middle = searchEmptyState.Height / 2;
            var icon = new Rectangle((searchEmptyState.Width - size) / 2, middle - size - 7, size, size);
            UiGlyphs.Draw(e.Graphics, UiGlyph.Search, icon, appearance.Muted);
            TextRenderer.DrawText(e.Graphics, searchEmptyState.AccessibleName, imageListFont, new Rectangle(0, middle, searchEmptyState.Width, size),
                appearance.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static void SetColumnWidth(ColumnHeader column, int width)
        {
            if (column.Width != width) column.Width = width;
        }

        private void LayoutSearch()
        {
            int scale = DeviceDpi;
            search.Location = new Point((showWorkflowSequence ? 57 : 60) * scale / 96,
                (searchBar.Height - search.PreferredHeight) / 2 + (showWorkflowSequence ? 0 : 4) * scale / 96);
            search.Width = Math.Max(1, searchBar.Width - search.Left - 22 * scale / 96);
            searchHint.Location = search.Location;
        }

        private void UpdateSearchHint()
        {
            searchHint.Visible = !search.Focused && string.IsNullOrEmpty(search.Text);
            searchBar.Invalidate();
        }

        private void DrawSearch(object sender, PaintEventArgs args)
        {
            if (appearance == null) return;
            int inset = 11 * DeviceDpi / 96;
            int height = 45 * DeviceDpi / 96;
            var bounds = new Rectangle(inset, (searchBar.Height - height) / 2 + (showWorkflowSequence ? 0 : 4) * DeviceDpi / 96, searchBar.Width - 2 * inset, height);
            if (bounds.Width <= 2) return;
            using (var frame = UiTheme.RoundedFrame(bounds, 6 * DeviceDpi / 96))
            using (var fill = new SolidBrush(appearance.Input))
            using (var pen = new Pen(search.Focused ? appearance.Focus : appearance.Border))
            {
                args.Graphics.FillPath(fill, frame);
                args.Graphics.DrawPath(pen, frame);
            }
            int icon = 24 * DeviceDpi / 96;
            UiGlyphs.Draw(args.Graphics, UiGlyph.Search, new Rectangle(bounds.Left + inset, bounds.Top + (bounds.Height - icon) / 2, icon, icon), appearance.Text);
        }

        private void DrawImageHeader(object sender, DrawListViewColumnHeaderEventArgs args)
        {
            UiTheme.Fill(args.Graphics, appearance.ListHeader, args.Bounds);
            using (var separator = new Pen(Color.FromArgb(90, appearance.Border)))
                args.Graphics.DrawLine(separator, args.Bounds.Right - 1, args.Bounds.Top, args.Bounds.Right - 1, args.Bounds.Bottom);
            string label = args.Header == annotationCountColumn ? "標註數" : args.Header == retestColumn ? "再測試" : args.Header.Text;
            Rectangle text = args.Bounds;
            if ((args.Header == sequenceColumn && !showWorkflowSequence) || args.Header == fileNameColumn)
            {
                int inset = 10 * DeviceDpi / 96;
                text.X += inset;
                text.Width -= inset;
            }
            DrawImageListText(args.Graphics, label, text, appearance.Text);
        }

        private void DrawImageCell(object sender, DrawListViewSubItemEventArgs args)
        {
            if (args.Bounds.Width <= 0) return;
            bool selected = list.SelectedIndices.Contains(args.ItemIndex);
            Color text = selected ? appearance.SelectionText : appearance.Text;
            Color background = selected ? appearance.Selection : appearance.Input;
            bool roundedSelection = selected;
            UiTheme.Fill(args.Graphics, roundedSelection ? appearance.Input : background, args.Bounds);
            if (roundedSelection)
            {
                var row = new Rectangle(0, args.Bounds.Top, list.ClientSize.Width - 1, args.Bounds.Height - 1);
                var saved = args.Graphics.Save();
                args.Graphics.SetClip(args.Bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
                args.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var frame = UiTheme.RoundedFrame(row, 6 * DeviceDpi / 96))
                using (var fill = new SolidBrush(background))
                using (var border = new Pen(appearance.Focus))
                {
                    args.Graphics.FillPath(fill, frame);
                    args.Graphics.DrawPath(border, frame);
                }
                args.Graphics.Restore(saved);
            }
            else using (var border = new Pen(appearance.Border))
                args.Graphics.DrawLine(border, args.Bounds.Left, args.Bounds.Bottom - 1, args.Bounds.Right, args.Bounds.Bottom - 1);
            using (var separator = new Pen(Color.FromArgb(70, appearance.Border)))
                args.Graphics.DrawLine(separator, args.Bounds.Right - 1, args.Bounds.Top, args.Bounds.Right - 1, args.Bounds.Bottom);
            Rectangle bounds = args.Bounds;
            if (args.ColumnIndex == 0)
            {
                int inset = (showWorkflowSequence ? 12 : 22) * DeviceDpi / 96;
                bounds.X += inset;
                bounds.Width -= inset;
            }
            else if (args.ColumnIndex == 1)
            {
                int icon = (showWorkflowSequence ? 22 : 24) * DeviceDpi / 96;
                int padding = (showWorkflowSequence ? 7 : list.Columns.Count == 2 ? 12 : 11) * DeviceDpi / 96;
                UiGlyphs.Draw(args.Graphics, UiGlyph.Images, new Rectangle(bounds.Left + padding, bounds.Top + (bounds.Height - icon) / 2, icon, icon), text);
                bounds.X += icon + 2 * padding;
                bounds.Width = Math.Max(0, bounds.Width - icon - 2 * padding);
            }
            string display = args.SubItem.Text;
            if (args.ColumnIndex < list.Columns.Count)
            {
                ColumnHeader column = list.Columns[args.ColumnIndex];
                if (column == datasetColumn && display == Strings.DatasetTrain) display = "Train";
                else if (column == datasetColumn && display == Strings.DatasetTest) display = "Test";
            }
            DrawImageListText(args.Graphics, display, bounds, text);
        }

        private void DrawImageListText(Graphics graphics, string text, Rectangle bounds, Color color)
        {
            int inset = (list.Columns.Count == 2 ? 4 : 2) * DeviceDpi / 96;
            bounds.Inflate(-inset, 0);
            if (bounds.Width <= 0) return;
            TextRenderer.DrawText(graphics, text, list.Columns.Count == 2 ? imageListFont : detailListFont, bounds, color,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        /// <summary>
        /// 依可見列索引建立虛擬清單項目及其欄位文字。
        /// </summary>
        /// <param name="sender">觸發此事件的控制項或視窗。</param>
        /// <param name="args">包含此次事件詳細資料的事件資料。</param>
        private void RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs args)
        {
            ImageListRow row = visible[args.ItemIndex];
            args.Item = new ListViewItem(row.Image.Sequence.ToString());
            args.Item.SubItems.Add(row.Image.OriginalFileName);
            if (list.Columns.Contains(classColumn)) args.Item.SubItems.Add(row.ClassDisplay);
            if (list.Columns.Contains(annotationCountColumn)) args.Item.SubItems.Add(row.AnnotationCount == 0 ? string.Empty : row.AnnotationCount.ToString());
            if (list.Columns.Contains(datasetColumn)) args.Item.SubItems.Add(DatasetText(row.DatasetStatus));
            if (list.Columns.Contains(retestColumn)) args.Item.SubItems.Add(row.Retest == true ? Strings.DatasetFilterRetest : row.Retest == false ? Strings.DatasetFilterNoRetest : string.Empty);
            while (args.Item.SubItems.Count < MaximumColumnCount) args.Item.SubItems.Add(string.Empty);
        }

        private static string DatasetText(DatasetAssignmentStatus? status)
        {
            if (!status.HasValue) return string.Empty;
            if (status == DatasetAssignmentStatus.Train) return Strings.DatasetTrain;
            if (status == DatasetAssignmentStatus.Test) return Strings.DatasetTest;
            if (status == DatasetAssignmentStatus.NotUsed) return Strings.DatasetNotUsed;
            return Strings.DatasetUnassigned;
        }

        /// <summary>
        /// 通知主視窗第一個選取圖片及其受管理檔案路徑。
        /// </summary>
        private void ShowSelectionAsync()
        {
            if (refreshing || list.SelectedIndices.Count == 0) return;
            ProjectImage image = visible[list.SelectedIndices[0]].Image;
            ImageSelected?.Invoke(this, new ImageSelectedEventArgs(image, Path.Combine(imagesDirectory, image.ManagedFileName)));
        }
    }

    // 傳遞清單選取圖片及其受管理檔案路徑。
    internal sealed class ImageSelectedEventArgs : EventArgs
    {
        /// <summary>
        /// 建立圖片選取事件資料。
        /// </summary>
        public ImageSelectedEventArgs(ProjectImage image, string path)
        {
            Image = image;
            Path = path;
        }

        // 取得被選取的圖片資料。
        public ProjectImage Image { get; private set; }
        // 取得圖片受管理檔案的完整路徑。
        public string Path { get; private set; }
    }

    internal class SelectionPreservingListView : ListView
    {
        internal Func<int, int> MinimumColumnWidth { get; set; }

        [StructLayout(LayoutKind.Sequential)]
        private struct NotificationHeader
        {
            public IntPtr Window;
            public IntPtr Id;
            public int Code;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HeaderNotification
        {
            public NotificationHeader Header;
            public int Item;
            public int Button;
            public IntPtr HeaderItem;
        }

        internal SelectionPreservingListView() { DoubleBuffered = true; }
        internal bool KeyboardFocusVisible { get { return false; } }
        private const int LeftButtonDownMessage = 0x0201;
        private int selectionAnchor = -1;
        private const int RightButtonDownMessage = 0x0204;
        private const int ContextMenuMessage = 0x007B;
        internal Point? ContextMenuPoint { get; private set; }

        protected override void WndProc(ref Message message)
        {
            // Clamp the native proposed width before Windows draws either the
            // tracking preview or the live column, rather than correcting it later.
            if (message.Msg == 0x004E && message.LParam != IntPtr.Zero && MinimumColumnWidth != null)
            {
                NotificationHeader notification = (NotificationHeader)Marshal.PtrToStructure(message.LParam, typeof(NotificationHeader));
                if (notification.Code == -300 || notification.Code == -320 || notification.Code == -306 || notification.Code == -326)
                {
                    HeaderNotification header = (HeaderNotification)Marshal.PtrToStructure(message.LParam, typeof(HeaderNotification));
                    if (header.HeaderItem != IntPtr.Zero && header.Item >= 0 && header.Item < Columns.Count
                        && (Marshal.ReadInt32(header.HeaderItem) & 1) != 0)
                    {
                        int proposed = Marshal.ReadInt32(header.HeaderItem, 4);
                        Marshal.WriteInt32(header.HeaderItem, 4, Math.Max(MinimumColumnWidth(header.Item), proposed));
                    }
                }
            }
            if (message.Msg == ContextMenuMessage && message.LParam != new IntPtr(-1))
            {
                long coordinates = message.LParam.ToInt64();
                ContextMenuPoint = PointToClient(new Point((short)coordinates, (short)(coordinates >> 16)));
                try { base.WndProc(ref message); }
                finally { ContextMenuPoint = null; }
                return;
            }
            if (message.Msg == RightButtonDownMessage)
            {
                long coordinates = message.LParam.ToInt64();
                var location = new Point((short)(coordinates & 0xffff), (short)((coordinates >> 16) & 0xffff));
                ListViewItem item = HitTest(location).Item;
                if (item == null || !item.Selected)
                {
                    message.Result = IntPtr.Zero;
                    return;
                }
            }
            if ((message.Msg == LeftButtonDownMessage || message.Msg == 0x0203) && VirtualMode && VirtualListSize > 0)
            {
                long coordinates = message.LParam.ToInt64();
                var location = new Point((short)(coordinates & 0xffff), (short)(coordinates >> 16));
                ListViewItem hit = HitTest(location).Item;
                if (hit == null && location.Y >= GetItemRect(0).Top)
                {
                    message.Result = IntPtr.Zero;
                    return;
                }
                if (message.Msg == LeftButtonDownMessage && hit != null)
                {
                    int index = hit.Index;
                    if ((ModifierKeys & Keys.Shift) != 0 && selectionAnchor >= 0)
                    {
                        int first = Math.Min(selectionAnchor, index);
                        int last = Math.Max(selectionAnchor, index);
                        SelectedIndices.Clear();
                        for (int selected = first; selected <= last; selected++) SelectedIndices.Add(selected);
                        EnsureVisible(index);
                        Focus();
                        message.Result = IntPtr.Zero;
                        return;
                    }
                    selectionAnchor = index;
                }
            }
            base.WndProc(ref message);
        }
    }

    internal sealed class HorizontalWheelListView : SelectionPreservingListView
    {
        private const int MouseWheelMessage = 0x020A;
        private const int ShiftKey = 0x0004;
        private const int ControlKey = 0x0008;
        private const int HorizontalScrollBar = 0;
        private const int ListViewScrollMessage = 0x1014;
        private const int ScrollRangeAndPage = 0x0003;
        private const int WheelDelta = 120;
        private const int PixelsPerWheelNotch = 48;
        private int horizontalWheelDelta;

        [StructLayout(LayoutKind.Sequential)]
        private struct ScrollInfo
        {
            public uint Size;
            public uint Mask;
            public int Minimum;
            public int Maximum;
            public uint Page;
            public int Position;
            public int TrackPosition;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetScrollInfo(IntPtr handle, int bar, ref ScrollInfo info);

        [DllImport("user32.dll", EntryPoint = "SendMessage", CharSet = CharSet.Auto)]
        private static extern IntPtr SendListViewMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == MouseWheelMessage)
            {
                long keyState = message.WParam.ToInt64() & 0xffff;
                if ((keyState & ShiftKey) != 0 && (keyState & ControlKey) == 0)
                {
                    ScrollHorizontally((short)((message.WParam.ToInt64() >> 16) & 0xffff));
                    message.Result = IntPtr.Zero;
                    return;
                }
                horizontalWheelDelta = 0;
            }
            base.WndProc(ref message);
        }

        private void ScrollHorizontally(int delta)
        {
            if (delta == 0 || !HasHorizontalScrollRange())
            {
                horizontalWheelDelta = 0;
                return;
            }
            horizontalWheelDelta += delta;
            int notches = horizontalWheelDelta / WheelDelta;
            horizontalWheelDelta -= notches * WheelDelta;
            if (notches != 0) SendListViewMessage(Handle, ListViewScrollMessage, new IntPtr(-notches * PixelsPerWheelNotch), IntPtr.Zero);
        }

        private bool HasHorizontalScrollRange()
        {
            var info = new ScrollInfo { Size = (uint)Marshal.SizeOf(typeof(ScrollInfo)), Mask = ScrollRangeAndPage };
            if (!GetScrollInfo(Handle, HorizontalScrollBar, ref info)) return false;
            long maximumPosition = (long)info.Maximum - Math.Max(0L, (long)info.Page - 1L);
            return maximumPosition > info.Minimum;
        }
    }
}
