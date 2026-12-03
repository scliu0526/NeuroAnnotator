using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    partial class AnnotationSetCreationDialog
    {
        private Panel headerPanel;
        private Panel contentPanel;
        private Label typeLabel;
        private TableLayoutPanel cardLayout;
        private AnnotationTypeCard claCard;
        private AnnotationTypeCard obdCard;
        private AnnotationTypeCard segCard;
        private Panel namePanel;
        private Label nameLabel;
        private TextBox name;
        private FlowLayoutPanel footerPanel;
        private ThemeButton closeButton;
        private ThemeButton cancelButton;
        private ThemeButton createButton;

        private void InitializeComponent()
        {
            this.headerPanel = new Panel();
            this.contentPanel = new Panel();
            this.typeLabel = new Label();
            this.cardLayout = new TableLayoutPanel();
            this.claCard = new AnnotationTypeCard();
            this.obdCard = new AnnotationTypeCard();
            this.segCard = new AnnotationTypeCard();
            this.nameLabel = new Label();
            this.namePanel = new Panel();
            this.name = new TextBox();
            this.footerPanel = new FlowLayoutPanel();
            this.closeButton = new ThemeButton();
            this.cancelButton = new ThemeButton();
            this.createButton = new ThemeButton();
            this.headerPanel.SuspendLayout();
            this.contentPanel.SuspendLayout();
            this.cardLayout.SuspendLayout();
            this.namePanel.SuspendLayout();
            this.footerPanel.SuspendLayout();
            this.SuspendLayout();

            this.headerPanel.Dock = DockStyle.Top;
            this.headerPanel.Height = 40;
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Padding = new Padding(0, 0, 0, 1);
            this.headerPanel.Controls.Add(this.closeButton);
            this.closeButton.Dock = DockStyle.Right;
            this.closeButton.Width = 46;
            this.closeButton.Name = "closeButton";
            this.closeButton.TabStop = false;
            this.closeButton.DialogResult = DialogResult.Cancel;

            this.contentPanel.Dock = DockStyle.Fill;
            this.contentPanel.AutoScroll = true;
            this.contentPanel.Size = new Size(780, 286);
            this.contentPanel.Name = "contentPanel";
            this.contentPanel.Controls.Add(this.typeLabel);
            this.contentPanel.Controls.Add(this.cardLayout);
            this.contentPanel.Controls.Add(this.nameLabel);
            this.contentPanel.Controls.Add(this.namePanel);
            this.typeLabel.Name = "typeLabel";
            this.typeLabel.Bounds = new Rectangle(17, 20, 740, 24);
            this.typeLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.cardLayout.Name = "cardLayout";
            this.cardLayout.ColumnCount = 3;
            this.cardLayout.RowCount = 1;
            this.cardLayout.Bounds = new Rectangle(14, 53, 752, 113);
            this.cardLayout.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333F));
            this.cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333F));
            this.cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3334F));
            this.cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.cardLayout.Controls.Add(this.claCard, 0, 0);
            this.cardLayout.Controls.Add(this.obdCard, 1, 0);
            this.cardLayout.Controls.Add(this.segCard, 2, 0);
            this.claCard.Dock = DockStyle.Fill;
            this.claCard.Name = "claCard";
            this.claCard.TabIndex = 0;
            this.claCard.Margin = new Padding(3, 2, 3, 2);
            this.obdCard.Dock = DockStyle.Fill;
            this.obdCard.Name = "obdCard";
            this.obdCard.TabIndex = 1;
            this.obdCard.Margin = new Padding(3, 2, 3, 2);
            this.segCard.Dock = DockStyle.Fill;
            this.segCard.Name = "segCard";
            this.segCard.TabIndex = 2;
            this.segCard.Margin = new Padding(3, 2, 3, 2);
            this.nameLabel.Name = "nameLabel";
            this.nameLabel.Bounds = new Rectangle(17, 192, 740, 26);
            this.nameLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.namePanel.Name = "namePanel";
            this.namePanel.Bounds = new Rectangle(17, 222, 746, 38);
            this.namePanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.namePanel.TabIndex = 1;
            this.namePanel.Controls.Add(this.name);
            this.name.Name = "name";
            this.name.BorderStyle = BorderStyle.None;
            this.name.Bounds = new Rectangle(12, 8, 722, 24);
            this.name.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            this.footerPanel.Name = "footerPanel";
            this.footerPanel.Dock = DockStyle.Bottom;
            this.footerPanel.Size = new Size(780, 80);
            this.footerPanel.TabIndex = 2;
            this.footerPanel.FlowDirection = FlowDirection.RightToLeft;
            this.footerPanel.WrapContents = false;
            this.footerPanel.Padding = new Padding(0, 17, 17, 0);
            this.footerPanel.Controls.Add(this.createButton);
            this.footerPanel.Controls.Add(this.cancelButton);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.DialogResult = DialogResult.Cancel;
            this.cancelButton.Size = new Size(126, 42);
            this.cancelButton.Margin = Padding.Empty;
            this.createButton.Name = "createButton";
            this.createButton.DialogResult = DialogResult.OK;
            this.createButton.Size = new Size(123, 42);
            this.createButton.Margin = new Padding(13, 0, 0, 0);
            this.createButton.TabIndex = 1;

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(780, 406);
            this.Name = "AnnotationSetCreationDialog";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Controls.Add(this.contentPanel);
            this.Controls.Add(this.footerPanel);
            this.Controls.Add(this.headerPanel);
            this.AcceptButton = this.createButton;
            this.CancelButton = this.cancelButton;
            this.headerPanel.ResumeLayout(false);
            this.contentPanel.ResumeLayout(false);
            this.cardLayout.ResumeLayout(false);
            this.namePanel.ResumeLayout(false);
            this.footerPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
