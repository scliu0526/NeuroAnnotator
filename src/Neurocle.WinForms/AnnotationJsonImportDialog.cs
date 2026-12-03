using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Neurocle.Application.Projects;
using Neurocle.Infrastructure.Persistence;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    internal sealed class AnnotationJsonPreflightResult
    {
        public AnnotationJsonPreflightResult(AnnotationJsonImportPreview preview, string errorMessage)
        {
            Preview = preview;
            ErrorMessage = errorMessage;
        }

        public AnnotationJsonImportPreview Preview { get; }
        public string ErrorMessage { get; }
    }

    internal sealed partial class AnnotationJsonImportDialog : Form
    {
        private readonly AnnotationSetType targetType;
        private readonly Func<string, AnnotationJsonPreflightResult> preflight;
        private AnnotationJsonImportPreview sourcePreview;
        private int selectionVersion;
        private readonly UiTheme theme;
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 14F);
        private readonly Font detailFont = new Font("Microsoft JhengHei UI", 11F);
        private readonly ToolTip sourceToolTip = new ToolTip();
        private readonly ImageList previewImages = new ImageList { ColorDepth = ColorDepth.Depth32Bit };
        private readonly List<Bitmap> previewIcons = new List<Bitmap>();
        private bool layingOut;
        private bool checkingFile;

        public AnnotationJsonImportDialog(AnnotationSetType targetAnnotationSetType, Func<string, AnnotationJsonPreflightResult> preflightJson)
            : this(targetAnnotationSetType, preflightJson, UiTheme.GraphiteBlue)
        {
        }

        internal AnnotationJsonImportDialog(AnnotationSetType targetAnnotationSetType, Func<string, AnnotationJsonPreflightResult> preflightJson, UiTheme theme)
        {
            targetType = targetAnnotationSetType;
            preflight = preflightJson ?? throw new ArgumentNullException(nameof(preflightJson));
            this.theme = theme;
            Font = dialogFont;
            InitializeComponent();
            ConfigureAppearance();
            annotationMode.Items.Add(Strings.ImportAddToEmptyImages);
            if (targetType != AnnotationSetType.Cla) annotationMode.Items.Add(Strings.ImportAddToAllImages);
            annotationMode.Items.Add(Strings.ImportReplaceMatchingImages);
            annotationMode.SelectedIndex = 0;
            datasetMode.SelectedIndex = 0;
            ActiveControl = chooseFileButton;
            UpdateSelectionState();
        }

        public string FilePath { get; private set; }
        public AnnotationJsonImportPreview SourcePreview => sourcePreview;
        public bool ImportAnnotationsAndClasses => annotationsAndClasses.Checked;
        public bool ImportDataset => dataset.Checked;
        public bool AllowUnknownFields => sourcePreview != null && sourcePreview.UnknownFields.Count > 0 && allowUnknownFields.Checked;

        public AnnotationImportMode AnnotationMode
        {
            get
            {
                if (annotationMode.SelectedIndex < 0) return AnnotationImportMode.AddToEmptyImages;
                if (targetType != AnnotationSetType.Cla && annotationMode.SelectedIndex == 1) return AnnotationImportMode.AddToAllImages;
                bool replaceSelected = targetType == AnnotationSetType.Cla ? annotationMode.SelectedIndex == 1 : annotationMode.SelectedIndex == 2;
                return replaceSelected ? AnnotationImportMode.ReplaceMatchingImages : AnnotationImportMode.AddToEmptyImages;
            }
        }

        public DatasetImportMode DatasetMode => datasetMode.SelectedIndex == 1 ? DatasetImportMode.ReplaceMatchingImages : DatasetImportMode.AddToUnassignedImages;

        internal async Task SelectFileAsync(string filePath)
        {
            int version = ++selectionVersion;
            FilePath = filePath;
            sourcePath.Text = String.IsNullOrWhiteSpace(filePath) ? String.Empty : filePath;
            sourceToolTip.SetToolTip(sourcePath, sourcePath.Text);
            checkingFile = !String.IsNullOrWhiteSpace(filePath);
            sourcePreview = null;
            ResetPreview();
            validationMessage.Text = checkingFile ? Strings.ImportJsonValidating : String.Empty;
            validationMessage.Visible = validationMessage.Text.Length > 0;
            UpdateSelectionState();
            if (String.IsNullOrWhiteSpace(filePath)) return;

            AnnotationJsonPreflightResult result;
            try { result = await Task.Run(() => preflight(filePath)); }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is JsonAnnotationImportException)
            {
                result = new AnnotationJsonPreflightResult(null, exception.Message);
            }
            if (IsDisposed || version != selectionVersion) return;

            checkingFile = false;
            sourcePreview = result?.Preview;
            if (sourcePreview != null) PopulatePreview(sourcePreview);
            validationMessage.Text = result?.ErrorMessage ?? String.Empty;
            validationMessage.Visible = validationMessage.Text.Length > 0;
            unknownFields.Items.Clear();
            if (sourcePreview != null)
            {
                unknownFields.Items.AddRange(sourcePreview.UnknownFields.Cast<object>().ToArray());
                if (sourcePreview.UnknownFields.Count > 0)
                    unknownFields.HorizontalExtent = sourcePreview.UnknownFields.Max(path =>
                        TextRenderer.MeasureText(UnknownFieldText(path), detailFont, Size.Empty,
                            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width) + ScaleLogical(8);
            }
            unknownPanel.Visible = sourcePreview != null && sourcePreview.UnknownFields.Count > 0;
            UpdateSelectionState();
        }

        private async void ChooseFileButton_Click(object sender, EventArgs args)
        {
            using (var dialog = new OpenFileDialog { Filter = Strings.AnnotationJsonFileFilter, Multiselect = false })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) await SelectFileAsync(dialog.FileName);
            }
        }

        private async void ClearFileButton_Click(object sender, EventArgs args)
        {
            await SelectFileAsync(null);
        }

        private void SelectionChanged(object sender, EventArgs args) { UpdateSelectionState(); }

        private void UpdateSelectionState()
        {
            bool validFile = sourcePreview != null && String.IsNullOrEmpty(validationMessage.Text);
            annotationsAndClasses.Enabled = validFile;
            dataset.Enabled = validFile;
            annotationMode.Enabled = validFile && annotationsAndClasses.Checked;
            datasetMode.Enabled = validFile && dataset.Checked;
            allowUnknownFields.Enabled = validFile && sourcePreview != null && sourcePreview.UnknownFields.Count > 0;
            bool unknownFieldsAccepted = sourcePreview == null || sourcePreview.UnknownFields.Count == 0 || allowUnknownFields.Checked;
            importButton.Enabled = validFile && (annotationsAndClasses.Checked || dataset.Checked) && unknownFieldsAccepted;
            LayoutWorkflow();
        }

        private void PopulatePreview(AnnotationJsonImportPreview value)
        {
            ResetPreview();
            preview.Nodes.Add(new TreeNode("JSON type: " + TypeLabel(value.Type), 0, 0));
            var classes = new TreeNode("CLASS: " + value.ClassNames.Count, 1, 1);
            preview.Nodes.Add(classes);
            foreach (string className in value.ClassNames) classes.Nodes.Add(new TreeNode(className, 2, 2));
            preview.Nodes.Add(new TreeNode("SET: " + String.Join(", ", SetLabels(value)), 1, 1));
            classes.Expand();
        }

        private void ResetPreview()
        {
            preview.Nodes.Clear();
            unknownFields.Items.Clear();
            unknownFields.HorizontalExtent = 0;
            unknownPanel.Visible = false;
            allowUnknownFields.Checked = false;
        }

        private static string TypeLabel(AnnotationSetType value)
        {
            switch (value)
            {
                case AnnotationSetType.Cla: return "CLA";
                case AnnotationSetType.Obd: return "OBD";
                case AnnotationSetType.Seg: return "SEG";
                default: return value.ToString();
            }
        }

        private static IReadOnlyList<string> SetLabels(AnnotationJsonImportPreview value)
        {
            var labels = new List<string>();
            if (value.SetValues.Contains("not_used")) labels.Add("Not used");
            if (value.SetValues.Contains("train")) labels.Add("Train");
            if (value.SetValues.Contains("test")) labels.Add("Test");
            if (value.HasRetest) labels.Add("Retest");
            if (value.SetValues.Contains(String.Empty)) labels.Add("Not assigned");
            return labels;
        }

        private void ConfigureAppearance()
        {
            theme.ColorSurface(this, theme.Background);
            foreach (Control control in new Control[] { sourceFrame, sourcePath, treeFrame, preview, unknownPanel, unknownFields, unknownHeading, allowUnknownFields })
                theme.ColorSurface(control, theme.Input);
            annotationsAndClasses.ApplyTheme(theme);
            dataset.ApplyTheme(theme);
            allowUnknownFields.ApplyTheme(theme);
            Color disabledField = theme == UiTheme.GraphiteBlue ? Color.FromArgb(49, 67, 81) : theme.ListHeader;
            foreach (WorkspaceComboBox mode in new[] { annotationMode, datasetMode })
            {
                mode.FieldBackground = theme.Panel;
                mode.DisabledBackground = disabledField;
                mode.ApplyTheme(theme);
            }
            ConfigureButton(closeButton, UiGlyph.Close);
            closeButton.UseParentSurface = true;
            closeButton.ShowBorder = false;
            closeButton.AccessibleName = Strings.Cancel;
            ConfigureButton(chooseFileButton, UiGlyph.Folder);
            chooseFileButton.RestingBorder = theme.Focus;
            ConfigureButton(clearFileButton, UiGlyph.Close);
            ConfigureButton(cancelButton, UiGlyph.Close);
            ConfigureButton(importButton, UiGlyph.Check);
            importButton.Primary = true;
            importButton.DisabledBackground = disabledField;
            if (theme == UiTheme.GraphiteBlue) importButton.RestingBackground = theme.Focus;
            foreach (ThemeButton action in new[] { clearFileButton, cancelButton }) action.RestingBorder = theme.Muted;

            caption.Paint += DrawCaption;
            caption.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(this, caption.PointToScreen(args.Location));
            };
            foreach (Panel panel in new[] { optionsPanel, previewPanel, sourceFrame, treeFrame, unknownPanel }) panel.Paint += DrawFrame;
            unknownHeading.Font = detailFont;
            unknownFields.Font = detailFont;
            allowUnknownFields.Font = detailFont;
            validationMessage.Font = detailFont;
            unknownFields.DrawMode = DrawMode.OwnerDrawFixed;
            unknownFields.DrawItem += DrawUnknownField;
            preview.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            preview.DrawNode += DrawPreviewNode;
            unknownHeading.Paint += (sender, args) => DrawWarningGlyph(args.Graphics, theme == UiTheme.HighContrast ? theme.Focus : Color.DarkOrange, ScaleLogical(18));
            validationMessage.Paint += (sender, args) => DrawWarningGlyph(args.Graphics, sourcePreview == null && checkingFile ? theme.Focus : theme.Danger, ScaleLogical(22));
        }

        protected override void OnLoad(EventArgs args)
        {
            Rectangle area = Screen.FromControl(Owner ?? this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
            previewImages.ImageSize = new Size(ScaleLogical(22), ScaleLogical(22));
            foreach (UiGlyph glyph in new[] { UiGlyph.Json, UiGlyph.Folder, UiGlyph.Classification })
            {
                var bitmap = new Bitmap(previewImages.ImageSize.Width, previewImages.ImageSize.Height);
                using (Graphics graphics = Graphics.FromImage(bitmap))
                    UiGlyphs.Draw(graphics, glyph, new Rectangle(0, 0, bitmap.Width, bitmap.Height), theme.Text);
                previewImages.Images.Add(bitmap);
                previewIcons.Add(bitmap);
            }
            preview.ImageList = previewImages;
            LayoutWorkflow();
            base.OnLoad(args);
        }

        protected override void OnLayout(LayoutEventArgs args)
        {
            base.OnLayout(args);
            LayoutWorkflow();
        }

        private int ScaleLogical(int value) => value * DeviceDpi / 96;

        private void LayoutWorkflow()
        {
            if (layingOut || viewport == null || importButton == null || Disposing || IsDisposed) return;
            layingOut = true;
            try
            {
                int edge = ScaleLogical(15);
                int gap = ScaleLogical(13);
                int fileWidth = fileRow.ClientSize.Width;
                int openWidth = ScaleLogical(155);
                int clearWidth = ScaleLogical(98);
                int sourceLeft = ScaleLogical(118);
                int fileTop = ScaleLogical(18);
                int fileHeight = ScaleLogical(36);
                int openLeft = fileWidth - edge - openWidth;
                int clearLeft = openLeft - ScaleLogical(9) - clearWidth;
                chooseFileButton.SetBounds(openLeft, fileTop, openWidth, fileHeight);
                clearFileButton.SetBounds(clearLeft, fileTop, clearWidth, fileHeight);
                fileLabel.SetBounds(ScaleLogical(24), fileTop, sourceLeft - ScaleLogical(25), fileHeight);
                sourceFrame.SetBounds(sourceLeft, fileTop, Math.Max(1, clearLeft - sourceLeft - ScaleLogical(10)), fileHeight);
                sourcePath.SetBounds(ScaleLogical(12), (fileHeight - sourcePath.PreferredHeight) / 2, Math.Max(1, sourceFrame.Width - ScaleLogical(24)), sourcePath.PreferredHeight);

                bool hasUnknown = sourcePreview?.UnknownFields.Count > 0;
                bool showError = validationMessage.Text.Length > 0;
                int viewportTop = ScaleLogical(8);
                int sectionHeight = Math.Max(ScaleLogical(284), viewport.ClientSize.Height - viewportTop - ScaleLogical(23));
                int optionsHeight = sectionHeight + (hasUnknown || showError ? ScaleLogical(23) : 0);
                int workspace = Math.Max(1, viewport.Width - 2 * edge - gap);
                int leftWidth = workspace * 48 / 100;
                int inset = ScaleLogical(17);
                int optionWidth = Math.Max(1, leftWidth - 2 * inset);
                int warningHeight = MeasureValidationHeight(optionWidth);
                int setTop = ScaleLogical(showError ? 25 : 24) + warningHeight + ScaleLogical(hasUnknown || showError ? 93 : 117);
                int optionsBottom = ScaleLogical(hasUnknown ? 183 : 89);
                if (Math.Max(optionsHeight, setTop + optionsBottom) + viewportTop > viewport.ClientSize.Height)
                {
                    workspace = Math.Max(1, workspace - SystemInformation.VerticalScrollBarWidth);
                    leftWidth = workspace * 48 / 100;
                    optionWidth = Math.Max(1, leftWidth - 2 * inset);
                    int wrappedHeight = MeasureValidationHeight(optionWidth);
                    setTop += wrappedHeight - warningHeight;
                    warningHeight = wrappedHeight;
                }
                optionsHeight = Math.Max(optionsHeight, setTop + optionsBottom);
                int rightWidth = workspace - leftWidth;
                int scrollTop = viewport.AutoScrollPosition.Y;
                optionsPanel.SetBounds(edge, viewportTop + scrollTop, leftWidth, optionsHeight);
                previewPanel.SetBounds(edge + leftWidth + gap, viewportTop + scrollTop, rightWidth, sectionHeight);
                viewport.AutoScrollMinSize = new Size(0, optionsHeight + viewportTop);

                if (showError)
                {
                    validationMessage.Padding = new Padding(ScaleLogical(33), 0, 0, 0);
                    validationMessage.SetBounds(inset, ScaleLogical(13), optionWidth, warningHeight);
                }
                int classTop = ScaleLogical(showError ? 25 : 24) + warningHeight;
                annotationsAndClasses.SetBounds(inset, classTop, optionWidth, ScaleLogical(29));
                annotationMode.SetBounds(inset, classTop + ScaleLogical(42), optionWidth, ScaleLogical(35));
                dataset.SetBounds(inset, setTop, optionWidth, ScaleLogical(29));
                datasetMode.SetBounds(inset, setTop + ScaleLogical(42), optionWidth, ScaleLogical(35));
                int unknownTop = setTop + ScaleLogical(86);
                unknownPanel.SetBounds(inset, unknownTop, optionWidth, Math.Max(ScaleLogical(87), optionsHeight - unknownTop - ScaleLogical(10)));
                unknownHeading.Padding = new Padding(ScaleLogical(29), 0, 0, 0);
                unknownHeading.SetBounds(ScaleLogical(11), ScaleLogical(5), Math.Max(1, unknownPanel.Width - ScaleLogical(22)), ScaleLogical(21));
                unknownFields.ItemHeight = ScaleLogical(18);
                unknownFields.SetBounds(ScaleLogical(28), ScaleLogical(26), Math.Max(1, unknownPanel.Width - ScaleLogical(38)), Math.Max(1, unknownPanel.Height - ScaleLogical(51)));
                allowUnknownFields.SetBounds(ScaleLogical(14), unknownPanel.Height - ScaleLogical(25), Math.Max(1, unknownPanel.Width - ScaleLogical(22)), ScaleLogical(23));

                previewHeading.SetBounds(ScaleLogical(13), ScaleLogical(10), Math.Max(1, rightWidth - ScaleLogical(22)), ScaleLogical(28));
                treeFrame.SetBounds(ScaleLogical(6), ScaleLogical(42), Math.Max(1, rightWidth - ScaleLogical(12)), Math.Max(1, sectionHeight - ScaleLogical(48)));
                preview.Indent = ScaleLogical(28);
                preview.ItemHeight = ScaleLogical(31);
                preview.SetBounds(ScaleLogical(9), ScaleLogical(7), Math.Max(1, treeFrame.Width - ScaleLogical(18)), Math.Max(1, treeFrame.Height - ScaleLogical(14)));
            }
            finally { layingOut = false; }
        }

        private int MeasureValidationHeight(int optionWidth)
        {
            if (validationMessage.Text.Length == 0) return 0;
            var available = new Size(Math.Max(1, optionWidth - ScaleLogical(33)), 0);
            int textHeight = TextRenderer.MeasureText(validationMessage.Text, detailFont, available,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
            return Math.Max(ScaleLogical(30), textHeight + ScaleLogical(4));
        }

        private void ConfigureButton(ThemeButton button, UiGlyph glyph)
        {
            button.Glyph = glyph;
            button.CenterContent = true;
            button.GlyphSize = 24;
            button.ApplyTheme(theme);
        }

        private void DrawCaption(object sender, PaintEventArgs args)
        {
            int icon = ScaleLogical(26);
            UiGlyphs.Draw(args.Graphics, UiGlyph.Brand, new Rectangle(ScaleLogical(16), (caption.Height - icon) / 2, icon, icon), theme.Focus);
            using (var captionFont = new Font(dialogFont.FontFamily, 17F))
                TextRenderer.DrawText(args.Graphics, Text, captionFont, new Rectangle(ScaleLogical(54), 0, Math.Max(1, caption.Width - ScaleLogical(108)), caption.Height),
                    theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            using (var border = new Pen(theme.Border))
                args.Graphics.DrawLine(border, 0, caption.Height - 1, caption.Width, caption.Height - 1);
        }

        private void DrawFrame(object sender, PaintEventArgs args)
        {
            var control = (Control)sender;
            if (control.Width < 3 || control.Height < 3) return;
            var bounds = new Rectangle(0, 0, control.Width - 1, control.Height - 1);
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var frame = UiTheme.RoundedFrame(bounds, ScaleLogical(7)))
            using (var border = new Pen(theme.Muted))
                args.Graphics.DrawPath(border, frame);
        }

        private void DrawWarningGlyph(Graphics graphics, Color color, int size)
        {
            int top = ScaleLogical(2);
            using (var outline = new Pen(color, ScaleLogical(2)))
            {
                graphics.DrawPolygon(outline, new[] { new Point(size / 2, top), new Point(size - 1, top + size - 3), new Point(1, top + size - 3) });
                graphics.DrawLine(outline, size / 2, top + size / 3, size / 2, top + size / 2 + 2);
                graphics.DrawLine(outline, size / 2, top + size - 6, size / 2, top + size - 5);
            }
        }

        private void DrawUnknownField(object sender, DrawItemEventArgs args)
        {
            if (args.Index < 0) return;
            bool selected = (args.State & DrawItemState.Selected) != 0;
            UiTheme.Fill(args.Graphics, selected ? theme.Selection : theme.Input, args.Bounds);
            TextRenderer.DrawText(args.Graphics, UnknownFieldText((string)unknownFields.Items[args.Index]), detailFont, args.Bounds,
                selected ? theme.SelectionText : theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private static string UnknownFieldText(string path)
        {
            string field = path.StartsWith("root.", StringComparison.Ordinal) ? path.Substring(5) : path;
            return "•  " + field;
        }

        private void DrawPreviewNode(object sender, DrawTreeNodeEventArgs args)
        {
            TreeNode node = args.Node;
            Rectangle nativeText = node.Bounds;
            Rectangle row = new Rectangle(0, args.Bounds.Y, preview.ClientSize.Width, args.Bounds.Height);
            bool selected = (args.State & TreeNodeStates.Selected) != 0;
            Color background = selected ? theme.Selection : theme.Input;
            Color foreground = selected ? theme.SelectionText : theme.Text;
            UiTheme.Fill(args.Graphics, background, row);
            int iconSize = ScaleLogical(22);
            int iconLeft = nativeText.Left - iconSize - ScaleLogical(4);
            int iconTop = row.Top + (row.Height - iconSize) / 2;
            var icon = new Rectangle(iconLeft, iconTop, iconSize, iconSize);
            UiGlyph glyph = node.Level > 0 ? UiGlyph.Classification : node.Index == 0 ? UiGlyph.Json : UiGlyph.Folder;
            UiGlyphs.Draw(args.Graphics, glyph, icon, foreground);
            if (node.Nodes.Count > 0)
            {
                var toggle = new Rectangle(iconLeft - ScaleLogical(25), iconTop, ScaleLogical(16), iconSize);
                UiGlyphs.Draw(args.Graphics, node.IsExpanded ? UiGlyph.ChevronDown : UiGlyph.ChevronRight, toggle, foreground);
            }
            if (node.Level > 0)
            {
                int lineLeft = iconLeft - ScaleLogical(25);
                int middle = row.Top + row.Height / 2;
                using (var line = new Pen(theme.Muted) { DashStyle = DashStyle.Dot })
                {
                    args.Graphics.DrawLine(line, lineLeft, row.Top, lineLeft, node.NextNode == null ? middle : row.Bottom);
                    args.Graphics.DrawLine(line, lineLeft, middle, iconLeft - ScaleLogical(5), middle);
                }
            }
            var text = new Rectangle(nativeText.Left + ScaleLogical(4), row.Top,
                Math.Max(1, row.Width - nativeText.Left - ScaleLogical(8)), row.Height);
            TextRenderer.DrawText(args.Graphics, node.Text, dialogFont, text, foreground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            previewImages.Dispose();
            foreach (Bitmap image in previewIcons) image.Dispose();
            sourceToolTip.Dispose();
            detailFont.Dispose();
            dialogFont.Dispose();
        }
    }

    internal sealed class JsonImportCheckBox : CheckBox
    {
        private UiTheme theme;

        public JsonImportCheckBox()
        {
            FlatStyle = FlatStyle.Flat;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }

        internal void ApplyTheme(UiTheme value) => theme = value;

        protected override void OnPaint(PaintEventArgs args)
        {
            if (theme == null)
            {
                base.OnPaint(args);
                return;
            }
            Graphics graphics = args.Graphics;
            UiTheme.Fill(graphics, Parent.BackColor, ClientRectangle);
            if (Width <= 4 || Height <= 4) return;
            int size = Math.Min(Height - 3, 22 * DeviceDpi / 96);
            var box = new Rectangle(1, (Height - size) / 2, size, size);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var frame = UiTheme.RoundedFrame(box, 4 * DeviceDpi / 96))
            using (var fill = new SolidBrush(Enabled && Checked ? theme.Accent : theme.Disabled))
            using (var outline = new Pen(!Enabled ? theme.Border : Checked || (Focused && ShowFocusCues) ? theme.Focus : theme.Muted))
            {
                graphics.FillPath(fill, frame);
                graphics.DrawPath(outline, frame);
            }
            if (Checked) UiGlyphs.Draw(graphics, UiGlyph.Check, box, Enabled ? theme.AccentText : theme.DisabledText);
            int left = size + 12 * DeviceDpi / 96;
            TextRenderer.DrawText(graphics, Text, Font, new Rectangle(left, 0, Math.Max(0, Width - left), Height), Enabled ? theme.Text : theme.DisabledText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
