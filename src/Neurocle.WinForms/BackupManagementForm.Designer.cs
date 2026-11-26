using System.Drawing;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    partial class BackupManagementForm
    {
        private Panel caption;
        private Panel listFrame;
        private Panel content;
        private ThemeButton closeCaption;
        private WorkspaceRecordList backups;
        private ThemeButton restore;
        private ThemeButton closeButton;
        private FlowLayoutPanel buttonsPanel;

        private void InitializeComponent()
        {
            this.caption = new Panel();
            this.listFrame = new Panel();
            this.content = new Panel();
            this.closeCaption = new ThemeButton();
            this.backups = new WorkspaceRecordList();
            this.restore = new ThemeButton();
            this.closeButton = new ThemeButton();
            this.buttonsPanel = new FlowLayoutPanel();
            this.caption.SuspendLayout();
            this.listFrame.SuspendLayout();
            this.content.SuspendLayout();
            this.buttonsPanel.SuspendLayout();
            this.SuspendLayout();

            this.caption.Dock = DockStyle.Top;
            this.caption.Height = 37;
            this.caption.Padding = new Padding(0, 0, 0, 1);
            this.caption.Controls.Add(this.closeCaption);
            this.closeCaption.Dock = DockStyle.Right;
            this.closeCaption.Width = 44;
            this.closeCaption.TabStop = false;
            this.closeCaption.DialogResult = DialogResult.Cancel;

            this.content.Dock = DockStyle.Fill;
            this.content.Padding = new Padding(14, 17, 14, 15);
            this.content.Controls.Add(this.listFrame);
            this.listFrame.Dock = DockStyle.Fill;
            this.listFrame.Padding = new Padding(7, 11, 7, 9);
            this.listFrame.Controls.Add(this.backups);
            this.backups.DisplayMember = "Path";
            this.backups.Dock = DockStyle.Fill;
            this.backups.Name = "backups";
            this.backups.AccessibleName = Strings.BackupManagementTitle;
            this.backups.SelectedIndexChanged += this.Backups_SelectedIndexChanged;
            this.backups.TabIndex = 0;

            this.buttonsPanel.Dock = DockStyle.Bottom;
            this.buttonsPanel.Height = 73;
            this.buttonsPanel.FlowDirection = FlowDirection.RightToLeft;
            this.buttonsPanel.Name = "buttonsPanel";
            this.buttonsPanel.Padding = new Padding(0, 13, 11, 0);
            this.buttonsPanel.TabIndex = 1;
            this.buttonsPanel.WrapContents = false;
            this.buttonsPanel.Controls.Add(this.restore);
            this.buttonsPanel.Controls.Add(this.closeButton);

            this.restore.Name = "restore";
            this.restore.Size = new Size(180, 42);
            this.restore.TabIndex = 1;
            this.restore.Margin = new Padding(9, 0, 0, 0);
            this.restore.Text = Strings.RestoreBackup;
            this.restore.Enabled = false;
            this.restore.Click += this.Restore_Click;

            this.closeButton.Name = "closeButton";
            this.closeButton.Size = new Size(115, 42);
            this.closeButton.TabIndex = 0;
            this.closeButton.Margin = Padding.Empty;
            this.closeButton.Text = Strings.Close;
            this.closeButton.DialogResult = DialogResult.Cancel;

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.MinimumSize = new Size(480, 320);
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(720, 500);
            this.Name = "BackupManagementForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = Strings.BackupManagementTitle;
            this.Controls.Add(this.content);
            this.Controls.Add(this.buttonsPanel);
            this.Controls.Add(this.caption);
            this.CancelButton = this.closeButton;
            this.caption.ResumeLayout(false);
            this.listFrame.ResumeLayout(false);
            this.content.ResumeLayout(false);
            this.buttonsPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
