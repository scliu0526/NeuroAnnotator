using System;
using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    public sealed partial class MainForm
    {
        private ToolStripLabel workspaceBrand;
        private ToolStripButton workspaceMaximize;
        private Bitmap workspaceBrandIcon;
        private bool usesWorkspaceCaption;

        private void InitializeWorkspaceChrome()
        {
            usesWorkspaceCaption = true;
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            var menuFont = new Font(Font.FontFamily, 15F);
            var brandFont = new Font(Font.FontFamily, 19F);
            menu.Font = menuFont;
            menu.ShowItemToolTips = true;
            workspaceBrandIcon = new Bitmap(30, 30);
            workspaceBrand = new ToolStripLabel("NeuroAnnotator", workspaceBrandIcon)
            {
                AutoSize = false,
                Size = new Size(183, menu.Height),
                Font = brandFont,
                Name = "workspaceBrand",
                AutoToolTip = false,
                TextAlign = ContentAlignment.MiddleLeft,
                ImageScaling = ToolStripItemImageScaling.None,
                TextImageRelation = TextImageRelation.ImageBeforeText
            };
            menu.Items.Insert(0, workspaceBrand);
            CreateCaptionButton("×", "關閉", (sender, args) => RequestClose());
            workspaceMaximize = CreateCaptionButton("□", "最大化", (sender, args) => ToggleWorkspaceMaximize());
            CreateCaptionButton("─", "最小化", (sender, args) => WindowState = FormWindowState.Minimized);
            menu.MouseDown += WorkspaceCaption_MouseDown;
            menu.SizeChanged += (sender, args) => SizeWorkspaceChrome();
            menu.DpiChangedAfterParent += (sender, args) =>
            {
                ApplyWorkspaceChrome(appearance);
                SizeWorkspaceChrome();
            };
            SizeWorkspaceChrome();
            Resize += (sender, args) =>
            {
                bool maximized = WindowState == FormWindowState.Maximized;
                workspaceMaximize.Text = maximized ? "❐" : "□";
                workspaceMaximize.AccessibleName = maximized ? "還原" : "最大化";
            };
            Disposed += (sender, args) =>
            {
                workspaceBrandIcon.Dispose();
                menuFont.Dispose();
                brandFont.Dispose();
            };
        }

        private ToolStripButton CreateCaptionButton(string symbol, string label, EventHandler onClick)
        {
            var button = new ToolStripButton(symbol)
            {
                AccessibleName = label,
                ToolTipText = label,
                AutoSize = false,
                Size = new Size(68, menu.Height),
                Alignment = ToolStripItemAlignment.Right,
                Margin = Padding.Empty,
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };
            button.Click += onClick;
            menu.Items.Add(button);
            return button;
        }

        private void SizeWorkspaceChrome()
        {
            int dpi = menu.DeviceDpi;
            int topInset = Math.Max(1, 5 * dpi / 96);
            var padding = new Padding(18 * dpi / 96, topInset, 0, 0);
            int itemHeight = Math.Max(1, menu.Height - topInset);
            menu.SuspendLayout();
            menu.Padding = padding;
            int available = Math.Max(1, menu.ClientSize.Width - padding.Horizontal - 12);
            double scale = Math.Min(menu.Height / 43d, available / 707d);
            workspaceBrand.Size = new Size((int)(183 * scale), itemHeight);
            foreach (ToolStripItem item in menu.Items)
            {
                if (item == workspaceBrand) continue;
                item.AutoSize = false;
                int referenceWidth = item is ToolStripButton ? 68 : 80;
                item.Size = new Size((int)(referenceWidth * scale), itemHeight);
            }
            menu.ResumeLayout();
        }

        private void ApplyWorkspaceChrome(UiTheme theme)
        {
            menu.ForeColor = theme.Text;
            var renderer = new WorkspaceMenuRenderer(theme);
            menu.Renderer = renderer;
            newProjectMenuItem.Tag = UiGlyph.NewProject;
            openProjectMenuItem.Tag = UiGlyph.Folder;
            saveProjectMenuItem.Tag = UiGlyph.SaveProject;
            saveProjectAsMenuItem.Tag = UiGlyph.SaveProjectAs;
            importQueueMenuItem.Tag = UiGlyph.WorkQueue;
            missingImagesMenuItem.Tag = UiGlyph.MissingImages;
            backupsMenuItem.Tag = UiGlyph.Backup;
            diagnosticsMenuItem.Tag = UiGlyph.Document;
            shortcutsMenuItem.Tag = UiGlyph.Keyboard;
            ApplyWorkspaceMenu(projectMenu, 176, renderer);
            ApplyWorkspaceMenu(jobMenu, 244, renderer);
            ApplyWorkspaceMenu(manageMenu, 186, renderer);
            ApplyWorkspaceMenu(helpMenu, 176, renderer);
            using (Graphics graphics = Graphics.FromImage(workspaceBrandIcon))
            {
                graphics.Clear(Color.Transparent);
                Color brand = theme == UiTheme.HighContrast ? theme.Accent : Color.FromArgb(31, 161, 228);
                UiGlyphs.Draw(graphics, UiGlyph.Brand, new Rectangle(0, 0, 30, 30), brand);
            }
        }

        private void ApplyWorkspaceMenu(ToolStripMenuItem menuItem, int width, WorkspaceMenuRenderer renderer)
        {
            if (!(menuItem.DropDown is ToolStripDropDownMenu dropDown)) return;
            int dpi = menu.DeviceDpi;
            int border = 3 * dpi / 96;
            int commandWidth = width * dpi / 96;
            int rowHeight = 43 * dpi / 96;
            dropDown.Renderer = renderer;
            dropDown.Font = menu.Font;
            dropDown.ShowImageMargin = false;
            dropDown.ShowCheckMargin = false;
            dropDown.AutoSize = false;
            dropDown.Padding = new Padding(border);
            dropDown.Size = new Size(commandWidth + 2 * border, dropDown.Items.Count * rowHeight + 2 * border);
            foreach (ToolStripItem command in dropDown.Items)
            {
                command.AutoSize = false;
                command.Size = new Size(commandWidth, rowHeight);
            }
        }

        private void WorkspaceCaption_MouseDown(object sender, MouseEventArgs args)
        {
            if (args.Button != MouseButtons.Left) return;
            ToolStripItem item = menu.GetItemAt(args.Location);
            if (item != null && item != workspaceBrand) return;
            if (args.Clicks == 2)
            {
                ToggleWorkspaceMaximize();
                return;
            }
            WorkspaceCaption.BeginDrag(this, menu.PointToScreen(args.Location));
        }

        private void ToggleWorkspaceMaximize()
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else
            {
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Maximized;
            }
        }

        protected override void WndProc(ref Message message)
        {
            const int calculateNonClientSize = 0x0083;
            if (usesWorkspaceCaption && message.Msg == calculateNonClientSize)
            {
                // Extend the client area under the caption while keeping the window's native system menu.
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
            const int hitTest = 0x0084;
            if (!usesWorkspaceCaption || message.Msg != hitTest || WindowState != FormWindowState.Normal) return;
            long packed = message.LParam.ToInt64();
            Point point = PointToClient(new Point((short)packed, (short)(packed >> 16)));
            int edge = Math.Max(4, 6 * DeviceDpi / 96);
            bool left = point.X < edge;
            bool right = point.X >= ClientSize.Width - edge;
            bool top = point.Y < edge;
            bool bottom = point.Y >= ClientSize.Height - edge;
            if (top) message.Result = new IntPtr(left ? 13 : right ? 14 : 12);
            else if (bottom) message.Result = new IntPtr(left ? 16 : right ? 17 : 15);
            else if (left || right) message.Result = new IntPtr(left ? 10 : 11);
        }

    }
}
