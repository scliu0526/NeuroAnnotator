using System.Drawing;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    partial class MissingImagesForm
    {
        private Panel caption;
        private Panel listFrame;
        private Panel content;
        private ThemeButton closeCaption;
        private WorkspaceRecordList images;
        private Label emptyMessage;
        private ThemeButton relink;
        private ThemeButton delete;
        private ThemeButton closeButton;
        private FlowLayoutPanel buttonsPanel;

        private void InitializeComponent()
        {
            this.caption = new Panel();
            this.listFrame = new Panel();
            this.content = new Panel();
            this.closeCaption = new ThemeButton();
            this.images = new WorkspaceRecordList();
            this.emptyMessage = new Label();
            this.relink = new ThemeButton();
            this.delete = new ThemeButton();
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
            this.listFrame.Controls.Add(this.images);
            this.listFrame.Controls.Add(this.emptyMessage);
            this.emptyMessage.Dock = DockStyle.Top;
            this.emptyMessage.Padding = new Padding(14, 0, 0, 0);
            this.emptyMessage.Height = 43;
            this.emptyMessage.TextAlign = ContentAlignment.MiddleLeft;
            this.emptyMessage.Visible = false;
            this.images.DisplayMember = "OriginalFileName";
            this.images.Dock = DockStyle.Fill;
            this.images.Name = "images";
            this.images.AccessibleName = Strings.MissingImagesTitle;
            this.images.SelectedIndexChanged += this.Images_SelectedIndexChanged;
            this.images.TabIndex = 0;

            this.buttonsPanel.Dock = DockStyle.Bottom;
            this.buttonsPanel.Height = 73;
            this.buttonsPanel.FlowDirection = FlowDirection.RightToLeft;
            this.buttonsPanel.Name = "buttonsPanel";
            this.buttonsPanel.Padding = new Padding(0, 13, 11, 0);
            this.buttonsPanel.TabIndex = 1;
            this.buttonsPanel.WrapContents = false;
            this.buttonsPanel.Controls.Add(this.relink);
            this.buttonsPanel.Controls.Add(this.delete);
            this.buttonsPanel.Controls.Add(this.closeButton);

            this.relink.Name = "relink";
            this.relink.Size = new Size(142, 42);
            this.relink.TabIndex = 2;
            this.relink.Margin = new Padding(9, 0, 0, 0);
            this.relink.Text = Strings.RelinkImage;
            this.relink.Enabled = false;
            this.relink.Click += this.Relink_Click;

            this.delete.Name = "delete";
            this.delete.Size = new Size(132, 42);
            this.delete.TabIndex = 1;
            this.delete.Margin = new Padding(9, 0, 0, 0);
            this.delete.Text = Strings.DeleteMissingImage;
            this.delete.Enabled = false;
            this.delete.Click += this.Delete_Click;

            this.closeButton.Name = "closeButton";
            this.closeButton.Size = new Size(92, 42);
            this.closeButton.TabIndex = 0;
            this.closeButton.Margin = Padding.Empty;
            this.closeButton.Text = Strings.Close;
            this.closeButton.DialogResult = DialogResult.OK;

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.MinimumSize = new Size(480, 320);
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(720, 500);
            this.Name = "MissingImagesForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = Strings.MissingImagesTitle;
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
