using System;
using System.IO;
using System.Windows.Forms;
using Neurocle.Infrastructure.Persistence;

namespace Neurocle.WinForms
{
    // 設定 WinForms 執行環境並啟動主視窗。
    internal static class Program
    {
        /// <summary>
        /// 設定視覺樣式、建立診斷記錄器並執行主視窗訊息迴圈。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            using (SingleInstanceGuard instance = SingleInstanceGuard.TryAcquire())
            {
                if (instance == null)
                {
                    MessageBox.Show("NeuroAnnotator 已在執行中。", Resources.Strings.ApplicationTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                RunApplication();
            }
        }

        private static void RunApplication()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            var diagnosticLog = DiagnosticLog.CreateDefault();
            try { diagnosticLog.Write(DiagnosticEvent.ApplicationStarted); }
            catch (DiagnosticLogException exception)
            {
                MessageBox.Show(DiagnosticLogMessages.GetFailureMessage(exception), Resources.Strings.ApplicationTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            var preference = new AppearancePreference(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            UiTheme theme;
            try
            {
                theme = preference.Load();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                MessageBox.Show("無法讀取外觀偏好，本次將使用石墨藍。請確認 Windows 使用者設定目錄可存取。",
                    Resources.Strings.ApplicationTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                theme = UiTheme.GraphiteBlue;
            }

            if (theme == null)
            {
                using (var dialog = new AppearanceDialog(null, preference))
                {
                    if (dialog.ShowDialog() != DialogResult.OK) return;
                    theme = dialog.Selection;
                }
            }

            System.Windows.Forms.Application.Run(new MainForm(new ProjectLifecycle(), diagnosticLog, preference, theme));
        }
    }
}
