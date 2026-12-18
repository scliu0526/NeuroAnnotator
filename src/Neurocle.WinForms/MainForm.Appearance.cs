using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    public sealed partial class MainForm
    {
        private const int MinimumImageBrowserWidth = 240;
        private const int MinimumCanvasWidth = 240;
        private const int MinimumAnnotationSidebarWidth = 220;
        private int imagesBrowserWidth = ImageBrowserWidth;
        private int annotationBrowserWidth = AnnotationBrowserWidth;
        private int exportBrowserWidth = 448;
        private int annotationSidebarWidth = 268;
        private Splitter imagesBrowserSplitter;
        private Splitter annotationBrowserSplitter;
        private Splitter exportBrowserSplitter;
        private Splitter annotationSidebarSplitter;
        private static readonly UiGlyph[] PageGlyphs = { UiGlyph.Images, UiGlyph.Annotation, UiGlyph.Dataset, UiGlyph.Export };
        private static readonly int[] DesktopPageLabelOffsets = { 119, 319, 515, 777 };
        private UiTheme appearance = UiTheme.GraphiteBlue;
        private readonly AppearancePreference appearancePreference;
        private ThemeButton appearanceSettingsButton;
        private FlowLayoutPanel imageFooter;
        private FlowLayoutPanel annotationFooter;
        private ThemeButton[] annotationButtons;
        private bool compactWorkspace;

        private void InitializeAppearance()
        {
            appearanceSettingsButton.Glyph = UiGlyph.Settings;
            appearanceSettingsButton.GlyphSize = 38;
            appearanceSettingsButton.ShowBorder = false;
            appearanceSettingsButton.UseParentSurface = true;
            annotationToolTips.SetToolTip(appearanceSettingsButton, appearanceSettingsButton.AccessibleName);
            ((ThemeButton)importImagesButton).Glyph = UiGlyph.ImportImages;
            ((ThemeButton)importFolderButton).Glyph = UiGlyph.ImportFolder;
            ((ThemeButton)imageFit).Glyph = UiGlyph.Fit;
            var deleteSelected = (ThemeButton)deleteSelectedImagesButton;
            deleteSelected.Glyph = UiGlyph.Delete;
            deleteSelected.Destructive = true;
            var deleteAll = (ThemeButton)deleteAllImagesButton;
            deleteAll.Glyph = UiGlyph.DeleteAll;
            deleteAll.Destructive = true;
            foreach (ThemeButton action in imageControls.Controls)
            {
                action.ShowBorder = false;
                action.GlyphSize = 36;
                action.TextSize = 15F;
            }
            ((ThemeButton)importImagesButton).ShowSeparator = true;
            ((ThemeButton)importFolderButton).ShowSeparator = true;
            ((ThemeButton)imageFit).GlyphSize = 31;
            ((ThemeButton)imageFit).TextSize = 15F;
            ((ThemeButton)imageFit).OverlayOnCanvas = true;
            fit.Glyph = ((ThemeButton)imageFit).Glyph;
            fit.GlyphSize = 18;
            fit.GlyphTextGap = 6;
            fit.CenterContent = true;
            annotationZoomIn.Glyph = UiGlyph.Add;
            annotationZoomOut.Glyph = UiGlyph.Subtract;
            newSet.Glyph = addClass.Glyph = UiGlyph.Add;
            addClass.ShowBorder = false;
            addClass.UseParentSurface = true;
            addClass.GlyphSize = 30;
            renameSet.Glyph = UiGlyph.Edit;
            deleteSet.Glyph = UiGlyph.Delete;
            deleteSet.Destructive = true;
            importAnnotationButton.Glyph = UiGlyph.ImportFile;
            foreach (ThemeButton command in new[] { newSet, renameSet, deleteSet, importAnnotationButton, addClass })
                annotationToolTips.SetToolTip(command, command.AccessibleName);
            foreach (ThemeButton command in new[] { newSet, renameSet, deleteSet, importAnnotationButton })
                command.GlyphSize = 30;
            annotationButtons = new[] { newSet, renameSet, deleteSet, importAnnotationButton, addClass, fit, showAnnotations, showAlignmentGuides, annotationZoomIn, annotationZoomOut,
                obdSelect, obdRectangle, segSelect, segRectangle, segEllipse, segPolygon, segBrush, segLine, segEraser };
            imageCanvas.AlignmentGuidesVisible = canvas.AlignmentGuidesVisible = true;
            SetAnnotationsVisible(canvas.AnnotationsVisible);
            showAlignmentGuides.Text = string.Empty;
            showAlignmentGuides.Glyph = UiGlyph.Eye;
            showAlignmentGuides.AccessibleName = "隱藏輔助線";
            imageCanvas.Paint += DrawEmptyImagePreview;
            annotationTools.Paint += DrawWorkspaceEdge;
            annotationSidebar.Paint += DrawWorkspaceEdge;
            annotationClassHeader.Paint += DrawAnnotationClassHeader;
            annotationOpacityFrame.Paint += (sender, args) =>
            {
                Rectangle borderBounds = new Rectangle(0, 0, annotationOpacitySuffix.Left - 3 * DeviceDpi / 96, annotationOpacityFrame.Height - 1);
                UiTheme.Fill(args.Graphics, appearance.Input, borderBounds);
                using (var border = new Pen(appearance.Border)) args.Graphics.DrawRectangle(border, borderBounds);
            };
            annotationHeader.Paint += (sender, args) =>
            {
                if (compactWorkspace) return;
                using (var divider = new Pen(appearance.Border))
                    DrawAnnotationDivider(args.Graphics, divider, deleteSet, importAnnotationButton);
            };
            annotationFooter.Paint += DrawAnnotationFooter;
            annotationOpacityFrame.Layout += (sender, args) =>
            {
                int inset = Math.Max(2, 3 * DeviceDpi / 96);
                int height = Math.Min(annotationOpacityValue.PreferredSize.Height, Math.Max(1, annotationOpacityFrame.ClientSize.Height - inset * 2));
                annotationOpacityValue.SetBounds(inset, (annotationOpacityFrame.ClientSize.Height - height) / 2,
                    Math.Max(1, annotationOpacityFrame.ClientSize.Width - annotationOpacitySuffix.Width - inset * 4), height);
                annotationOpacitySuffix.SetBounds(annotationOpacityValue.Right + inset * 2, annotationOpacityFrame.Padding.Top,
                    annotationOpacitySuffix.Width, Math.Max(0, annotationOpacityFrame.ClientSize.Height - annotationOpacityFrame.Padding.Vertical));
            };
            annotationClasses.Resize += (sender, args) => ResizeAnnotationClassButtons();
            imageCanvas.ImageLoaded += (path, version, success) => UpdateImageCommands();
            imageBrowser.SelectionChanged += (sender, args) => UpdateImageCommands();
            status.TextChanged += (sender, args) => UpdateWorkspaceStatusColor();
            datasetAssignments.AttachProjectHeader(datasetHeader, datasetSetLabel, datasetAnnotationSets);
            InitializeExportWorkspace();
            InitializeWorkspaceSplitters();
            imageZoom.OnCanvas = zoom.OnCanvas = true;
            zoom.ShowClosedFrame = false;
            UpdateZoomText();
            ApplyAppearance(appearance);
            UpdateImageCommands();
            UpdateCompactWorkspace();
            PositionAppearanceSettings();
        }

        private void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            theme.ColorSurface(this, theme.Background);
            theme.ColorSurface(menu, theme.Background);
            ApplyWorkspaceChrome(theme);
            theme.ColorSurface(status, theme.Background);
            UpdateWorkspaceStatusColor();
            theme.ColorSurface(imagesPage, theme.Canvas);
            theme.ColorSurface(imageHeader, theme.Panel);
            theme.ColorSurface(imageFooter, theme.Canvas);
            theme.ColorSurface(imageZoom, theme.Input);
            imageZoom.ApplyTheme(theme);
            zoom.ApplyTheme(theme);
            annotationSets.ApplyTheme(theme);
            datasetAnnotationSets.ApplyTheme(theme);
            theme.ColorSurface(datasetPage, theme.Background);
            datasetAssignments.ApplyAppearance(theme);
            if (importQueueForm != null && !importQueueForm.IsDisposed) importQueueForm.ApplyAppearance(theme);
            ApplyExportWorkspaceAppearance(theme);
            foreach (Splitter splitter in new[] { imagesBrowserSplitter, annotationBrowserSplitter, exportBrowserSplitter, annotationSidebarSplitter })
                if (splitter != null) theme.ColorSurface(splitter, theme.Border);
            theme.ColorSurface(imageCanvasHost, theme.Canvas);
            theme.ColorSurface(imageCanvas, theme.Canvas);
            imageBrowser.ApplyAppearance(theme);
            appearanceSettingsButton.ApplyTheme(theme);
            ((ThemeButton)importImagesButton).ApplyTheme(theme);
            ((ThemeButton)importFolderButton).ApplyTheme(theme);
            ((ThemeButton)deleteSelectedImagesButton).ApplyTheme(theme);
            ((ThemeButton)deleteAllImagesButton).ApplyTheme(theme);
            ((ThemeButton)imageFit).ApplyTheme(theme);
            pages.Theme = theme;
            theme.ColorSurface(annotationPage, theme.Background);
            theme.ColorSurface(annotationCanvasHost, theme.Canvas);
            theme.ColorSurface(canvas, theme.Canvas);
            foreach (Control panel in new Control[] { annotationHeader, annotationFooter, annotationClassHeader, segWidths })
                theme.ColorSurface(panel, theme.Panel);
            foreach (Control label in new Control[] { annotationVisibilityLabel, alignmentGuidesLabel })
            {
                theme.ColorSurface(label, theme.Panel);
                theme.ColorSurface(label.Parent, theme.Panel);
            }
            foreach (Control rail in new Control[] { annotationTools, annotationSidebar, annotationClasses })
                theme.ColorSurface(rail, theme.Input);
            foreach (Control input in new Control[] { annotationSets, zoom, segStrokeWidth })
                theme.ColorSurface(input, theme.Input);
            annotationOpacityValue.ApplyTheme(theme);
            ((WorkspaceNumericUpDown)segStrokeWidth).ApplyTheme(theme);
            theme.ColorSurface(annotationOpacityFrame, theme.Panel);
            theme.ColorSurface(annotationOpacitySuffix, theme.Panel);
            theme.ColorSurface(annotationOpacity, theme.Panel);
            theme.ColorSurface(segStrokeWidthSlider, theme.Panel);
            annotationOpacity.ApplyTheme(theme);
            segStrokeWidthSlider.ApplyTheme(theme);
            addClass.RestingBackground = theme.Panel;
            foreach (ThemeButton button in annotationButtons) button.ApplyTheme(theme);
            RefreshAnnotationToolButtons();
            foreach (ClassLabelButton button in annotationClasses.Controls)
            {
                button.Theme = theme;
                button.Invalidate();
            }
            pages.Invalidate();
        }

        private void DrawWorkspaceEdge(object sender, PaintEventArgs args)
        {
            var control = (Control)sender;
            var bounds = control.ClientRectangle;
            if (bounds.Width < 2 || bounds.Height < 2) return;
            using (var border = new Pen(appearance.Border))
                args.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }

        private void DrawAnnotationClassHeader(object sender, PaintEventArgs args)
        {
            Rectangle bounds = annotationClassHeader.ClientRectangle;
            bounds.Width -= 1;
            bounds.Height -= annotationClassHeader.Padding.Bottom;
            if (bounds.Width <= 2 || bounds.Height <= 2) return;
            using (var frame = UiTheme.RoundedFrame(bounds, 6 * DeviceDpi / 96))
            using (var border = new Pen(appearance.Border))
                args.Graphics.DrawPath(border, frame);
        }

        private void DrawAnnotationFooter(object sender, PaintEventArgs args)
        {
            DrawWorkspaceEdge(sender, args);
            if (compactWorkspace) return;
            using (var divider = new Pen(appearance.Border))
            {
                DrawAnnotationDivider(args.Graphics, divider, showAnnotations, segOpacityLabel);
                DrawAnnotationDivider(args.Graphics, divider, annotationOpacityFrame, annotationZoomOut);
            }
        }

        private void DrawAnnotationDivider(Graphics graphics, Pen divider, Control left, Control right)
        {
            if (left.Parent != annotationFooter && left.Parent?.Parent == annotationFooter) left = left.Parent;
            if (right.Parent != annotationFooter && right.Parent?.Parent == annotationFooter) right = right.Parent;
            int inset = 4 * DeviceDpi / 96;
            if (right.Left - left.Right < 2 * inset || right.Top >= left.Bottom || left.Top >= right.Bottom) return;
            int x = (left.Right + right.Left) / 2;
            graphics.DrawLine(divider, x, left.Top + inset, x, left.Bottom - inset);
        }

        private void UpdateWorkspaceStatusColor()
        {
            bool projectNameOnly = project != null && status.Text == System.IO.Path.GetFileName(project.ProjectPath);
            status.ForeColor = status.Text == Strings.OfflineStatus || projectNameOnly ? appearance.Background : appearance.Text;
            workspaceBrand.ToolTipText = project == null ? "NeuroAnnotator" : System.IO.Path.GetFileName(project.ProjectPath);
            workspaceBrand.AccessibleDescription = workspaceBrand.ToolTipText;
        }

        private void AppearanceSettings_Click(object sender, EventArgs args)
        {
            using (var dialog = new AppearanceDialog(appearance, appearancePreference))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) ApplyAppearance(dialog.Selection);
            }
        }

        private void Pages_Layout(object sender, LayoutEventArgs args)
        {
            PositionAppearanceSettings();
            if (imageControls == null || imageControls.Controls.Count == 0 || annotationPage?.Parent != pages) return;
            int gap = 12 * DeviceDpi / 96;
            int labelBudget = pages.TabPages.Cast<TabPage>().Sum(page => TextRenderer.MeasureText(page.Text, pages.Font).Width);
            int tabPadding = Math.Max(6, Math.Min(81 * DeviceDpi / 96, (pages.ClientSize.Width - appearanceSettingsButton.Width - gap - labelBudget) / (pages.TabCount * 2)));
            if (pages.Padding.X != tabPadding) pages.Padding = new Point(tabPadding, 0);
            Rectangle display = pages.DisplayRectangle;
            if (display.Width <= 0 || display.Height <= 0) return;
            int height = Math.Max((compactWorkspace ? 56 : 78) * DeviceDpi / 96, imageControls.GetPreferredSize(new Size(display.Width, 0)).Height);
            var minimumSize = new Size(0, height);
            if (annotationHeader.MinimumSize != minimumSize) annotationHeader.MinimumSize = minimumSize;
            imageHeader.Height = Math.Max(height, annotationHeader.Height);
            ResizeImageBrowserForWorkspace();
            AlignAnnotationFooter();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (annotationButtons != null) UpdateCompactWorkspace();
            base.OnLayout(e);
        }

        private void UpdateCompactWorkspace()
        {
            bool compact = ClientSize.Width < 1280 * DeviceDpi / 96 || ClientSize.Height < 550 * DeviceDpi / 96;
            if (compact == compactWorkspace) return;
            compactWorkspace = compact;
            int dpi = DeviceDpi;
            pages.ItemSize = new Size(0, (compact ? 48 : 78) * dpi / 96);
            menu.Height = (compact ? 36 : 43) * dpi / 96;
            appearanceSettingsButton.Height = (compact ? 40 : 64) * dpi / 96;
            appearanceSettingsButton.GlyphSize = compact ? 30 : 38;
            annotationFooter.MinimumSize = new Size(0, (compact ? 58 : 77) * dpi / 96);
            int footerInset = 12 * dpi / 96;
            annotationFooter.Padding = new Padding(footerInset, (compact ? 4 : 13) * dpi / 96, footerInset, 0);
            int imageFooterInset = 4 * dpi / 96;
            imageFooter.Padding = new Padding(imageFooterInset, (compact ? 3 : 12) * dpi / 96, imageFooterInset, 0);
            annotationSets.Width = (compact ? 178 : 308) * dpi / 96;
            annotationSetCaption.Visible = !compact;
            annotationHeader.Padding = compact ? new Padding(8, 4, 8, 1) : new Padding(6, 12, 12, 6);
            annotationClassHeader.Height = (compact ? 48 : 58) * dpi / 96;
            annotationSets.Margin = compact ? new Padding(4, 8, 12, 3) : new Padding(4, 8, 28, 3);
            foreach (ThemeButton button in new[] { newSet, renameSet, deleteSet })
            {
                button.Size = new Size((compact ? 34 : 44) * dpi / 96, (compact ? 34 : 44) * dpi / 96);
                button.Margin = compact ? new Padding(3) : new Padding(3, 7, 19, 3);
            }
            importAnnotationButton.Size = new Size((compact ? 40 : 114) * dpi / 96, (compact ? 34 : 44) * dpi / 96);
            importAnnotationButton.Margin = compact ? new Padding(3) : new Padding(42, 7, 3, 3);
            importAnnotationButton.Text = compact ? string.Empty : "匯入";
            UpdateAnnotationSetReadout();
            zoom.Width = (compact ? 72 : 84) * dpi / 96;
            ((ThemeButton)imageFit).TextSize = compact ? 12F : 15F;
            ((ThemeButton)imageFit).GlyphSize = compact ? 26 : 31;
            fit.GlyphSize = compact ? 16 : 18;
            annotationOpacity.Width = (compact ? 100 : 218) * dpi / 96;
            annotationOpacityFrame.Size = new Size(94 * dpi / 96, (compact ? 34 : 38) * dpi / 96);
            annotationOpacityFrame.Margin = compact ? new Padding(3) : new Padding(3, 6, 42, 3);
            showAnnotations.Margin = new Padding(3);
            showAlignmentGuides.Margin = new Padding(3);
            annotationZoomOut.Margin = compact ? new Padding(3) : new Padding(25, 3, 3, 3);
            annotationTools.Padding = new Padding((compact ? 3 : 0) * dpi / 96, (compact ? 0 : 23) * dpi / 96, 0, 0);
            annotationZoomIn.Width = annotationZoomOut.Width = (compact ? 38 : 44) * dpi / 96;
            var widths = compact ? new[] { 122, 132, 143, 143 } : new[] { 184, 220, 239, 234 };
            for (int index = 0; index < widths.Length; index++)
            {
                var command = (ThemeButton)imageControls.Controls[index];
                command.Size = new Size(widths[index] * dpi / 96, (compact ? 38 : 62) * dpi / 96);
                command.TextSize = compact ? 10F : 15F;
                command.GlyphSize = compact ? 22 : 36;
            }
            AlignImageFooter();
        }

        private void UpdateAnnotationSetReadout()
        {
            var selected = SelectedAnnotationSet;
            annotationSets.UpdateReadout(selected == null ? string.Empty : compactWorkspace ? selected.ToString() : selected.Name);
        }

        private void PositionAppearanceSettings()
        {
            if (pages == null || pages.TabCount == 0 || appearanceSettingsButton?.Parent != this) return;
            Rectangle header = pages.GetTabRect(0);
            int spacing = Math.Max(4, 8 * DeviceDpi / 96);
            appearanceSettingsButton.Location = new Point(pages.Right - appearanceSettingsButton.Width - spacing,
                pages.Top + header.Top + (header.Height - appearanceSettingsButton.Height) / 2);
        }

        private void Pages_DrawItem(object sender, DrawItemEventArgs args)
        {
            if (args.Index < 0 || args.Index >= pages.TabCount) return;
            var bounds = new Rectangle(args.Bounds.X + 5, args.Bounds.Y + 7, Math.Max(0, args.Bounds.Width - 5), Math.Max(0, args.Bounds.Height - 7));
            bool selected = args.Index == pages.SelectedIndex;
            bool hovered = pages.HoveredIndex == args.Index;
            bool outlined = selected && ReferenceEquals(appearance, UiTheme.HighContrast);
            Color background = selected && !outlined ? (hovered ? appearance.Pressed : appearance.Accent) : hovered ? appearance.Hover : appearance.Background;
            Color foreground = outlined ? appearance.Accent : selected ? appearance.AccentText : appearance.Text;
            if (selected || hovered)
            {
                using (var frame = UiTheme.RoundedFrame(bounds, 5 * DeviceDpi / 96))
                using (var brush = new SolidBrush(background))
                    args.Graphics.FillPath(brush, frame);
                if (selected)
                {
                    int underline = Math.Max(2, 5 * DeviceDpi / 96);
                    UiTheme.Fill(args.Graphics, appearance.Focus,
                        new Rectangle(bounds.Left, bounds.Bottom - underline, bounds.Width, underline));
                }
                if (outlined)
                    using (var edge = new Pen(appearance.Accent, 2F)) args.Graphics.DrawRectangle(edge, bounds.Left + 1, bounds.Top + 1, bounds.Width - 2, bounds.Height - 2);
            }
            int size = 38 * DeviceDpi / 96;
            int inset = 15 * DeviceDpi / 96;
            string label = pages.TabPages[args.Index].Text;
            Font font = pages.Font;
            int combined = size + inset + TextRenderer.MeasureText(label, font, Size.Empty, TextFormatFlags.NoPadding).Width;
            int start = bounds.Left + Math.Max(inset / 2, (bounds.Width - combined) / 2);
            if (pages.Padding.X == 81 * DeviceDpi / 96)
            {
                int labelStart = DesktopPageLabelOffsets[args.Index] * DeviceDpi / 96;
                start = Math.Max(bounds.Left + inset / 2, Math.Min(labelStart - size - inset, bounds.Right - combined));
            }
            UiGlyphs.Draw(args.Graphics, PageGlyphs[args.Index],
                new Rectangle(start, bounds.Top + (bounds.Height - size) / 2, size, size), foreground);
            Rectangle text = new Rectangle(start + size + inset, bounds.Top,
                Math.Max(0, bounds.Right - start - size - inset), bounds.Height);
            TextRenderer.DrawText(args.Graphics, label, font, text, foreground,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private void ArrangeImageBrowser()
        {
            TabPage target = pages.SelectedTab;
            imageBrowser.ColumnWidthProfile = target == imagesPage ? "images" : target == annotationPage ? "annotation" : "export";
            if (target == datasetPage || target == null)
            {
                imageBrowser.Visible = false;
                if (project != null) RefreshImageBrowser();
                return;
            }
            imageBrowser.Visible = false;
            target.SuspendLayout();
            try
            {
                if (imageBrowser.Parent != target)
                {
                    target.Controls.Add(imageBrowser);
                    Control dockAnchor = target == imagesPage ? (Control)imageHeader : target == annotationPage ? annotationFooter : null;
                    if (dockAnchor != null) target.Controls.SetChildIndex(imageBrowser, target.Controls.GetChildIndex(dockAnchor));
                }
                if (target == imagesPage) PlaceBefore(imagesPage.Controls, imagesBrowserSplitter, imageBrowser);
                else if (target == annotationPage) PlaceBefore(annotationPage.Controls, annotationBrowserSplitter, imageBrowser);
                else if (target == exportPage) PlaceBefore(exportPage.Controls, exportBrowserSplitter, imageBrowser);
                AlignImageFooter();
                ResizeImageBrowserForWorkspace();
                AlignAnnotationFooter();
                imageBrowser.ShowWorkflowSequence = target == exportPage;
                if (project != null) RefreshImageBrowser();
                imageBrowser.Visible = true;
            }
            finally { target.ResumeLayout(); }
        }

        private void InitializeWorkspaceSplitters()
        {
            imagesBrowserSplitter = CreateWorkspaceSplitter("imagesBrowserSplitter");
            annotationBrowserSplitter = CreateWorkspaceSplitter("annotationBrowserSplitter");
            exportBrowserSplitter = CreateWorkspaceSplitter("exportBrowserSplitter");
            annotationSidebarSplitter = CreateWorkspaceSplitter("annotationSidebarSplitter");
            annotationSidebarSplitter.Dock = DockStyle.Right;
            annotationSidebarSplitter.MinSize = MinimumAnnotationSidebarWidth;
            imagesPage.Controls.Add(imagesBrowserSplitter);
            annotationPage.Controls.Add(annotationBrowserSplitter);
            annotationPage.Controls.Add(annotationSidebarSplitter);
            exportPage.Controls.Add(exportBrowserSplitter);
            imagesBrowserSplitter.SplitterMoved += (sender, args) => { imagesBrowserWidth = imagesBrowserSplitter.Left; ResizeImageBrowserForWorkspace(); };
            annotationBrowserSplitter.SplitterMoved += (sender, args) => { annotationBrowserWidth = annotationBrowserSplitter.Left; ResizeImageBrowserForWorkspace(); };
            exportBrowserSplitter.SplitterMoved += (sender, args) => { exportBrowserWidth = exportBrowserSplitter.Left; ResizeImageBrowserForWorkspace(); };
            annotationSidebarSplitter.SplitterMoved += (sender, args) =>
            {
                annotationSidebarWidth = annotationPage.ClientSize.Width - annotationSidebarSplitter.Right;
                annotationSidebar.Width = annotationSidebarWidth;
                AlignAnnotationFooter();
            };
            PlaceBefore(imagesPage.Controls, imagesBrowserSplitter, imageBrowser);
            PlaceAfter(annotationPage.Controls, annotationSidebarSplitter, annotationSidebar);
            PlaceBefore(annotationPage.Controls, annotationBrowserSplitter, annotationCanvasHost);
            PlaceBefore(exportPage.Controls, exportBrowserSplitter, exportWorkspace);
        }

        private static Splitter CreateWorkspaceSplitter(string name)
        {
            return new Splitter { Name = name, Dock = DockStyle.Left, Width = 5, MinSize = MinimumImageBrowserWidth, TabStop = false };
        }

        private void AlignImageFooter()
        {
            if (imageBrowser.Parent != imagesPage) return;
            PlaceBefore(imagesPage.Controls, imageBrowser, compactWorkspace ? (Control)imageFooter : imageHeader);
        }

        private void AlignAnnotationFooter()
        {
            int pageWidth = pages.DisplayRectangle.Width;
            int canvasWidth = pageWidth - imageBrowser.Width - annotationSidebar.Width - annotationTools.Width;
            int groupWidth = annotationFooter.Controls.Cast<Control>().Sum(control => control.Width + control.Margin.Horizontal);
            bool underCanvas = !compactWorkspace && canvasWidth >= groupWidth + annotationFooter.Padding.Horizontal;
            PlaceBefore(annotationPage.Controls, annotationFooter, underCanvas ? (Control)annotationTools : annotationHeader);
            if (imageBrowser.Parent == annotationPage)
                PlaceBefore(annotationPage.Controls, imageBrowser, underCanvas ? (Control)annotationHeader : annotationFooter);
        }

        private void AnnotationFooter_SizeChanged(object sender, EventArgs args)
        {
            if (imageFooter.Height != annotationFooter.Height) imageFooter.Height = annotationFooter.Height;
        }

        private static void PlaceBefore(Control.ControlCollection controls, Control control, Control anchor)
        {
            int current = controls.GetChildIndex(control);
            int anchorIndex = controls.GetChildIndex(anchor);
            int desired = current < anchorIndex ? anchorIndex - 1 : anchorIndex;
            if (current != desired) controls.SetChildIndex(control, desired);
        }

        private static void PlaceAfter(Control.ControlCollection controls, Control control, Control anchor)
        {
            int current = controls.GetChildIndex(control);
            int anchorIndex = controls.GetChildIndex(anchor);
            int desired = current < anchorIndex ? anchorIndex : anchorIndex + 1;
            if (current != desired) controls.SetChildIndex(control, desired);
        }

        private void ResizeAnnotationTools()
        {
            if (annotationTools.Controls.Count == 0) return;
            int size = 60 * DeviceDpi / 96;
            int spacing = 5 * DeviceDpi / 96;
            int leftSpacing = (compactWorkspace ? 5 : 1) * DeviceDpi / 96;
            int verticalSpacing = (compactWorkspace ? 5 : 7) * DeviceDpi / 96;
            int requiredHeight = annotationTools.Controls.Count * (size + verticalSpacing * 2) + annotationTools.Padding.Vertical;
            int scrollWidth = requiredHeight > annotationTools.ClientSize.Height ? SystemInformation.VerticalScrollBarWidth : 0;
            int width = Math.Max(1, Math.Min(size, annotationTools.Width - annotationTools.Padding.Horizontal - leftSpacing - spacing - scrollWidth));
            annotationTools.SuspendLayout();
            foreach (Control button in annotationTools.Controls)
            {
                button.Margin = new Padding(leftSpacing, verticalSpacing, spacing, verticalSpacing);
                button.Size = new Size(width, size);
            }
            annotationTools.ResumeLayout();
        }

        private void ResizeAnnotationClassButtons()
        {
            int totalHeight = annotationClasses.Controls.Cast<Control>().Sum(button => button.Height + button.Margin.Vertical);
            bool overflow = totalHeight > annotationClasses.ClientSize.Height;
            if (annotationClasses.AutoScroll != overflow) annotationClasses.AutoScroll = overflow;
            int width = annotationClasses.ClientSize.Width;
            if (overflow && !annotationClasses.VerticalScroll.Visible)
                width -= SystemInformation.VerticalScrollBarWidth;
            foreach (Control button in annotationClasses.Controls)
                button.Width = Math.Max(1, width - button.Margin.Horizontal);
        }

        private void ResizeImageBrowserForWorkspace()
        {
            Control workspace = imageBrowser?.Parent;
            if (workspace == null) return;
            int width = workspace == imagesPage ? imagesBrowserWidth : workspace == annotationPage ? annotationBrowserWidth : exportBrowserWidth;
            if (workspace == annotationPage)
            {
                int available = workspace.ClientSize.Width - annotationSidebarWidth - annotationTools.Width;
                width = Math.Min(width, available - MinimumCanvasWidth);
            }
            else if (workspace == exportPage) width = Math.Min(width, workspace.ClientSize.Width - MinimumCanvasWidth);
            width = Math.Max(MinimumImageBrowserWidth * DeviceDpi / 96, width);
            if (width > 0 && imageBrowser.Width != width) imageBrowser.Width = width;
        }

        private void UpdateImageCommands()
        {
            bool hasImages = imageBrowser.Rows.Count > 0;
            bool canDelete = project != null && !importInProgress;
            deleteSelectedImagesButton.Enabled = canDelete && imageBrowser.SelectedImageCount > 0;
            deleteAllImagesButton.Enabled = canDelete && hasImages;
            imageFit.Enabled = imageZoom.Enabled = imageCanvas.LoadedImagePath != null;
            UpdateExportWorkspace();
            imageCanvas.Invalidate();
        }

        private void DrawEmptyImagePreview(object sender, PaintEventArgs args)
        {
            if (imageCanvas.LoadedImagePath != null || imageCanvas.IsImageLoading) return;
            string message = project == null ? "請從「專案」選單新增或開啟專案"
                : imageBrowser.Rows.Count == 0 ? "尚無圖片，請匯入圖片或資料夾。" : "請選取圖片以預覽。";
            using (var font = new Font(Font.FontFamily, 25F))
                TextRenderer.DrawText(args.Graphics, message, font, imageCanvas.ClientRectangle,
                    appearance == UiTheme.MistWhiteBlue ? Color.White : appearance.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }
}
