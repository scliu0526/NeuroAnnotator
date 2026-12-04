using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Neurocle.Application.Projects;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    /// <summary>
    /// 顯示單一匯入工作的來源、狀態、進度與可用操作。
    /// </summary>
    internal sealed partial class ImportJobCardControl : UserControl
    {
        private ImportJobSnapshot job;
        private bool detailsVisible;
        private int waitingPosition;
        private UiTheme appearance = UiTheme.GraphiteBlue;
        private Font headingFont;
        private Font detailFont;
        private bool showProgress;
        private readonly Timer statusAnimation = new Timer { Interval = 80 };
        private int statusAngle;

        public ImportJobCardControl()
        {
            InitializeComponent();
            components.Add(statusAnimation);
            statusAnimation.Tick += (sender, args) =>
            {
                statusAngle = (statusAngle + 24) % 360;
                Invalidate(new Rectangle(ScaleLogical(14), ScaleLogical(64), ScaleLogical(22), ScaleLogical(22)));
            };
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            statusAnimation.Enabled = Visible && job != null && job.Status == ImportJobStatus.Running;
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            if (IsDesignPreview())
            {
                ConfigureDesignPreview();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDesignPreview())
            {
                TextRenderer.DrawText(e.Graphics, "匯入圖片：sample.png", Font, new System.Drawing.Point(8, 8), ForeColor, BackColor, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            else if (job != null)
            {
                var bounds = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
                Color outlineColor = appearance == UiTheme.GraphiteBlue ? Color.FromArgb(100, 124, 144)
                    : appearance == UiTheme.HighContrast ? appearance.Muted : appearance.Border;
                using (var frame = UiTheme.RoundedFrame(bounds, ScaleLogical(6)))
                using (var outline = new Pen(outlineColor))
                    e.Graphics.DrawPath(outline, frame);
                using (var border = new Pen(appearance.Border))
                {
                    e.Graphics.DrawLine(border, ScaleLogical(16), ScaleLogical(55), ClientSize.Width - ScaleLogical(16), ScaleLogical(55));
                    if (progressLabel.Visible && progressLabel.Top == statusLabel.Top && progressLabel.Text.Length > 0)
                    {
                        int divider = progressLabel.Left - ScaleLogical(6);
                        e.Graphics.DrawLine(border, divider, statusLabel.Top, divider, statusLabel.Bottom);
                    }
                }
                UiGlyphs.Draw(e.Graphics, KindGlyph(job.Request), new Rectangle(ScaleLogical(17), ScaleLogical(15), ScaleLogical(32), ScaleLogical(32)), appearance.Text);
                DrawStatusGlyph(e.Graphics);
                if (detailsLabel.Visible)
                {
                    Rectangle detailFrame = detailsLabel.Bounds;
                    detailFrame.Inflate(ScaleLogical(3), ScaleLogical(3));
                    using (var frame = UiTheme.RoundedFrame(detailFrame, ScaleLogical(5)))
                    using (var background = new SolidBrush(appearance.Panel))
                    using (var outline = new Pen(outlineColor))
                    {
                        e.Graphics.FillPath(background, frame);
                        e.Graphics.DrawPath(outline, frame);
                    }
                }
            }
        }

        private void DrawStatusGlyph(Graphics graphics)
        {
            var bounds = new Rectangle(ScaleLogical(16), ScaleLogical(66), ScaleLogical(18), ScaleLogical(18));
            bool warning = job.Status == ImportJobStatus.Completed && HasWarnings(job.Result);
            Color color = StatusColor(warning);
            using (var pen = new Pen(color, 1.5F * DeviceDpi / 96))
            {
                if (job.Status == ImportJobStatus.Running) graphics.DrawArc(pen, bounds, statusAngle - 70, 286);
                else if (warning)
                {
                    graphics.DrawPolygon(pen, new[] { new Point(bounds.Left + bounds.Width / 2, bounds.Top), new Point(bounds.Right, bounds.Bottom), new Point(bounds.Left, bounds.Bottom) });
                    TextRenderer.DrawText(graphics, "!", Font, bounds, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    graphics.DrawEllipse(pen, bounds);
                    bounds.Inflate(-ScaleLogical(4), -ScaleLogical(4));
                    if (job.Status == ImportJobStatus.Completed) UiGlyphs.Draw(graphics, UiGlyph.Check, bounds, color);
                    else if (job.Status == ImportJobStatus.Waiting)
                    {
                        int center = bounds.Left + bounds.Width / 2;
                        int middle = bounds.Top + bounds.Height / 2;
                        graphics.DrawLines(pen, new[] { new Point(center, bounds.Top), new Point(center, middle), new Point(bounds.Right, middle) });
                    }
                    else if (job.Status == ImportJobStatus.Canceled) UiTheme.Fill(graphics, color, bounds);
                    else TextRenderer.DrawText(graphics, "!", Font, bounds, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        private Color StatusColor(bool warning)
        {
            if (job == null) return appearance.Text;
            switch (job.Status)
            {
                case ImportJobStatus.Failed:
                case ImportJobStatus.Canceled: return appearance.Danger;
                case ImportJobStatus.Running: return appearance.Focus;
                case ImportJobStatus.Completed:
                    return appearance == UiTheme.HighContrast ? appearance.Focus : warning ? Color.DarkOrange : Color.MediumSeaGreen;
                default: return appearance.Text;
            }
        }

        private void UpdateStatusTextColor()
        {
            statusLabel.ForeColor = appearance == UiTheme.HighContrast ? StatusColor(false) : appearance.Text;
        }

        internal void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            BorderStyle = BorderStyle.None;
            if (headingFont == null)
            {
                MinimumSize = new Size(MinimumSize.Width, 0);
                headingFont = new Font("Microsoft JhengHei UI", 11.5F);
                detailFont = new Font("Microsoft JhengHei UI", 10.5F);
                kindLabel.Font = statusLabel.Font = headingFont;
                sourceLabel.Font = progressLabel.Font = detailsLabel.Font = detailFont;
                Disposed += (sender, args) => { headingFont.Dispose(); detailFont.Dispose(); };
            }
            theme.ColorSurface(this, theme.Input);
            theme.ColorSurface(detailsLabel, theme.Panel);
            detailsLabel.BorderStyle = BorderStyle.None;
            foreach (Label label in new[] { kindLabel, sourceLabel, statusLabel, progressLabel }) theme.ColorSurface(label, theme.Input);
            UpdateStatusTextColor();
            progressBar.ApplyTheme(theme);
            foreach (ThemeButton command in new[] { detailsButton, copyDetailsButton, cancelButton, viewImportedImagesButton, openExportButton })
            {
                command.AutoSize = false;
                command.CenterContent = true;
                command.TextSize = 10F;
                command.ApplyTheme(theme);
            }
            cancelButton.Glyph = UiGlyph.Close;
            viewImportedImagesButton.Glyph = UiGlyph.Images;
            openExportButton.Glyph = UiGlyph.Export;
            copyDetailsButton.Glyph = UiGlyph.Copy;
            Invalidate();
        }

        private bool IsDesignPreview()
        {
            return LicenseManager.UsageMode == LicenseUsageMode.Designtime
                || (Site != null && Site.DesignMode)
                || GetService(typeof(IDesignerHost)) != null;
        }

        private void ConfigureDesignPreview()
        {
            sourceLabel.Dock = DockStyle.None;
            sourceLabel.BackColor = System.Drawing.Color.Transparent;
            sourceLabel.ForeColor = System.Drawing.SystemColors.ControlText;
            detailsLabel.Dock = DockStyle.None;
            detailsLabel.Size = System.Drawing.Size.Empty;
            detailsLabel.Visible = false;
            sourceLabel.Location = new System.Drawing.Point(8, 8);
            sourceLabel.Size = new System.Drawing.Size(Math.Max(160, ClientSize.Width - 16), 24);
            sourceLabel.Text = "匯入圖片：sample.png";
            sourceLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            sourceLabel.Visible = true;
            sourceLabel.BringToFront();
            statusLabel.Location = new System.Drawing.Point(8, 36);
            statusLabel.Text = Strings.ImportQueueWaiting;
            statusLabel.BringToFront();
            progressLabel.Location = new System.Drawing.Point(120, 36);
            progressLabel.Text = "0 / 1";
            progressLabel.BringToFront();
            detailsLabel.Visible = false;
            detailsButton.Visible = true;
            detailsButton.Location = new System.Drawing.Point(Math.Max(8, ClientSize.Width - 170), 32);
            cancelButton.Visible = true;
            cancelButton.Location = new System.Drawing.Point(Math.Max(8, ClientSize.Width - 90), 32);
            viewImportedImagesButton.Visible = true;
            viewImportedImagesButton.Location = new System.Drawing.Point(8, 90);
        }

        public event Action<Guid> CancelRequested;
        public event Action<Guid> ViewImportedImagesRequested;
        public event Action<string> OpenExportRequested;

        /// <summary>
        /// 取得目前卡片所代表的工作識別碼。
        /// </summary>
        public Guid JobId { get { return job == null ? Guid.Empty : job.Id; } }

        /// <summary>
        /// 套用匯入工作快照並更新卡片內容。
        /// </summary>
        /// <param name="value">要套用或檢查的值。</param>
        public void UpdateJob(ImportJobSnapshot value, int position = 0)
        {
            job = value;
            waitingPosition = position;
            kindLabel.Text = KindText(value.Request);
            kindLabel.Visible = true;
            sourceLabel.Text = value.Result?.OutputPath == null ? SourceText(value.Request) : Path.GetFileName(value.Result.OutputPath);
            progressLabel.Text = value.Result == null
                ? value.Status == ImportJobStatus.Waiting ? $"順位 {position}" : value.Progress == null ? string.Empty : string.Format(Strings.ImportQueueProgress, value.Progress.ProcessedCount, value.Progress.TotalCount)
                : value.Result.OutputPath != null ? Path.GetFileName(value.Result.OutputPath) : value.Result.WasCanceledDuringScan ? Strings.ImportScanCancelled : string.Format(Strings.ImportQueueResultSummary, value.Result.ImportedImageIds.Count, value.Result.FailedCount, value.Result.UnprocessedCount);
            progressLabel.Visible = value.Result?.OutputPath == null;
            bool running = value.Status == ImportJobStatus.Running;
            statusAnimation.Enabled = running && Visible;
            bool progressKnown = value.Progress?.TotalCount > 0;
            bool progressUnknown = running && !progressKnown;
            statusLabel.Text = StatusText(value.Status, value.Result);
            UpdateStatusTextColor();
            if (progressUnknown && value.Request is FolderImportJobRequest) progressLabel.Text = "正在掃描資料夾…";
            showProgress = running || (value.Status == ImportJobStatus.Canceled && progressKnown);
            progressBar.Visible = showProgress;
            int progress = value.Status == ImportJobStatus.Completed
                ? 100
                : value.Status == ImportJobStatus.Waiting || value.Progress == null || value.Progress.TotalCount <= 0
                    ? 0
                    : Math.Max(0, Math.Min(100, (int)Math.Round(value.Progress.ProcessedCount * 100d / value.Progress.TotalCount)));
            progressBar.UpdateProgress(progressUnknown, progress);
            toolTip.SetToolTip(sourceLabel, value.Result?.OutputPath ?? SourceText(value.Request));
            detailsLabel.Text = value.ErrorMessage ?? FormatWarnings(value.Result);
            toolTip.SetToolTip(detailsLabel, detailsLabel.Text);
            detailsLabel.Visible = detailsVisible && detailsLabel.Text.Length > 0;
            copyDetailsButton.Visible = detailsLabel.Visible;
            detailsButton.Text = detailsVisible ? Strings.HideDetails : Strings.ShowDetails;
            detailsButton.Glyph = detailsVisible ? UiGlyph.ChevronUp : UiGlyph.ChevronDown;
            detailsButton.Visible = detailsLabel.Text.Length > 0;
            cancelButton.Enabled = value.Status == ImportJobStatus.Waiting || (value.Status == ImportJobStatus.Running && !(value.Request is AnnotationJsonImportJobRequest));
            bool isImageImport = value.Request is ImageFilesImportJobRequest || value.Request is FolderImportJobRequest;
            bool canView = isImageImport
                && (value.Status == ImportJobStatus.Completed || value.Status == ImportJobStatus.Canceled)
                && value.Result != null
                && value.Result.ImportedImageIds.Count > 0;
            cancelButton.Visible = value.Status != ImportJobStatus.Completed && !canView;
            if (canView && value.Status == ImportJobStatus.Completed && value.Result.FailedCount == 0 && value.Result.UnprocessedCount == 0)
                progressLabel.Text = $"已匯入 {value.Result.ImportedImageIds.Count} 張";
            viewImportedImagesButton.Visible = canView;
            viewImportedImagesButton.Enabled = canView;
            bool canOpenExport = value.Request is ExportJobRequest && value.Status == ImportJobStatus.Completed && value.Result != null && !String.IsNullOrWhiteSpace(value.Result.OutputPath) && File.Exists(value.Result.OutputPath);
            openExportButton.Visible = value.Request is ExportJobRequest && value.Status == ImportJobStatus.Completed;
            openExportButton.Enabled = canOpenExport;
            if (value.Request is ExportJobRequest && value.Status == ImportJobStatus.Completed && !canOpenExport)
            {
                progressLabel.Text = "輸出檔案不存在";
                progressLabel.Visible = true;
            }
            toolTip.SetToolTip(viewImportedImagesButton, string.Empty);
            toolTip.SetToolTip(openExportButton, canOpenExport ? value.Result.OutputPath : "輸出檔案不存在");
            UpdateDetailsLayout();
            Invalidate();
        }

        /// <summary>
        /// 切換目前匯入工作的錯誤詳細資料顯示狀態。
        /// </summary>
        /// <param name="sender">引發事件的詳細資料按鈕。</param>
        /// <param name="args">按鈕點擊事件資料。</param>
        private void DetailsButton_Click(object sender, EventArgs args)
        {
            detailsVisible = !detailsVisible;
            if (job != null) UpdateJob(job, waitingPosition);
        }

        private void CopyDetailsButton_Click(object sender, EventArgs args)
        {
            if (detailsLabel.Text.Length > 0) Clipboard.SetText(detailsLabel.Text);
        }

        private void UpdateDetailsLayout()
        {
            int margin = ScaleLogical(8);
            int actionHeight = ScaleLogical(30);
            bool hasDetails = detailsLabel.Text.Length > 0;
            bool longDetails = detailsLabel.Text.Length > 108 || detailsLabel.Text.Contains("\n");
            detailsLabel.ScrollBars = longDetails ? ScrollBars.Vertical : ScrollBars.None;
            int textHeight = ScaleLogical(longDetails ? 88 : 34);
            int detailsTop = ScaleLogical(96);
            int actionsTop = hasDetails ? ScaleLogical(91) : ScaleLogical(64);
            if (detailsVisible && hasDetails) actionsTop = detailsTop + textHeight + margin;
            Height = Math.Max(ScaleLogical(showProgress ? 124 : 103), actionsTop + actionHeight + ScaleLogical(6));
            int sourceLeft = ScaleLogical(60);
            kindLabel.Location = new Point(sourceLeft, ScaleLogical(11));
            sourceLabel.Bounds = new Rectangle(sourceLeft, ScaleLogical(32), Math.Max(1, Width - sourceLeft - margin), ScaleLogical(22));
            statusLabel.Location = new Point(ScaleLogical(44), ScaleLogical(65));
            progressLabel.Location = new Point(statusLabel.Right + ScaleLogical(16), ScaleLogical(65));
            if (job.Result?.WasCanceledDuringScan == true || (job.Request is ExportJobRequest && job.Status == ImportJobStatus.Completed && !openExportButton.Enabled))
                progressLabel.Location = new Point(statusLabel.Left, ScaleLogical(84));
            int actionRight = Width - ScaleLogical(12);
            int groupedActionWidth = Math.Min(ScaleLogical(140), (Width - 6 * margin) / 3);
            viewImportedImagesButton.Bounds = new Rectangle(actionRight - ScaleLogical(140), ScaleLogical(64), ScaleLogical(140), actionHeight);
            openExportButton.Bounds = new Rectangle(actionRight - groupedActionWidth, actionsTop, groupedActionWidth, actionHeight);
            int cancelTop = job.Status == ImportJobStatus.Failed ? actionsTop : showProgress ? ScaleLogical(81) : ScaleLogical(64);
            cancelButton.Bounds = new Rectangle(actionRight - ScaleLogical(95), cancelTop, ScaleLogical(95), actionHeight);
            detailsButton.Bounds = new Rectangle(ScaleLogical(16), actionsTop, groupedActionWidth, actionHeight);
            progressBar.Bounds = new Rectangle(ScaleLogical(16), ScaleLogical(97), Math.Max(1, cancelButton.Left - ScaleLogical(30)), ScaleLogical(10));
            copyDetailsButton.Bounds = new Rectangle((Width - groupedActionWidth) / 2, actionsTop, groupedActionWidth, actionHeight);
            detailsLabel.Bounds = new Rectangle(margin * 2, detailsTop, Math.Max(1, ClientSize.Width - margin * 4), textHeight);
            if (Parent != null) Parent.PerformLayout();
        }

        private static UiGlyph KindGlyph(ImportJobRequest request)
        {
            if (request is ImageFilesImportJobRequest) return UiGlyph.Images;
            if (request is FolderImportJobRequest) return UiGlyph.Folder;
            if (request is ImageZipExportJobRequest || request is RoiZipExportJobRequest) return UiGlyph.Zip;
            return UiGlyph.Json;
        }

        private int ScaleLogical(int value)
        {
            return ScaleLogicalForDpi(value, DeviceDpi);
        }

        internal static int ScaleLogicalForDpi(int value, int dpi)
        {
            return dpi <= 0 ? value : (int)Math.Round(value * (dpi / 96d));
        }

        /// <summary>
        /// 通知外層要求取消目前匯入工作。
        /// </summary>
        /// <param name="sender">引發事件的取消按鈕。</param>
        /// <param name="args">按鈕點擊事件資料。</param>
        private void CancelButton_Click(object sender, EventArgs args)
        {
            if (job != null && CancelRequested != null) CancelRequested(job.Id);
        }

        /// <summary>
        /// 通知要求切換至本次匯入仍存在的圖片。
        /// </summary>
        /// <param name="sender">觸發此事件的控制項或視窗。</param>
        /// <param name="args">包含此次事件詳細資料的事件資料。</param>
        private void ViewImportedImagesButton_Click(object sender, EventArgs args)
        {
            if (job != null && ViewImportedImagesRequested != null) ViewImportedImagesRequested(job.Id);
        }

        private void OpenExportButton_Click(object sender, EventArgs args)
        {
            if (job?.Result?.OutputPath != null && OpenExportRequested != null) OpenExportRequested(job.Result.OutputPath);
        }

        /// <summary>
        /// 更新本次匯入圖片的跳轉可用性及停用原因。
        /// </summary>
        /// <param name="enabled">是否啟用控制項。</param>
        /// <param name="unavailableReason">功能停用時顯示的原因。</param>
        public void SetViewImportedImagesAvailability(bool enabled, string unavailableReason)
        {
            viewImportedImagesButton.Enabled = enabled;
            toolTip.SetToolTip(viewImportedImagesButton, enabled ? string.Empty : unavailableReason ?? string.Empty);
        }

        /// <summary>
        /// 取得匯入工作卡片顯示的來源文字。
        /// </summary>
        /// <param name="request">提供檔案、資料夾或 JSON 來源資訊的工作要求。</param>
        /// <returns>適合顯示在卡片上的來源名稱或路徑。</returns>
        private static string SourceText(ImportJobRequest request)
        {
            var imageRequest = request as ImageFilesImportJobRequest;
            if (imageRequest != null) return imageRequest.FilePaths.Count == 1 ? imageRequest.FilePaths[0] : string.Format(Strings.ImportQueueFileCount, imageRequest.FilePaths.Count);
            var folderRequest = request as FolderImportJobRequest;
            if (folderRequest != null) return folderRequest.DirectoryPath + (folderRequest.IncludeSubdirectories ? Strings.ImportQueueFolderRecursive : string.Empty);
            var jsonRequest = request as AnnotationJsonImportJobRequest;
            if (jsonRequest != null) return jsonRequest.FilePath;
            var jsonExport = request as JsonExportJobRequest;
            if (jsonExport != null) return jsonExport.OutputPath;
            var zipExport = request as ImageZipExportJobRequest;
            if (zipExport != null) return zipExport.OutputPath;
            var roiExport = request as RoiZipExportJobRequest;
            if (roiExport != null) return roiExport.OutputPath;
            return request.Kind.ToString();
        }

        /// <summary>
        /// 取得匯入工作類型的本地化顯示文字。
        /// </summary>
        /// <param name="request">提供匯入工作類型的工作要求。</param>
        /// <returns>圖片、資料夾或標註 JSON 的顯示名稱。</returns>
        private static string KindText(ImportJobRequest request)
        {
            if (request is ImageFilesImportJobRequest) return Strings.ImportImages;
            if (request is FolderImportJobRequest) return Strings.ImportFolder;
            if (request is AnnotationJsonImportJobRequest) return Strings.ImportAnnotationJson;
            if (request is JsonExportJobRequest) return "匯出標註 JSON";
            if (request is ImageZipExportJobRequest) return ((ImageZipExportJobRequest)request).ExportAll ? Strings.ExportAllImages : Strings.ExportSelectedImages;
            if (request is RoiZipExportJobRequest) return ((RoiZipExportJobRequest)request).ExportAll ? "匯出全部 ROI" : "匯出選取 ROI";
            return request.Kind.ToString();
        }

        /// <summary>
        /// 取得匯入工作狀態的本地化顯示文字。
        /// </summary>
        /// <param name="status">要顯示的匯入工作狀態。</param>
        /// <returns>對應狀態的顯示名稱。</returns>
        private static string StatusText(ImportJobStatus status, ImportJobResult result)
        {
            switch (status)
            {
                case ImportJobStatus.Waiting: return Strings.ImportQueueWaiting;
                case ImportJobStatus.Running: return Strings.ImportQueueRunning;
                case ImportJobStatus.Completed: return HasWarnings(result) ? Strings.ImportQueueCompletedWithWarnings : Strings.ImportQueueCompleted;
                case ImportJobStatus.Failed: return Strings.ImportQueueFailed;
                case ImportJobStatus.Canceled: return Strings.ImportQueueCanceled;
                default: return status.ToString();
            }
        }

        private static string FormatWarnings(ImportJobResult result)
        {
            if (result == null || !HasWarnings(result)) return string.Empty;
            string json = string.Join(Environment.NewLine, result.Warnings.Select(warning => string.Format(
                Strings.ImportJsonWarningItem,
                warning.FileName,
                warning.SourceLocation,
                WarningReasonText(warning.Reason))));
            return json.Length == 0 ? string.Join(Environment.NewLine, result.ExportWarnings) : json + Environment.NewLine + string.Join(Environment.NewLine, result.ExportWarnings);
        }

        private static bool HasWarnings(ImportJobResult result) { return result != null && (result.Warnings.Count > 0 || result.ExportWarnings.Count > 0); }

        private static string WarningReasonText(AnnotationJsonImportWarningReason reason)
        {
            switch (reason)
            {
                case AnnotationJsonImportWarningReason.AmbiguousImageFileName: return Strings.ImportJsonWarningAmbiguousImageFileName;
                case AnnotationJsonImportWarningReason.ImageDimensionsMismatch: return Strings.ImportJsonWarningImageDimensionsMismatch;
                case AnnotationJsonImportWarningReason.UnknownClassReference: return Strings.ImportJsonWarningUnknownClassReference;
                case AnnotationJsonImportWarningReason.InvalidAnnotation: return Strings.ImportJsonWarningInvalidAnnotation;
                case AnnotationJsonImportWarningReason.InvalidDatasetAssignment: return Strings.ImportJsonWarningInvalidDatasetAssignment;
                default: return reason.ToString();
            }
        }
    }

    internal sealed class QueueProgressBar : ProgressBar
    {
        private UiTheme theme = UiTheme.GraphiteBlue;
        private readonly Timer animation = new Timer { Interval = 36 };
        private int position;

        public QueueProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            animation.Tick += (sender, args) =>
            {
                position = (position + 2) % 140;
                Invalidate();
            };
            MarqueeAnimationSpeed = 0;
        }

        internal void ApplyTheme(UiTheme value)
        {
            theme = value;
            BackColor = theme.Input;
            Invalidate();
        }

        internal void UpdateProgress(bool indeterminate, int percentage)
        {
            if (indeterminate && Style != ProgressBarStyle.Marquee) position = 65;
            Style = indeterminate ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (!indeterminate) Value = percentage;
            UpdateAnimation();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateAnimation();
        }

        private void UpdateAnimation()
        {
            if (animation != null && !Disposing && !IsDisposed) animation.Enabled = Visible && Style == ProgressBarStyle.Marquee;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            var track = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var frame = UiTheme.RoundedFrame(track, track.Height / 2))
            using (var background = new SolidBrush(theme.Border))
            {
                e.Graphics.FillPath(background, frame);
                var state = e.Graphics.Save();
                e.Graphics.SetClip(frame, System.Drawing.Drawing2D.CombineMode.Intersect);
                if (Style == ProgressBarStyle.Marquee)
                {
                    var segment = new Rectangle(track.Width * (position - 32) / 100, 0, Math.Max(1, track.Width * 32 / 100), track.Height);
                    using (var pill = UiTheme.RoundedFrame(segment, track.Height / 2))
                    using (var accent = new SolidBrush(theme.Focus)) e.Graphics.FillPath(accent, pill);
                }
                else UiTheme.Fill(e.Graphics, theme.Focus, new Rectangle(0, 0, ClientSize.Width * Value / 100, ClientSize.Height));
                e.Graphics.Restore(state);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animation.Dispose();
            base.Dispose(disposing);
        }
    }
}
