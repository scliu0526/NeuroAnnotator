using System;
using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    internal sealed class WorkspaceMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly UiTheme theme;

        internal WorkspaceMenuRenderer(UiTheme theme)
        {
            this.theme = theme;
            RoundedEdges = false;
        }

        internal static void ApplyClearCommands(ContextMenuStrip menu, ToolStripMenuItem retest, ToolStripMenuItem annotation, ToolStripMenuItem dataset, UiTheme theme, Font font, int dpi)
        {
            menu.Renderer = new WorkspaceMenuRenderer(theme);
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Font = font;
            menu.Padding = new Padding(3 * dpi / 96);
            menu.AutoSize = false;
            menu.Size = new Size(276 * dpi / 96, 156 * dpi / 96);
            retest.Tag = UiGlyph.ClearRetest;
            annotation.Tag = UiGlyph.ClearAnnotation;
            dataset.Tag = UiGlyph.Unassigned;
            foreach (ToolStripItem command in new[] { retest, annotation, dataset })
            {
                command.AutoSize = false;
                command.Size = new Size(270 * dpi / 96, 50 * dpi / 96);
            }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            UiTheme.Fill(e.Graphics, e.ToolStrip is ToolStripDropDown ? theme.Panel : theme.Background, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(theme.Border))
            {
                if (e.ToolStrip is ToolStripDropDown)
                {
                    var bounds = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                    using (var frame = UiTheme.RoundedFrame(bounds, 7 * e.ToolStrip.DeviceDpi / 96)) e.Graphics.DrawPath(pen, frame);
                }
                else e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            bool selected = e.Item.Selected || e.Item.Pressed;
            if (e.ToolStrip is MenuStrip && e.Item is ToolStripMenuItem)
            {
                if (selected && e.Item.Width > 4 && e.Item.Height > 4)
                {
                    var bounds = new Rectangle(2, 2, e.Item.Width - 4, e.Item.Height - 4);
                    using (var frame = UiTheme.RoundedFrame(bounds, 7 * e.ToolStrip.DeviceDpi / 96))
                    using (var fill = new SolidBrush(e.Item.Pressed ? theme.Selection : theme.Hover))
                    using (var edge = new Pen(theme.Focus))
                    {
                        e.Graphics.FillPath(fill, frame);
                        e.Graphics.DrawPath(edge, frame);
                    }
                }
                return;
            }
            if (e.Item.Tag is UiGlyph glyph)
            {
                if (selected)
                {
                    int inset = Math.Max(2, e.Item.Height / 16);
                    var bounds = new Rectangle(inset, 0, e.Item.Width - inset * 2 - 1, e.Item.Height - 1);
                    using (var selection = UiTheme.RoundedFrame(bounds, Math.Max(3, e.Item.Height / 10)))
                    using (var brush = new SolidBrush(theme.Selection))
                    using (var edge = new Pen(theme.Focus))
                    {
                        e.Graphics.FillPath(brush, selection);
                        e.Graphics.DrawPath(edge, selection);
                    }
                }
                bool mainCommand = IsMainMenuCommand(e.ToolStrip);
                int size = mainCommand ? e.Item.Height * 2 / 3 : e.Item.Height * 4 / 5;
                int left = mainCommand ? e.Item.Height * 3 / 8 : e.Item.Height / 2;
                Color icon = !e.Item.Enabled ? theme.DisabledText : selected ? theme.SelectionText : theme.Text;
                UiGlyphs.Draw(e.Graphics, glyph, new Rectangle(left, (e.Item.Height - size) / 2, size, size), icon);
            }
            else if (selected) UiTheme.Fill(e.Graphics, e.Item.Pressed ? theme.Pressed : theme.Hover, new Rectangle(Point.Empty, e.Item.Size));
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) { OnRenderMenuItemBackground(e); }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { UiTheme.Fill(e.Graphics, theme.Panel, e.AffectedBounds); }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? theme.Text : theme.DisabledText;
            if (e.ToolStrip is MenuStrip && e.Item is ToolStripMenuItem && e.Item.Pressed && e.Item.Enabled)
                e.TextColor = theme.SelectionText;
            if (e.Item is ToolStripButton)
            {
                DrawCaptionGlyph(e.Graphics, e.Item.Text, e.Item.Size, theme.Text);
                return;
            }
            if (e.Item.Name == "workspaceBrand")
            {
                int inset = 42 * e.ToolStrip.DeviceDpi / 96;
                var bounds = new Rectangle(inset, 0, Math.Max(1, e.Item.Width - inset), e.Item.Height);
                const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                int measured = TextRenderer.MeasureText(e.Text, e.TextFont, Size.Empty, flags).Width;
                if (measured > bounds.Width)
                {
                    float size = Math.Max(8F, e.TextFont.Size * bounds.Width / measured);
                    using (var font = new Font(e.TextFont.FontFamily, size))
                        TextRenderer.DrawText(e.Graphics, e.Text, font, bounds, e.TextColor, flags);
                }
                else TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, bounds, e.TextColor, flags);
                return;
            }
            else if (e.Item.Tag is UiGlyph)
            {
                int left = IsMainMenuCommand(e.ToolStrip) ? e.Item.Height * 4 / 3 : e.Item.Height * 9 / 5;
                e.TextRectangle = new Rectangle(left, 0, Math.Max(1, e.Item.Width - left - 8), e.Item.Height);
                e.TextFormat = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                if (e.Item.Selected && e.Item.Enabled) e.TextColor = theme.SelectionText;
            }
            base.OnRenderItemText(e);
        }

        private static bool IsMainMenuCommand(ToolStrip owner)
        {
            return owner is ToolStripDropDown dropDown && dropDown.OwnerItem?.Owner is MenuStrip;
        }

        private static void DrawCaptionGlyph(Graphics graphics, string symbol, Size size, Color color)
        {
            int x = size.Width / 2;
            int y = size.Height / 2;
            int radius = Math.Max(5, size.Height * 8 / 43);
            using (var line = new Pen(color, 1.5F))
            {
                if (symbol == "×")
                {
                    graphics.DrawLine(line, x - radius, y - radius, x + radius, y + radius);
                    graphics.DrawLine(line, x - radius, y + radius, x + radius, y - radius);
                }
                else if (symbol == "─") graphics.DrawLine(line, x - radius, y, x + radius, y);
                else if (symbol == "❐")
                {
                    graphics.DrawRectangle(line, x - radius, y - radius + 4, 2 * radius - 4, 2 * radius - 4);
                    graphics.DrawLines(line, new[] { new Point(x - radius + 4, y - radius), new Point(x + radius, y - radius), new Point(x + radius, y + radius - 4) });
                }
                else graphics.DrawRectangle(line, x - radius, y - radius, 2 * radius, 2 * radius);
            }
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Item.Name == "workspaceBrand")
                e.Graphics.DrawImageUnscaled(e.Image, 2, (e.Item.Height - e.Image.Height) / 2);
            else base.OnRenderItemImage(e);
        }
    }
}
