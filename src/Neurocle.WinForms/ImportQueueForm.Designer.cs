using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    partial class ImportQueueForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.ListView jobsList;
        private System.Windows.Forms.ColumnHeader sourceColumn;
        private System.Windows.Forms.ColumnHeader statusColumn;
        private System.Windows.Forms.ColumnHeader progressColumn;
        private System.Windows.Forms.Button cancelButton;
        private ThemeButton clearCompletedButton;
        private System.Windows.Forms.Panel queueCommands;
        private System.Windows.Forms.Label emptyQueue;
        private System.Windows.Forms.Panel queueCaption;
        private ThemeButton closeQueue;
        private System.Windows.Forms.FlowLayoutPanel cardsPanel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.jobsList = new System.Windows.Forms.ListView();
            this.sourceColumn = new System.Windows.Forms.ColumnHeader();
            this.statusColumn = new System.Windows.Forms.ColumnHeader();
            this.progressColumn = new System.Windows.Forms.ColumnHeader();
            this.cancelButton = new System.Windows.Forms.Button();
            this.clearCompletedButton = new ThemeButton();
            this.queueCommands = new System.Windows.Forms.Panel();
            this.emptyQueue = new System.Windows.Forms.Label();
            this.queueCaption = new System.Windows.Forms.Panel();
            this.closeQueue = new ThemeButton();
            this.cardsPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.SuspendLayout();
            this.jobsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { this.sourceColumn, this.statusColumn, this.progressColumn });
            this.jobsList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.jobsList.FullRowSelect = true;
            this.jobsList.HideSelection = false;
            this.jobsList.MultiSelect = false;
            this.jobsList.Name = "jobsList";
            this.jobsList.View = System.Windows.Forms.View.Details;
            this.jobsList.Visible = false;
            this.jobsList.SelectedIndexChanged += new System.EventHandler(this.JobsList_SelectedIndexChanged);
            this.sourceColumn.Text = Strings.ImportQueueSource;
            this.sourceColumn.Width = 240;
            this.statusColumn.Text = Strings.ImportQueueStatus;
            this.statusColumn.Width = 90;
            this.progressColumn.Text = Strings.ImportQueueProgressColumn;
            this.progressColumn.Width = 90;
            this.cancelButton.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.cancelButton.Enabled = false;
            this.cancelButton.Height = 32;
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Text = Strings.Cancel;
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.Visible = false;
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);
            this.clearCompletedButton.Dock = System.Windows.Forms.DockStyle.Right;
            this.clearCompletedButton.Enabled = false;
            this.clearCompletedButton.Width = 148;
            this.clearCompletedButton.Name = "clearCompletedButton";
            this.clearCompletedButton.Text = Strings.ClearCompleted;
            this.clearCompletedButton.UseVisualStyleBackColor = true;
            this.clearCompletedButton.Click += new System.EventHandler(this.ClearCompletedButton_Click);
            this.queueCommands.Dock = System.Windows.Forms.DockStyle.Top;
            this.queueCommands.Height = 40;
            this.queueCommands.Padding = new System.Windows.Forms.Padding(0, 0, 0, 1);
            this.queueCommands.Controls.Add(this.clearCompletedButton);
            this.queueCaption.Dock = System.Windows.Forms.DockStyle.Top;
            this.queueCaption.Height = 29;
            this.queueCaption.Padding = new System.Windows.Forms.Padding(0, 0, 0, 1);
            this.queueCaption.Controls.Add(this.closeQueue);
            this.closeQueue.Name = "closeQueue";
            this.closeQueue.Dock = System.Windows.Forms.DockStyle.Right;
            this.closeQueue.Width = 42;
            this.closeQueue.AccessibleName = "關閉工作佇列";
            this.cardsPanel.AutoScroll = true;
            this.cardsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardsPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.cardsPanel.Name = "cardsPanel";
            this.cardsPanel.Padding = new System.Windows.Forms.Padding(6, 6, 0, 6);
            this.cardsPanel.WrapContents = false;
            this.emptyQueue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.emptyQueue.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.emptyQueue.Padding = new System.Windows.Forms.Padding(0, 69, 0, 0);
            this.emptyQueue.Text = "目前沒有工作";
            this.emptyQueue.Name = "emptyQueue";
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable;
            this.MaximizeBox = false;
            this.ClientSize = new System.Drawing.Size(520, 650);
            this.Controls.Add(this.emptyQueue);
            this.Controls.Add(this.cardsPanel);
            this.Controls.Add(this.jobsList);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.queueCommands);
            this.Controls.Add(this.queueCaption);
            this.MinimumSize = new System.Drawing.Size(536, 260);
            this.MaximumSize = new System.Drawing.Size(0, 0);
            this.Name = "ImportQueueForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "工作佇列";
            this.ResumeLayout(false);
        }
    }
}
