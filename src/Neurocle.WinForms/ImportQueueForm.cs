using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    internal sealed partial class ImportQueueForm : Form
    {
        private IReadOnlyList<ImportJobSnapshot> currentJobs = new ImportJobSnapshot[0];
        private int fixedWidth;
        private UiTheme appearance = UiTheme.GraphiteBlue;

        public ImportQueueForm()
        {
            InitializeComponent();
            fixedWidth = Width;
            clearCompletedButton.Glyph = UiGlyph.Delete;
            clearCompletedButton.CenterContent = true;
            clearCompletedButton.ShowBorder = false;
            clearCompletedButton.UseParentSurface = true;
            clearCompletedButton.TextSize = 10F;
            closeQueue.Glyph = UiGlyph.Close;
            closeQueue.ShowBorder = false;
            closeQueue.UseParentSurface = true;
            closeQueue.TabStop = false;
            CancelButton = closeQueue;
            closeQueue.Click += (sender, args) => Close();
            queueCaption.Paint += DrawQueueCaption;
            queueCaption.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(this, queueCaption.PointToScreen(args.Location));
            };
            queueCommands.Paint += DrawCommandBorder;
            var emptyFont = new Font("Microsoft JhengHei UI", 16F);
            emptyQueue.Font = emptyFont;
            Disposed += (sender, args) => emptyFont.Dispose();
            ApplyAppearance(appearance);
            UpdateJobs(null);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                // WS_CAPTION combines WS_BORDER and WS_DLGFRAME. Keep the outer border for native resizing.
                const int dialogFrameStyle = 0x00400000;
                const int captionStyle = 0x00C00000;
                CreateParams parameters = base.CreateParams;
                parameters.Style &= ~(dialogFrameStyle | captionStyle);
                return parameters;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0086)
            {
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == WorkspaceCaption.CalculateNonClientSize)
            {
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
            WorkspaceCaption.ApplyResizeHitTest(this, ref message, allowWidthChange: false);
        }

        internal void ApplyAppearance(UiTheme theme)
        {
            appearance = theme;
            foreach (Control surface in new Control[] { this, queueCaption, queueCommands })
                theme.ColorSurface(surface, theme.Background);
            Color body = theme == UiTheme.MistWhiteBlue ? theme.Disabled : theme.Background;
            theme.ColorSurface(cardsPanel, body);
            theme.ColorSurface(emptyQueue, body);
            clearCompletedButton.ApplyTheme(theme);
            closeQueue.ApplyTheme(theme);
            foreach (ImportJobCardControl card in cardsPanel.Controls.OfType<ImportJobCardControl>()) card.ApplyAppearance(theme);
            queueCaption.Invalidate();
            queueCommands.Invalidate();
        }

        private void DrawQueueCaption(object sender, PaintEventArgs e)
        {
            int icon = 23 * DeviceDpi / 96;
            int left = 10 * DeviceDpi / 96;
            UiGlyphs.Draw(e.Graphics, UiGlyph.Brand, new Rectangle(left, (queueCaption.Height - icon) / 2, icon, icon), appearance.Focus);
            using (var captionFont = new Font("Microsoft JhengHei UI", 14F))
                TextRenderer.DrawText(e.Graphics, Text, captionFont, new Rectangle(left * 2 + icon, 0, Math.Max(0, queueCaption.Width - closeQueue.Width - left * 2 - icon), queueCaption.Height),
                    appearance.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            DrawCommandBorder(queueCaption, e);
        }

        private void DrawCommandBorder(object sender, PaintEventArgs e)
        {
            var panel = (Control)sender;
            using (var line = new Pen(appearance.Border))
                e.Graphics.DrawLine(line, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (fixedWidth > 0 && (specified & BoundsSpecified.Width) != 0) width = fixedWidth;
            base.SetBoundsCore(x, y, width, height, specified);
        }

        protected override void OnLoad(EventArgs args)
        {
            Rectangle workingArea = Screen.FromControl(Owner ?? this).WorkingArea;
            Height = Math.Min(Height, workingArea.Height);
            Top = Math.Max(workingArea.Top, Math.Min(Top, workingArea.Bottom - Height));
            base.OnLoad(args);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs args)
        {
            fixedWidth = ScaleFixedWidthForDpi(fixedWidth, args.DeviceDpiOld, args.DeviceDpiNew);
            base.OnDpiChanged(args);
        }

        internal static int ScaleFixedWidthForDpi(int width, int oldDpi, int newDpi)
        {
            return oldDpi <= 0 || newDpi <= 0 ? width : (int)Math.Round(width * (double)newDpi / oldDpi);
        }

        public event Action<Guid> CancelRequested;
        public event Action<Guid> ViewImportedImagesRequested;
        public event Action<string> OpenExportRequested;
        public event Action ClearCompletedRequested;

        /// <summary>
        /// 更新工作清單與動態工作卡片，並同步各工作操作狀態。
        /// </summary>
        /// <param name="jobs">依佇列順序顯示的工作快照清單；null 代表空清單。</param>
        public void UpdateJobs(IReadOnlyList<ImportJobSnapshot> jobs)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action<IReadOnlyList<ImportJobSnapshot>>)UpdateJobs, jobs); }
                catch (InvalidOperationException) { }
                return;
            }

            currentJobs = jobs ?? new ImportJobSnapshot[0];
            emptyQueue.Visible = currentJobs.Count == 0;
            cardsPanel.Visible = currentJobs.Count != 0;
            Guid? selected = jobsList.SelectedItems.Count == 0 ? (Guid?)null : (Guid)jobsList.SelectedItems[0].Tag;
            jobsList.BeginUpdate();
            jobsList.Items.Clear();
            foreach (ImportJobSnapshot job in currentJobs)
            {
                string source = SourceText(job.Request);
                string progress = job.Result == null
                    ? job.Progress == null ? string.Empty : string.Format(Strings.ImportQueueProgress, job.Progress.ProcessedCount, job.Progress.TotalCount)
                    : job.Result.WasCanceledDuringScan ? Strings.ImportScanCancelled : string.Format(Strings.ImportQueueResultSummary, job.Result.ImportedImageIds.Count, job.Result.FailedCount, job.Result.UnprocessedCount);
                var item = new ListViewItem(source) { Tag = job.Id };
                item.SubItems.Add(StatusText(job.Status, job.Result));
                item.SubItems.Add(progress);
                jobsList.Items.Add(item);
                if (selected == job.Id) item.Selected = true;
            }
            jobsList.EndUpdate();
            cardsPanel.SuspendLayout();
            var cardsById = cardsPanel.Controls.OfType<ImportJobCardControl>().ToDictionary(card => card.JobId);
            var currentIds = new HashSet<Guid>(currentJobs.Select(job => job.Id));
            foreach (ImportJobCardControl card in cardsById.Values.Where(card => !currentIds.Contains(card.JobId)).ToArray()) card.Dispose();
            int cardIndex = 0;
            int waitingPosition = 0;
            foreach (ImportJobSnapshot job in currentJobs)
            {
                ImportJobCardControl card;
                if (!cardsById.TryGetValue(job.Id, out card))
                {
                    card = new ImportJobCardControl();
                    card.ApplyAppearance(appearance);
                    card.CancelRequested += id => { if (CancelRequested != null) CancelRequested(id); };
                    card.ViewImportedImagesRequested += id => { if (ViewImportedImagesRequested != null) ViewImportedImagesRequested(id); };
                    card.OpenExportRequested += path => { if (OpenExportRequested != null) OpenExportRequested(path); };
                    cardsPanel.Controls.Add(card);
                }
                card.Width = Math.Max(420, cardsPanel.ClientSize.Width - cardsPanel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 8);
                card.UpdateJob(job, job.Status == ImportJobStatus.Waiting ? ++waitingPosition : 0);
                cardsPanel.Controls.SetChildIndex(card, cardIndex++);
            }
            cardsPanel.ResumeLayout();
            UpdateCancelButton();
            clearCompletedButton.Enabled = currentJobs.Any(job => job.Status == ImportJobStatus.Completed || job.Status == ImportJobStatus.Failed || job.Status == ImportJobStatus.Canceled);
        }

        /// <summary>
        /// 更新指定工作的匯入圖片跳轉狀態。
        /// </summary>
        /// <param name="jobId">匯入工作的識別碼。</param>
        /// <param name="enabled">是否啟用控制項。</param>
        /// <param name="unavailableReason">功能停用時顯示的原因。</param>
        public void SetImportedImagesAvailability(Guid jobId, bool enabled, string unavailableReason)
        {
            ImportJobSnapshot job = currentJobs.FirstOrDefault(value => value.Id == jobId);
            if (job == null) return;
            foreach (ImportJobCardControl card in cardsPanel.Controls.OfType<ImportJobCardControl>())
            {
                if (card.JobId == jobId) card.SetViewImportedImagesAvailability(enabled, unavailableReason);
            }
        }

        /// <summary>
        /// 取得工作清單顯示的匯入來源文字。
        /// </summary>
        /// <param name="request">提供圖片檔、資料夾或 JSON 來源的工作要求。</param>
        /// <returns>適合顯示在清單中的來源摘要。</returns>
        private static string SourceText(ImportJobRequest request)
        {
            var imageRequest = request as ImageFilesImportJobRequest;
            if (imageRequest != null) return imageRequest.FilePaths.Count == 1 ? Path.GetFileName(imageRequest.FilePaths[0]) : string.Format(Strings.ImportQueueFileCount, imageRequest.FilePaths.Count);
            var folderRequest = request as FolderImportJobRequest;
            if (folderRequest != null) return folderRequest.DirectoryPath + (folderRequest.IncludeSubdirectories ? Strings.ImportQueueFolderRecursive : string.Empty);
            var jsonRequest = request as AnnotationJsonImportJobRequest;
            if (jsonRequest != null) return Path.GetFileName(jsonRequest.FilePath);
            var jsonExport = request as JsonExportJobRequest;
            if (jsonExport != null) return Path.GetFileName(jsonExport.OutputPath);
            var zipExport = request as ImageZipExportJobRequest;
            if (zipExport != null) return Path.GetFileName(zipExport.OutputPath);
            var roiExport = request as RoiZipExportJobRequest;
            if (roiExport != null) return Path.GetFileName(roiExport.OutputPath);
            return request.Kind.ToString();
        }

        /// <summary>
        /// 取得工作清單顯示的本地化狀態文字。
        /// </summary>
        /// <param name="status">要轉換為顯示文字的工作狀態。</param>
        /// <returns>對應工作狀態的本地化名稱。</returns>
        private static string StatusText(ImportJobStatus status, ImportJobResult result)
        {
            switch (status)
            {
                case ImportJobStatus.Waiting: return Strings.ImportQueueWaiting;
                case ImportJobStatus.Running: return Strings.ImportQueueRunning;
                case ImportJobStatus.Completed: return result != null && (result.Warnings.Count > 0 || result.ExportWarnings.Count > 0) ? Strings.ImportQueueCompletedWithWarnings : Strings.ImportQueueCompleted;
                case ImportJobStatus.Failed: return Strings.ImportQueueFailed;
                case ImportJobStatus.Canceled: return Strings.ImportQueueCanceled;
                default: return status.ToString();
            }
        }

        /// <summary>
        /// 依選取的工作重新計算取消按鈕是否可用。
        /// </summary>
        /// <param name="sender">選取項目已變更的工作清單。</param>
        /// <param name="args">選取項目變更事件資料。</param>
        private void JobsList_SelectedIndexChanged(object sender, EventArgs args)
        {
            UpdateCancelButton();
        }

        /// <summary>
        /// 依目前選取工作類型與狀態更新取消按鈕。
        /// </summary>
        private void UpdateCancelButton()
        {
            if (jobsList.SelectedItems.Count == 0)
            {
                cancelButton.Enabled = false;
                return;
            }
            Guid selectedId = (Guid)jobsList.SelectedItems[0].Tag;
            ImportJobSnapshot selected = currentJobs.FirstOrDefault(job => job.Id == selectedId);
            bool isJson = selected != null && selected.Request is AnnotationJsonImportJobRequest;
            cancelButton.Enabled = selected != null && (selected.Status == ImportJobStatus.Waiting || (!isJson && selected.Status == ImportJobStatus.Running));
        }

        /// <summary>
        /// 通知外層要求取消目前選取的工作。
        /// </summary>
        /// <param name="sender">引發事件的取消按鈕。</param>
        /// <param name="args">按鈕點擊事件資料。</param>
        private void CancelButton_Click(object sender, EventArgs args)
        {
            if (jobsList.SelectedItems.Count == 0) return;
            Action<Guid> handler = CancelRequested;
            if (handler != null) handler((Guid)jobsList.SelectedItems[0].Tag);
        }

        /// <summary>
        /// 通知外層清除已完成、失敗及取消的工作。
        /// </summary>
        /// <param name="sender">引發事件的清除按鈕。</param>
        /// <param name="args">按鈕點擊事件資料。</param>
        private void ClearCompletedButton_Click(object sender, EventArgs args)
        {
            Action handler = ClearCompletedRequested;
            if (handler != null) handler();
        }

        /// <summary>
        /// 將使用者關閉佇列視窗轉為隱藏，保留佇列供稍後重開。
        /// </summary>
        /// <param name="args">包含關閉原因及是否取消關閉的事件資料。</param>
        protected override void OnFormClosing(FormClosingEventArgs args)
        {
            if (args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(args);
        }
    }
}
