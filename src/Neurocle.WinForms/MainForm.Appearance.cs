using System;
using System.Drawing;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    public sealed partial class MainForm
    {
        private static readonly UiGlyph[] PageGlyphs = { UiGlyph.Images, UiGlyph.Annotation, UiGlyph.Dataset, UiGlyph.Export };
        private UiTheme appearance = UiTheme.GraphiteBlue;
        private readonly AppearancePreference appearancePreference;
        private ThemeButton appearanceSettingsButton;
        private FlowLayoutPanel imageFooter;
        private FlowLayoutPanel annotationFooter;
        private ThemeButton[] annotationButtons;

        private void InitializeAppearance()
        {
            appearanceSettingsButton.Glyph = UiGlyph.Settings;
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
            fit.Glyph = ((ThemeButton)imageFit).Glyph;
            newSet.Glyph = addClass.Glyph = UiGlyph.Add;
            renameSet.Glyph = UiGlyph.Edit;
            deleteSet.Glyph = UiGlyph.Delete;
            deleteSet.Destructive = true;
            importAnnotationButton.Glyph = UiGlyph.ImportFile;
            annotationButtons = new[] { newSet, renameSet, deleteSet, importAnnotationButton, addClass, fit, showAnnotations,
                obdSelect, obdRectangle, segSelect, segRectangle, segEllipse, segPolygon, segBrush, segLine, segEraser };
            SetAnnotationsVisible(canvas.AnnotationsVisible);
            imageCanvas.Paint += DrawEmptyImagePreview;
            imageCanvas.ImageLoaded += (path, version, success) => UpdateImageCommands();
            imageBrowser.SelectionChanged += (sender, args) => UpdateImageCommands();
            datasetAssignments.AttachProjectHeader(datasetHeader, datasetSetLabel, datasetAnnotationSets);
            InitializeExportWorkspace();
            ApplyAppearance(appearance);
            UpdateImageCommands();
            PositionAppearanceSettings();
        }

        private void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            theme.ColorSurface(this, theme.Background);
            theme.ColorSurface(menu, theme.Background);
            ApplyWorkspaceChrome(theme);
            theme.ColorSurface(status, theme.Panel);
            theme.ColorSurface(imagesPage, theme.Background);
            theme.ColorSurface(imageHeader, theme.Panel);
            theme.ColorSurface(imageFooter, theme.Panel);
            theme.ColorSurface(imageZoom, theme.Input);
            theme.ColorSurface(imageCanvas, theme.Input);
            imageBrowser.ApplyAppearance(theme);
            theme.ColorSurface(datasetPage, theme.Background);
            datasetAssignments.ApplyAppearance(theme);
            datasetAnnotationSets.ApplyTheme(theme);
            ApplyExportWorkspaceAppearance(theme);
            if (importQueueForm != null && !importQueueForm.IsDisposed) importQueueForm.ApplyAppearance(theme);
            appearanceSettingsButton.ApplyTheme(theme);
            ((ThemeButton)importImagesButton).ApplyTheme(theme);
            ((ThemeButton)importFolderButton).ApplyTheme(theme);
            ((ThemeButton)deleteSelectedImagesButton).ApplyTheme(theme);
            ((ThemeButton)deleteAllImagesButton).ApplyTheme(theme);
            ((ThemeButton)imageFit).ApplyTheme(theme);
            theme.ColorSurface(annotationPage, theme.Background);
            theme.ColorSurface(canvas, theme.Input);
            foreach (Control panel in new Control[] { annotationHeader, annotationFooter, annotationTools, annotationSidebar, annotationClasses, segWidths })
                theme.ColorSurface(panel, theme.Panel);
            foreach (Control input in new Control[] { annotationSets, zoom, annotationOpacityValue, segStrokeWidth })
                theme.ColorSurface(input, theme.Input);
            foreach (ThemeButton button in annotationButtons) button.ApplyTheme(theme);
            foreach (ClassLabelButton button in annotationClasses.Controls)
            {
                button.Theme = theme;
                button.Invalidate();
            }
            pages.Invalidate();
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
            Rectangle display = pages.DisplayRectangle;
            if (display.Width <= 0 || display.Height <= 0) return;
            if (annotationPage.Bounds != display) annotationPage.Bounds = display;
            int height = imageControls.GetPreferredSize(new Size(display.Width, 0)).Height;
            var minimumSize = new Size(0, height);
            if (annotationHeader.MinimumSize != minimumSize) annotationHeader.MinimumSize = minimumSize;
            imageHeader.Height = Math.Max(height, annotationHeader.Height);
            ResizeImageBrowserForWorkspace();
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
            bool selected = args.Index == pages.SelectedIndex;
            Color background = selected ? appearance.Accent : appearance.Panel;
            Color foreground = selected ? appearance.AccentText : appearance.Text;
            UiTheme.Fill(args.Graphics, background, args.Bounds);
            int size = 18 * DeviceDpi / 96;
            int inset = 8 * DeviceDpi / 96;
            UiGlyphs.Draw(args.Graphics, PageGlyphs[args.Index],
                new Rectangle(args.Bounds.Left + inset, args.Bounds.Top + (args.Bounds.Height - size) / 2, size, size), foreground);
            Rectangle text = new Rectangle(args.Bounds.Left + size + 2 * inset, args.Bounds.Top,
                Math.Max(0, args.Bounds.Width - size - 3 * inset), args.Bounds.Height);
            TextRenderer.DrawText(args.Graphics, pages.TabPages[args.Index].Text, pages.Font, text, foreground,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            args.DrawFocusRectangle();
        }

        private void ArrangeImageBrowser()
        {
            TabPage target = pages.SelectedTab;
            if (target == datasetPage || target == null)
            {
                imageBrowser.Visible = false;
                return;
            }
            if (imageBrowser.Parent != target)
            {
                target.Controls.Add(imageBrowser);
                Control dockAnchor = target == imagesPage ? (Control)imageHeader : target == annotationPage ? annotationFooter : null;
                if (dockAnchor != null) target.Controls.SetChildIndex(imageBrowser, target.Controls.GetChildIndex(dockAnchor));
            }
            ResizeImageBrowserForWorkspace();
            imageBrowser.ShowWorkflowSequence = target == exportPage;
            imageBrowser.Visible = true;
        }

        private void ResizeImageBrowserForWorkspace()
        {
            Control workspace = imageBrowser?.Parent;
            if (workspace == null) return;
            int width = ImageBrowserWidth;
            if (workspace == exportPage) width = Math.Min(448 * DeviceDpi / 96, workspace.ClientSize.Width / 3);
            if (workspace == annotationPage)
            {
                int available = workspace.ClientSize.Width - annotationSidebar.Width - annotationTools.Width;
                int canvasReserve = Math.Min(200, available / 2);
                width = Math.Max(1, Math.Min(ImageBrowserWidth, available - canvasReserve));
            }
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
            string message = project == null ? "請從「專案」選單新增或開啟專案。"
                : imageBrowser.Rows.Count == 0 ? "尚無圖片，請匯入圖片或資料夾。" : "請選取圖片以預覽。";
            TextRenderer.DrawText(args.Graphics, message, imageCanvas.Font, imageCanvas.ClientRectangle, appearance.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }
}
