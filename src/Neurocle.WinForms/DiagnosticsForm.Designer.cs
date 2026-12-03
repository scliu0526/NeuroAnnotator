using System.Drawing;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;

namespace Neurocle.WinForms
{
    partial class DiagnosticsForm
    {
        private Panel caption;
        private ThemeButton closeCaption;
        private Panel details;
        private Label usage;
        private FlowLayoutPanel footer;
        private ThemeButton openFolder;
        private ThemeButton closeButton;

        private void InitializeComponent()
        {
            this.caption = new Panel();
            this.closeCaption = new ThemeButton();
            this.details = new Panel();
            this.usage = new Label();
            this.footer = new FlowLayoutPanel();
            this.openFolder = new ThemeButton();
            this.closeButton = new ThemeButton();
            this.caption.SuspendLayout();
            this.details.SuspendLayout();
            this.footer.SuspendLayout();
            this.SuspendLayout();

            this.caption.Dock = DockStyle.Top;
            this.caption.Height = 37;
            this.caption.Padding = new Padding(0, 0, 0, 1);
            this.caption.Controls.Add(this.closeCaption);
            this.closeCaption.Dock = DockStyle.Right;
            this.closeCaption.Width = 44;
            this.closeCaption.DialogResult = DialogResult.Cancel;
            this.closeCaption.TabStop = false;

            this.details.Dock = DockStyle.Fill;
            this.details.Padding = new Padding(0, 24, 0, 0);
            this.details.Controls.Add(this.usage);
            this.usage.Dock = DockStyle.Top;
            this.usage.Height = 45;
            this.usage.Name = "usage";
            this.usage.TextAlign = ContentAlignment.MiddleLeft;
            this.usage.Padding = new Padding(71, 0, 14, 0);
            this.usage.TabIndex = 0;

            this.footer.Dock = DockStyle.Bottom;
            this.footer.Height = 74;
            this.footer.FlowDirection = FlowDirection.RightToLeft;
            this.footer.WrapContents = false;
            this.footer.Padding = new Padding(0, 13, 10, 0);
            this.footer.Controls.Add(this.openFolder);
            this.footer.Controls.Add(this.closeButton);
            this.openFolder.Name = "openFolder";
            this.openFolder.Size = new Size(196, 44);
            this.openFolder.Margin = new Padding(8, 0, 0, 0);
            this.openFolder.TabIndex = 1;
            this.openFolder.Text = Strings.OpenLogsFolder;
            this.openFolder.Click += this.OpenFolder_Click;
            this.closeButton.Name = "closeButton";
            this.closeButton.Size = new Size(100, 44);
            this.closeButton.Margin = Padding.Empty;
            this.closeButton.TabIndex = 2;
            this.closeButton.Text = Strings.Close;
            this.closeButton.DialogResult = DialogResult.OK;

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(600, 280);
            this.Name = "DiagnosticsForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = Strings.DiagnosticsTitle;
            this.Controls.Add(this.details);
            this.Controls.Add(this.footer);
            this.Controls.Add(this.caption);
            this.CancelButton = this.closeButton;
            this.Shown += this.DiagnosticsForm_Shown;
            this.caption.ResumeLayout(false);
            this.details.ResumeLayout(false);
            this.footer.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
