using System;
using System.Drawing;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    // 顯示診斷記錄用量，並提供開啟記錄資料夾的操作。
    internal sealed partial class DiagnosticsForm : Form
    {
        // 提供記錄用量查詢及資料夾開啟功能。
        private DiagnosticLog diagnosticLog;
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 14F);
        private readonly Font usageFont = new Font("Microsoft JhengHei UI", 16F);

        /// <summary>
        /// 初始化診斷資訊表單。
        /// </summary>
        internal DiagnosticsForm() : this(UiTheme.GraphiteBlue) { }

        private DiagnosticsForm(UiTheme theme)
        {
            Font = dialogFont;
            InitializeComponent();
            WorkspaceListChrome.ApplyCaption(this, theme, caption, closeCaption);
            WorkspaceListChrome.ApplyFooter(footer, theme);
            usage.Font = usageFont;
            usage.Paint += (sender, args) =>
            {
                int dpi = usage.DeviceDpi;
                int size = 30 * dpi / 96;
                UiGlyphs.Draw(args.Graphics, UiGlyph.Document, new Rectangle(29 * dpi / 96, (usage.Height - size) / 2, size, size), theme.Text);
            };
            closeButton.RestingBorder = theme.Muted;
            closeButton.CenterContent = true;
            closeButton.ApplyTheme(theme);
            openFolder.Glyph = UiGlyph.Folder;
            openFolder.GlyphSize = 27;
            openFolder.CenterContent = true;
            openFolder.Primary = true;
            if (theme == UiTheme.GraphiteBlue) openFolder.RestingBackground = theme.Focus;
            openFolder.ApplyTheme(theme);
        }

        /// <summary>
        /// 建立並設定此表單使用的診斷記錄器。
        /// </summary>
        public DiagnosticsForm(DiagnosticLog diagnosticLog) : this(diagnosticLog, UiTheme.GraphiteBlue) { }

        internal DiagnosticsForm(DiagnosticLog diagnosticLog, UiTheme theme) : this(theme)
        {
            this.diagnosticLog = diagnosticLog ?? throw new ArgumentNullException(nameof(diagnosticLog));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            usageFont.Dispose();
            dialogFont.Dispose();
        }

        /// <summary>
        /// 查詢記錄檔總用量並更新畫面文字。
        /// </summary>
        private void RefreshUsage()
        {
            if (diagnosticLog == null) return;
            try { usage.Text = string.Format(Strings.DiagnosticLogUsage, diagnosticLog.GetUsageBytes()); }
            catch (DiagnosticLogException exception) { MessageBox.Show(this, DiagnosticLogMessages.GetFailureMessage(exception), Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        /// <summary>
        /// 開啟記錄檔目錄，並在成功後更新用量資訊。
        /// </summary>
        private void OpenFolder()
        {
            if (diagnosticLog == null) return;
            try { diagnosticLog.OpenFolder(); RefreshUsage(); }
            catch (DiagnosticLogException exception) { MessageBox.Show(this, DiagnosticLogMessages.GetFailureMessage(exception), Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        /// <summary>
        /// 表單顯示時載入目前診斷記錄用量。
        /// </summary>
        /// <param name="sender">觸發此事件的控制項或視窗。</param>
        /// <param name="args">包含此次事件詳細資料的事件資料。</param>
        private void DiagnosticsForm_Shown(object sender, System.EventArgs args)
        {
            RefreshUsage();
        }

        /// <summary>
        /// 將開啟資料夾按鈕事件委派給記錄資料夾操作。
        /// </summary>
        /// <param name="sender">觸發此事件的控制項或視窗。</param>
        /// <param name="args">包含此次事件詳細資料的事件資料。</param>
        private void OpenFolder_Click(object sender, System.EventArgs args)
        {
            OpenFolder();
        }
    }
}
