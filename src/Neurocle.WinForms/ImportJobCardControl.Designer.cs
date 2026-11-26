using System.Drawing;
using System.ComponentModel;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    partial class ImportJobCardControl
    {
        private IContainer components;
        private Label sourceLabel;
        private Label kindLabel;
        private Label statusLabel;
        private Label progressLabel;
        private QueueProgressBar progressBar;
        private TextBox detailsLabel;
        private ThemeButton detailsButton;
        private ThemeButton copyDetailsButton;
        private ThemeButton cancelButton;
        private ThemeButton viewImportedImagesButton;
        private ThemeButton openExportButton;
        private ToolTip toolTip;

        private void InitializeComponent()
        {
            components = new Container();
            sourceLabel = new Label();
            kindLabel = new Label();
            statusLabel = new Label();
            progressLabel = new Label();
            progressBar = new QueueProgressBar();
            detailsLabel = new TextBox();
            detailsButton = new ThemeButton();
            copyDetailsButton = new ThemeButton();
            cancelButton = new ThemeButton();
            viewImportedImagesButton = new ThemeButton();
            openExportButton = new ThemeButton();
            toolTip = new ToolTip(components);
            SuspendLayout();
            sourceLabel.AutoEllipsis = true;
            sourceLabel.BackColor = System.Drawing.Color.Transparent;
            sourceLabel.Dock = DockStyle.None;
            sourceLabel.ForeColor = System.Drawing.SystemColors.ControlText;
            sourceLabel.Location = new Point(8, 8);
            sourceLabel.Size = new Size(230, 24);
            sourceLabel.Name = "sourceLabel";
            sourceLabel.Text = "匯入圖片：sample.png";
            sourceLabel.TextAlign = ContentAlignment.MiddleLeft;
            kindLabel.Name = "kindLabel";
            kindLabel.AutoSize = true;
            kindLabel.Visible = false;
            statusLabel.AutoSize = true;
            statusLabel.Name = "statusLabel";
            statusLabel.Location = new Point(8, 36);
            statusLabel.Text = Strings.ImportQueueWaiting;
            progressLabel.AutoSize = true;
            progressLabel.Name = "progressLabel";
            progressLabel.Location = new Point(120, 36);
            progressLabel.Text = "0 / 1";
            progressBar.Location = new Point(8, 60);
            progressBar.Size = new Size(230, 12);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            progressBar.Name = "progressBar";
            progressBar.Style = ProgressBarStyle.Continuous;
            detailsLabel.ReadOnly = true;
            detailsLabel.Multiline = true;
            detailsLabel.ScrollBars = ScrollBars.Vertical;
            detailsLabel.WordWrap = true;
            detailsLabel.Dock = DockStyle.None;
            detailsLabel.Height = 52;
            detailsLabel.Location = new Point(0, 0);
            detailsLabel.Size = new Size(0, 0);
            detailsLabel.Name = "detailsLabel";
            detailsLabel.Visible = false;
            detailsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            detailsButton.AutoSize = true;
            detailsButton.Location = new Point(250, 28);
            detailsButton.Name = "detailsButton";
            detailsButton.Text = Strings.ShowDetails;
            detailsButton.Visible = true;
            detailsButton.Click += DetailsButton_Click;
            copyDetailsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            copyDetailsButton.AutoSize = true;
            copyDetailsButton.Name = "copyDetailsButton";
            copyDetailsButton.Text = Strings.CopyDetails;
            copyDetailsButton.Visible = false;
            copyDetailsButton.Click += CopyDetailsButton_Click;
            cancelButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            cancelButton.AutoSize = true;
            cancelButton.Location = new Point(325, 28);
            cancelButton.Name = "cancelButton";
            cancelButton.Text = Strings.Cancel;
            cancelButton.Visible = true;
            cancelButton.Click += CancelButton_Click;
            viewImportedImagesButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            viewImportedImagesButton.AutoSize = true;
            viewImportedImagesButton.Location = new Point(8, 90);
            viewImportedImagesButton.Name = "viewImportedImagesButton";
            viewImportedImagesButton.Text = Strings.ViewImportedImages;
            viewImportedImagesButton.Visible = true;
            viewImportedImagesButton.Click += ViewImportedImagesButton_Click;
            openExportButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openExportButton.AutoSize = true;
            openExportButton.Location = new Point(8, 90);
            openExportButton.Name = "openExportButton";
            openExportButton.Text = "開啟輸出";
            openExportButton.Visible = false;
            openExportButton.Click += OpenExportButton_Click;
            AutoScaleMode = AutoScaleMode.Font;
            BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(detailsLabel);
            Controls.Add(copyDetailsButton);
            Controls.Add(cancelButton);
            Controls.Add(viewImportedImagesButton);
            Controls.Add(openExportButton);
            Controls.Add(detailsButton);
            Controls.Add(progressLabel);
            Controls.Add(progressBar);
            Controls.Add(statusLabel);
            Controls.Add(sourceLabel);
            Controls.Add(kindLabel);
            Margin = new Padding(4);
            MinimumSize = new Size(420, 124);
            Name = "ImportJobCardControl";
            Size = new Size(420, 128);
            ResumeLayout(false);
            PerformLayout();
            sourceLabel.BringToFront();
            statusLabel.BringToFront();
            progressLabel.BringToFront();
            progressBar.BringToFront();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }
    }
}
