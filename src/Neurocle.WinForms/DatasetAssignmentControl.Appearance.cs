using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Neurocle.Application.Projects;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    internal sealed partial class DatasetAssignmentControl
    {
        private UiTheme appearance = UiTheme.GraphiteBlue;
        private Panel[] commandGroups;
        private TableLayoutPanel filterGrid;
        private Panel projectSearchBox;
        private Font listTextFont;
        private Font workspaceFont;
        private Font compactFont;
        private Font listMetricsFont;
        private Font compactListMetricsFont;
        private ImageList rowSpacing;
        private Label searchHint;
        private Label emptyResults;
        private Panel trainRatioFrame;
        private Panel testRatioFrame;
        private FlowLayoutPanel projectHeader;
        private Label projectCaption;
        private ComboBox projectSets;
        private bool? compactLayout;
        private int layoutDpi;
        private int listColumnsWidth;
        private bool sizingListColumns;
        private bool userSizedColumns;

        private void InitializeWorkspaceAppearance()
        {
            Padding = new Padding(1, 42, 1, 0);
            workspace.Padding = Padding.Empty;
            listPanel.Padding = new Padding(10, 8, 10, 8);
            actions.Padding = new Padding(8, 13, 4, 8);
            list.BorderStyle = BorderStyle.None;
            listTextFont = new Font("Microsoft JhengHei UI", 13.5F);
            workspaceFont = new Font(listTextFont.FontFamily, 15F);
            compactFont = new Font(listTextFont.FontFamily, 10.5F);
            listMetricsFont = new Font(listTextFont.FontFamily, 25F);
            compactListMetricsFont = new Font(listTextFont.FontFamily, 16F);
            list.Font = listMetricsFont;
            Disposed += (sender, args) =>
            {
                listTextFont.Dispose();
                workspaceFont.Dispose();
                compactFont.Dispose();
                listMetricsFont.Dispose();
                compactListMetricsFont.Dispose();
            };
            rowSpacing = new ImageList(components) { ImageSize = new Size(1, 44) };
            list.SmallImageList = rowSpacing;
            list.OwnerDraw = true;
            list.DrawColumnHeader += DrawDatasetHeader;
            list.DrawSubItem += DrawDatasetCell;
            list.GotFocus += (sender, args) => list.Invalidate();
            list.LostFocus += (sender, args) => list.Invalidate();
            list.ClientSizeChanged += (sender, args) => { SizeListColumns(); PositionEmptyResults(); };
            list.LocationChanged += (sender, args) => PositionEmptyResults();
            list.ColumnWidthChanged += (sender, args) =>
            {
                listColumnsWidth = list.Columns.Cast<ColumnHeader>().Sum(column => column.Width);
                if (!sizingListColumns) userSizedColumns = true;
            };
            listPanel.Paint += DrawSurfaceEdge;
            actions.Paint += DrawSurfaceEdge;
            emptyResults = new Label { Name = "emptyResults", Text = "沒有符合篩選條件的圖片", Height = 40, TextAlign = ContentAlignment.MiddleCenter, Visible = false };
            listPanel.Controls.Add(emptyResults);
            emptyResults.BringToFront();

            filters.Controls.Clear();
            filterGrid = new TableLayoutPanel { ColumnCount = 4, RowCount = 2, Height = 96, Margin = new Padding(0, 12, 0, 8) };
            Label[] labels = { setFilterLabel, classFilterLabel, annotationFilterLabel, retestFilterLabel };
            WorkspaceComboBox[] selectors = { setFilter, classFilter, annotationFilter, retestFilter };
            float[] widths = { 26.6F, 25.7F, 25.3F, 22.4F };
            for (int index = 0; index < selectors.Length; index++)
            {
                filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, widths[index]));
                labels[index].Margin = new Padding(6, 2, 0, 2);
                labels[index].Text = labels[index].Text.TrimEnd(' ', '：', ':');
                labels[index].Font = workspaceFont;
                selectors[index].Dock = DockStyle.Fill;
                selectors[index].Font = workspaceFont;
                selectors[index].ItemHeight = 36;
                selectors[index].Margin = new Padding(6, 0, index == 3 ? 4 : 30, 0);
                filterGrid.Controls.Add(labels[index], index, 0);
                filterGrid.Controls.Add(selectors[index], index, 1);
            }
            filterGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            filterGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            filters.Controls.AddRange(new Control[] { fileNameSearchLabel, fileNameSearch, filterGrid });
            filters.SetFlowBreak(fileNameSearch, true);

            SetCommand(trainButton, UiGlyph.Dataset);
            SetCommand(testButton, UiGlyph.Dataset);
            SetCommand(unassignedButton, UiGlyph.Unassigned);
            SetCommand(notUsedButton, UiGlyph.Blocked);
            SetCommand(retestButton, UiGlyph.Flag);
            SetCommand(splitSelectedButton, UiGlyph.Shuffle);
            SetCommand(splitAllButton, UiGlyph.Dataset);
            trainButton.Text = "Train";
            testButton.Text = "Test";
            retestButton.Text = "設為 Retest";
            retestSectionLabel.Text = "Retest";
            var retestRow = new Panel { Height = 71, Padding = new Padding(3, 15, 3, 0) };
            retestRow.Controls.Add(retestButton);
            actions.Controls.Clear();
            commandGroups = new[]
            {
                BuildCommandGroup(randomSplitLabel, Strings.DatasetRandomSplitDescription, 216, splitPercentages, splitActions),
                BuildCommandGroup(manualSplitLabel, Strings.DatasetManualSplitDescription, 216, manualActions),
                BuildCommandGroup(retestSectionLabel, Strings.DatasetRetestDescription, 136, retestRow)
            };
            trainLabel.Text = "Train";
            testLabel.Text = "Test";
            trainRatioFrame = WrapRatioInput(trainPercent, 1);
            testRatioFrame = WrapRatioInput(testPercent, 4);
            splitActions.Padding = new Padding(0, 4, 0, 0);
            manualActions.Padding = new Padding(0, 17, 0, 0);
            trainButton.Margin = testButton.Margin = new Padding(3, 3, 3, 10);
            actions.Controls.AddRange(commandGroups);
            SizeChanged += (sender, args) => UpdateWorkspaceWidths();
            DpiChangedAfterParent += (sender, args) =>
            {
                UpdateWorkspaceWidths();
                WorkspaceMenuRenderer.ApplyClearCommands(datasetMenu, clearRetestItem, clearClassItem, clearSetItem, appearance, workspaceFont, DeviceDpi);
            };
            UpdateWorkspaceWidths();
        }

        internal void AttachProjectHeader(FlowLayoutPanel header, Label caption, WorkspaceComboBox sets)
        {
            projectHeader = header;
            projectCaption = caption;
            projectSets = sets;
            sets.SelectedIndexChanged += (sender, args) => UpdateSelectedSetReadout(sets);
            UpdateSelectedSetReadout(sets);
            fileNameSearchLabel.Visible = false;
            header.Padding = new Padding(4, 4, 4, 0);
            caption.Text = "標註集：";
            caption.Font = sets.Font = fileNameSearch.Font = workspaceFont;
            caption.Margin = new Padding(0, 8, 0, 0);
            caption.MinimumSize = new Size(106, 0);
            projectSearchBox = new Panel { Height = 44, Padding = new Padding(47, 9, 12, 0), Margin = new Padding(28, 3, 3, 3) };
            fileNameSearch.BorderStyle = BorderStyle.None;
            fileNameSearch.Dock = DockStyle.Top;
            projectSearchBox.Controls.Add(fileNameSearch);
            searchHint = new Label { Text = fileNameSearch.AccessibleName + "…", AutoSize = true, Font = workspaceFont, Location = new Point(47, 8) };
            projectSearchBox.Controls.Add(searchHint);
            searchHint.BringToFront();
            searchHint.MouseDown += (sender, args) => fileNameSearch.Focus();
            fileNameSearch.TextChanged += (sender, args) => UpdateProjectSearchHint();
            fileNameSearch.GotFocus += (sender, args) => UpdateProjectSearchHint();
            fileNameSearch.LostFocus += (sender, args) => UpdateProjectSearchHint();
            projectSearchBox.Paint += DrawProjectSearch;
            projectSearchBox.MouseDown += (sender, args) => fileNameSearch.Focus();
            header.Controls.Add(projectSearchBox);
            header.Resize += (sender, args) => SizeProjectHeader();
            listPanel.Controls.Add(header);
            ConfigureProjectHeader(compactLayout == true);
        }

        private static void UpdateSelectedSetReadout(WorkspaceComboBox selector)
        {
            string display = selector.SelectedItem is AnnotationSet set ? $"{set.Name}（{set.Type.ToString().ToUpperInvariant()}）" : string.Empty;
            selector.UpdateReadout(display);
        }

        private Panel WrapRatioInput(WorkspaceRatioInput input, int column)
        {
            var frame = new Panel { Width = 64, Height = 40 };
            frame.Controls.Add(input);
            splitPercentages.Controls.Add(frame, column, 0);
            frame.Paint += DrawSurfaceEdge;
            frame.Layout += (sender, args) =>
            {
                int inset = Math.Max(2, 2 * DeviceDpi / 96);
                input.SetBounds(inset, Math.Max(1, (frame.ClientSize.Height - input.Height) / 2), Math.Max(1, frame.ClientSize.Width - inset * 2), input.Height);
            };
            frame.PerformLayout();
            return frame;
        }

        private void ConfigureProjectHeader(bool compact)
        {
            if (projectHeader == null) return;
            Font font = compact ? compactFont : workspaceFont;
            projectCaption.Font = projectSets.Font = fileNameSearch.Font = searchHint.Font = font;
            projectCaption.MinimumSize = new Size(ScaleLayout(compact ? 62 : 106), 0);
            projectCaption.Margin = new Padding(0, ScaleLayout(compact ? 5 : 8), 0, 0);
            projectSearchBox.Height = ScaleLayout(compact ? 30 : 44);
            projectSearchBox.Padding = new Padding(ScaleLayout(compact ? 30 : 47), ScaleLayout(compact ? 5 : 9), ScaleLayout(compact ? 7 : 12), 0);
            int spacing = ScaleLayout(3);
            projectSearchBox.Margin = new Padding(ScaleLayout(compact ? 6 : 39), spacing, spacing, spacing);
            searchHint.Location = new Point(projectSearchBox.Padding.Left, projectSearchBox.Padding.Top - 1);
            projectSets.ItemHeight = ScaleLayout(compact ? 24 : 40);
            SizeProjectHeader();
        }

        private void SizeProjectHeader()
        {
            bool compact = compactLayout == true;
            int width = projectHeader.ClientSize.Width - projectHeader.Padding.Horizontal - projectCaption.Width - projectCaption.Margin.Horizontal
                - projectSets.Margin.Horizontal - projectSearchBox.Margin.Horizontal;
            projectSets.Width = Math.Max(ScaleLayout(compact ? 84 : 134), width * 46 / 100 + (compact ? 0 : ScaleLayout(6)));
            projectSearchBox.Width = Math.Max(ScaleLayout(compact ? 102 : 150), width - projectSets.Width - (compact ? 0 : ScaleLayout(6)));
        }

        private void UpdateProjectSearchHint()
        {
            searchHint.Visible = !fileNameSearch.Focused && fileNameSearch.TextLength == 0;
            projectSearchBox.Invalidate();
        }

        internal void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            theme.ColorSurface(this, theme.Background);
            theme.ColorSurface(workspace, theme.Background);
            theme.ColorSurface(listPanel, theme.Input);
            theme.ColorSurface(filters, theme.Input);
            theme.ColorSurface(filterGrid, theme.Input);
            theme.ColorSurface(actions, theme.Input);
            theme.ColorSurface(list, theme.Input);
            theme.ColorSurface(emptyResults, theme.Input);
            theme.ColorSurface(trainRatioFrame, theme.Input);
            theme.ColorSurface(testRatioFrame, theme.Input);
            if (projectSearchBox != null)
            {
                theme.ColorSurface(projectSearchBox, theme.Input);
                theme.ColorSurface(searchHint, theme.Input);
                searchHint.ForeColor = theme.Muted;
                projectSearchBox.Invalidate();
            }
            theme.ColorSurface(fileNameSearch, theme.Input);
            trainPercent.ApplyTheme(theme);
            testPercent.ApplyTheme(theme);
            foreach (WorkspaceComboBox filter in new[] { setFilter, classFilter, annotationFilter, retestFilter })
                filter.ApplyTheme(theme);
            foreach (Panel card in commandGroups)
            {
                theme.ColorSurface(card, theme.Input);
                card.Invalidate();
            }
            foreach (Label heading in new[] { manualSplitLabel, randomSplitLabel, retestSectionLabel })
                theme.ColorSurface(heading, theme.Panel);
            foreach (ThemeButton command in new[] { trainButton, testButton, unassignedButton, notUsedButton, retestButton, splitSelectedButton, splitAllButton })
                command.ApplyTheme(theme);
            WorkspaceMenuRenderer.ApplyClearCommands(datasetMenu, clearRetestItem, clearClassItem, clearSetItem, theme, workspaceFont, DeviceDpi);
            listPanel.Invalidate();
            actions.Invalidate();
            list.Invalidate();
        }

        private static void SetCommand(ThemeButton button, UiGlyph glyph)
        {
            button.Glyph = glyph;
            button.GlyphSize = 32;
            button.TextSize = 14F;
            button.CenterContent = true;
            button.AutoSize = false;
            button.MinimumSize = new Size(1, 54);
            button.Height = 54;
            button.Dock = DockStyle.Top;
        }

        private Panel BuildCommandGroup(Label title, string description, int height, params Control[] rows)
        {
            var group = new Panel
            {
                AccessibleName = title.Text,
                AccessibleDescription = description,
                Height = height,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(10, 1, 10, 10)
            };
            title.AutoSize = false;
            title.Height = 48;
            title.Font = workspaceFont;
            title.Padding = new Padding(4, 0, 0, 0);
            title.Dock = DockStyle.Top;
            title.TextAlign = ContentAlignment.MiddleLeft;
            for (int index = rows.Length - 1; index >= 0; index--)
            {
                rows[index].Dock = DockStyle.Top;
                group.Controls.Add(rows[index]);
            }
            group.Controls.Add(title);
            group.Paint += DrawSurfaceEdge;
            return group;
        }

        private void UpdateWorkspaceWidths()
        {
            int scale = DeviceDpi;
            bool compact = ClientSize.Width < 810 * scale / 96 || ClientSize.Height < 390 * scale / 96;
            if (compactLayout != compact || layoutDpi != scale) ConfigureCompactLayout(compact, scale);
            int sidebar = Math.Min(392 * scale / 96, Math.Max(174 * scale / 96, ClientSize.Width / 3));
            workspace.ColumnStyles[1].Width = sidebar;
            int cardWidth = Math.Max(1, sidebar - 12 * scale / 96 - (compact ? SystemInformation.VerticalScrollBarWidth : 0));
            foreach (Panel group in commandGroups) group.Width = cardWidth;
            filterGrid.Width = Math.Max(1, ClientSize.Width - sidebar - ScaleLayout(compact ? 14 : 31));
            SizeListColumns();
        }

        private int ScaleLayout(int pixels) { return pixels * layoutDpi / 96; }

        private void ConfigureCompactLayout(bool compact, int dpi)
        {
            compactLayout = compact;
            layoutDpi = dpi;
            Padding = new Padding(ScaleLayout(1), ScaleLayout(compact ? 5 : 42), ScaleLayout(1), 0);
            int horizontalListInset = ScaleLayout(compact ? 4 : 10);
            int verticalListInset = ScaleLayout(compact ? 3 : 8);
            listPanel.Padding = new Padding(horizontalListInset, verticalListInset, horizontalListInset, verticalListInset);
            filterGrid.Height = ScaleLayout(compact ? 58 : 96);
            filterGrid.Margin = new Padding(0, ScaleLayout(compact ? 2 : 12), 0, ScaleLayout(compact ? 3 : 8));
            filterGrid.RowStyles[0].Height = ScaleLayout(compact ? 21 : 39);
            Font font = compact ? compactFont : workspaceFont;
            foreach (Control filter in filterGrid.Controls)
            {
                filter.Font = font;
                if (filter is WorkspaceComboBox selector)
                {
                    selector.ItemHeight = ScaleLayout(compact ? 23 : 36);
                    selector.Margin = new Padding(ScaleLayout(6), 0, ScaleLayout(compact || filter == retestFilter ? 4 : 30), 0);
                }
            }
            list.Font = compact ? compactListMetricsFont : listMetricsFont;
            rowSpacing.ImageSize = new Size(1, Math.Min(256, ScaleLayout(compact ? 29 : 44)));
            emptyResults.Font = font;
            ConfigureProjectHeader(compact);

            splitPercentages.SuspendLayout();
            splitPercentages.RowCount = compact ? 2 : 1;
            splitPercentages.RowStyles.Clear();
            splitPercentages.RowStyles.Add(new RowStyle(SizeType.Absolute, ScaleLayout(compact ? 40 : 82)));
            if (compact) splitPercentages.RowStyles.Add(new RowStyle(SizeType.Absolute, ScaleLayout(40)));
            ColumnStyle ratioColumn = splitPercentages.ColumnStyles[2];
            ColumnStyle ratioExtension = splitPercentages.ColumnStyles[3];
            ratioColumn.SizeType = ratioExtension.SizeType = compact ? SizeType.Absolute : SizeType.Percent;
            ratioColumn.Width = compact ? ScaleLayout(52) : 11F;
            ratioExtension.Width = compact ? 0F : 19.5F;
            Control[] items = { trainLabel, trainRatioFrame, trainPercentSuffix, testLabel, testRatioFrame, testPercentSuffix };
            for (int index = 0; index < items.Length; index++)
            {
                Control item = items[index];
                item.Anchor = AnchorStyles.Left;
                item.Margin = new Padding(ScaleLayout(3), 0, 0, 0);
                item.Font = font;
                splitPercentages.SetColumnSpan(item, 1);
                splitPercentages.SetCellPosition(item, new TableLayoutPanelCellPosition(compact ? index % 3 * 2 : index, compact ? index / 3 : 0));
                if (compact) splitPercentages.SetColumnSpan(item, 2);
                if (item is Panel) item.Size = new Size(ScaleLayout(compact ? 49 : 64), ScaleLayout(compact ? 34 : 40));
            }
            splitPercentages.ResumeLayout();
            foreach (ThemeButton command in new[] { trainButton, testButton, unassignedButton, notUsedButton, retestButton, splitSelectedButton, splitAllButton })
            {
                command.GlyphSize = compact ? 18 : 32;
                command.TextSize = compact ? 9F : 14F;
            }
            PositionEmptyResults();
        }

        private void PositionEmptyResults()
        {
            if (emptyResults == null) return;
            int headerHeight = ScaleLayout(compactLayout == true ? 32 : 47);
            int messageTop = headerHeight + ScaleLayout(compactLayout == true ? 2 : 18);
            emptyResults.SetBounds(list.Left, list.Top + messageTop, list.ClientSize.Width, Math.Max(1, Math.Min(ScaleLayout(40), list.Height - messageTop)));
        }

        private void SizeListColumns(bool force = false)
        {
            int width = Math.Max(650 * DeviceDpi / 96, list.ClientSize.Width);
            if (sizingListColumns || (!force && listColumnsWidth == width)) return;
            if (!force && userSizedColumns) return;
            if (force) userSizedColumns = false;
            sizingListColumns = true;
            try
            {
                bool hasCount = list.Columns.Contains(annotationCountColumn);
                int weights = hasCount ? 100 : 86;
                sequenceColumn.Width = width * 9 / weights;
                fileNameColumn.Width = width * 20 / weights;
                datasetColumn.Width = width * 15 / weights;
                classColumn.Width = width * 15 / weights;
                annotatedColumn.Width = width * 15 / weights;
                if (hasCount) annotationCountColumn.Width = width * 14 / weights;
                retestColumn.Width = width - list.Columns.Cast<ColumnHeader>().Where(column => column != retestColumn).Sum(column => column.Width);
                listColumnsWidth = width;
            }
            finally { sizingListColumns = false; }
        }

        private void DrawSurfaceEdge(object sender, PaintEventArgs e)
        {
            Rectangle bounds = ((Control)sender).ClientRectangle;
            if (bounds.Width < 2 || bounds.Height < 2) return;
            bounds.Width--;
            bounds.Height--;
            using (var frame = UiTheme.RoundedFrame(bounds, 6 * DeviceDpi / 96))
            using (var pen = new Pen(appearance.Border))
                e.Graphics.DrawPath(pen, frame);
        }

        private void DrawProjectSearch(object sender, PaintEventArgs e)
        {
            DrawSurfaceEdge(sender, e);
            int size = ScaleLayout(compactLayout == true ? 16 : 22);
            UiGlyphs.Draw(e.Graphics, UiGlyph.Search, new Rectangle(ScaleLayout(compactLayout == true ? 7 : 12), (projectSearchBox.Height - size) / 2, size, size), appearance.Text);
        }

        private void DrawDatasetHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            UiTheme.Fill(e.Graphics, appearance.ListHeader, e.Bounds);
            string heading = e.Header == annotationCountColumn ? "標註數" : e.Header == retestColumn ? "再測試" : e.Header.Text;
            Rectangle bounds = AdjustColumnTextBounds(e.Bounds, e.ColumnIndex, header: true);
            PaintCellText(e.Graphics, heading, bounds, appearance.Text, e.ColumnIndex > 1);
        }

        private void DrawDatasetCell(object sender, DrawListViewSubItemEventArgs e)
        {
            bool selected = list.SelectedIndices.Contains(e.ItemIndex);
            Color fill = selected ? appearance.Selection : appearance.Input;
            Color text = selected ? appearance.SelectionText : appearance.Text;
            UiTheme.Fill(e.Graphics, appearance.Input, e.Bounds);
            if (selected)
            {
                var row = new Rectangle(0, e.Bounds.Top, listColumnsWidth - 1, e.Bounds.Height - 1);
                GraphicsState state = e.Graphics.Save();
                e.Graphics.SetClip(e.Bounds, CombineMode.Intersect);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var frame = UiTheme.RoundedFrame(row, 5 * DeviceDpi / 96))
                using (var brush = new SolidBrush(fill))
                using (var border = new Pen(appearance.Focus))
                {
                    e.Graphics.FillPath(brush, frame);
                    e.Graphics.DrawPath(border, frame);
                }
                e.Graphics.Restore(state);
            }
            else using (var edge = new Pen(appearance.Border))
                e.Graphics.DrawLine(edge, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            Rectangle bounds = AdjustColumnTextBounds(e.Bounds, e.ColumnIndex, header: false);
            string display = e.SubItem.Text;
            if (e.ColumnIndex == 2)
            {
                if (display == Strings.DatasetTrain) display = "Train";
                else if (display == Strings.DatasetTest) display = "Test";
            }
            PaintCellText(e.Graphics, display, bounds, text, e.ColumnIndex > 1);
        }

        private Rectangle AdjustColumnTextBounds(Rectangle bounds, int column, bool header)
        {
            int inset = (column == 0 ? (header ? 12 : 24) : column == 1 ? 10 : 0) * DeviceDpi / 96;
            bounds.X += inset;
            bounds.Width -= inset;
            return bounds;
        }

        private void PaintCellText(Graphics graphics, string text, Rectangle bounds, Color color, bool center)
        {
            bounds.Inflate(-8 * DeviceDpi / 96, 0);
            if (bounds.Width <= 0) return;
            TextRenderer.DrawText(graphics, text, compactLayout == true ? compactFont : listTextFont, bounds, color, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis
                | TextFormatFlags.VerticalCenter | (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }

    }

    internal class WorkspaceNumericUpDown : NumericUpDown
    {
        private readonly TextBox editor;
        private readonly Control spinButtons;
        private UiTheme appearance = UiTheme.GraphiteBlue;

        public WorkspaceNumericUpDown()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            editor = Controls.OfType<TextBox>().Single();
            spinButtons = Controls.Cast<Control>().Single(control => !ReferenceEquals(control, editor));
            AutoSize = false;
            Height = 40;
            BorderStyle = BorderStyle.None;
            TextAlign = HorizontalAlignment.Center;
            spinButtons.Visible = false;
        }

        internal void ApplyTheme(UiTheme theme)
        {
            appearance = theme;
            theme.ColorSurface(this, theme.Input);
            theme.ColorSurface(editor, theme.Input);
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs args)
        {
            base.OnLayout(args);
            if (editor != null) ArrangeEditor();
        }

        protected override void OnVisibleChanged(EventArgs args)
        {
            base.OnVisibleChanged(args);
            if (Visible && editor != null) ArrangeEditor();
        }

        private void ArrangeEditor()
        {
            int inset = 4 * DeviceDpi / 96;
            int width = Math.Max(1, ClientSize.Width - inset * 2 - ArrowWidth);
            int editHeight = editor.PreferredHeight;
            editor.SetBounds(inset, Math.Max(1, (ClientSize.Height - editHeight) / 2), width, editHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiTheme.Fill(e.Graphics, appearance.Input, ClientRectangle);
            int width = Math.Max(18, 22 * DeviceDpi / 96);
            int x = ClientSize.Width - width;
            using (var separator = new Pen(appearance.Border)) e.Graphics.DrawLine(separator, x, 4, x, ClientSize.Height - 4);
            using (var brush = new SolidBrush(Enabled ? appearance.Text : appearance.DisabledText))
            {
                Point[] up = { new Point(x + width / 2, 9), new Point(x + 6, 17), new Point(x + width - 6, 17) };
                Point[] down = { new Point(x + 6, ClientSize.Height - 17), new Point(x + width - 6, ClientSize.Height - 17), new Point(x + width / 2, ClientSize.Height - 9) };
                e.Graphics.FillPolygon(brush, up);
                e.Graphics.FillPolygon(brush, down);
            }
        }

        private int ArrowWidth { get { return Math.Max(18, 22 * DeviceDpi / 96); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.X >= ClientSize.Width - ArrowWidth)
            {
                if (e.Y < ClientSize.Height / 2) UpButton(); else DownButton();
                Focus();
                return;
            }
            base.OnMouseDown(e);
        }
    }

    internal sealed class WorkspaceRatioInput : WorkspaceNumericUpDown
    {
    }
}
