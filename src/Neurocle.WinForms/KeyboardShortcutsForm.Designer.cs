using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    partial class KeyboardShortcutsForm
    {
        private Panel caption;
        private ThemeButton closeCaption;
        private Panel content;
        private Panel listFrame;
        private ShortcutList shortcutsList;

        private void InitializeComponent()
        {
            this.caption = new Panel();
            this.closeCaption = new ThemeButton();
            this.content = new Panel();
            this.listFrame = new Panel();
            this.shortcutsList = new ShortcutList();
            this.caption.SuspendLayout();
            this.content.SuspendLayout();
            this.listFrame.SuspendLayout();
            this.SuspendLayout();

            this.caption.Dock = DockStyle.Top;
            this.caption.Height = 29;
            this.caption.Padding = new Padding(0, 0, 0, 1);
            this.caption.Controls.Add(this.closeCaption);
            this.closeCaption.Dock = DockStyle.Right;
            this.closeCaption.Width = 42;
            this.closeCaption.TabStop = false;
            this.closeCaption.DialogResult = DialogResult.Cancel;

            this.content.Dock = DockStyle.Fill;
            this.content.Padding = new Padding(12, 11, 10, 13);
            this.content.Controls.Add(this.listFrame);
            this.listFrame.Dock = DockStyle.Fill;
            this.listFrame.Padding = new Padding(1);
            this.listFrame.Controls.Add(this.shortcutsList);
            this.shortcutsList.Dock = DockStyle.Fill;
            this.shortcutsList.BorderStyle = BorderStyle.None;
            this.shortcutsList.FullRowSelect = true;
            this.shortcutsList.HideSelection = false;
            this.shortcutsList.MultiSelect = false;
            this.shortcutsList.Name = "Shortcuts";
            this.shortcutsList.AccessibleName = "快捷鍵";
            this.shortcutsList.ShowItemToolTips = true;
            this.shortcutsList.TabIndex = 0;
            this.shortcutsList.UseCompatibleStateImageBehavior = false;
            this.shortcutsList.View = View.Details;
            this.shortcutsList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            this.shortcutsList.Columns.Add("按鍵", 177);
            this.shortcutsList.Columns.Add("功能", 259);
            this.shortcutsList.Columns.Add("適用範圍與條件", 420);

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.MinimumSize = new Size(560, 330);
            this.ClientSize = new Size(900, 450);
            this.Name = "KeyboardShortcutsForm";
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "快捷鍵";
            this.Controls.Add(this.content);
            this.Controls.Add(this.caption);
            this.CancelButton = this.closeCaption;
            this.caption.ResumeLayout(false);
            this.content.ResumeLayout(false);
            this.listFrame.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
