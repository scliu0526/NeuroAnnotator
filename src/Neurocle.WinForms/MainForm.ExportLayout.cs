using System;
using System.Drawing;
using System.Windows.Forms;
using Neurocle.Application.Projects;

namespace Neurocle.WinForms
{
    public sealed partial class MainForm
    {
        private Panel exportWorkspace;
        private Label exportSetCaption;
        private Label exportSelectionCaption;
        private Panel exportArchiveGroup;
        private Panel exportRoiGroup;
        private Panel exportJsonGroup;
        private Label exportArchiveHeading;
        private Label exportJsonHeading;
        private Label exportRoiHeading;
        private Label exportJsonHint;
        private FlowLayoutPanel exportArchiveActions;
        private FlowLayoutPanel exportRoiActions;
        private ThemeButton exportRoiSelected;
        private ThemeButton exportRoiAll;

        private void InitializeExportWorkspace()
        {
            exportPage.Padding = new Padding(4, 28, 4, 0);
            var captionFont = new Font("Microsoft JhengHei UI", 15F);
            Disposed += (sender, args) => captionFont.Dispose();
            exportWorkspace = new Panel
            {
                Name = "exportWorkspace",
                Dock = DockStyle.Fill,
                Padding = new Padding(32, 9, 22, 10),
                AutoScroll = true
            };
            exportSetCaption = new Label
            {
                Name = "exportSetCaption",
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(18, 0, 8, 0),
                Font = captionFont,
            };
            exportSetCaption.Paint += DrawExportOutline;
            exportSelectionCaption = new Label
            {
                Name = "exportSelectionCaption",
                Dock = DockStyle.Top,
                Height = 43,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 10),
                Font = captionFont,
            };
            exportJsonHint = new Label { Name = "exportJsonHint", Font = captionFont, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Visible = false };
            exportArchiveActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 69,
                WrapContents = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            exportRoiSelected = new ThemeButton { Name = "exportRoiSelected", Text = "匯出選取 ROI" };
            exportRoiAll = new ThemeButton { Name = "exportRoiAll", Text = "匯出全部 ROI" };
            exportRoiSelected.Click += ExportRoiSelected_Click;
            exportRoiAll.Click += ExportRoiAll_Click;
            exportArchiveActions.Controls.AddRange(new Control[] { exportSelected, exportAll });
            exportRoiActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 71,
                WrapContents = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            exportRoiActions.Controls.AddRange(new Control[] { exportRoiSelected, exportRoiAll });
            exportArchiveGroup = CreateExportGroup("圖片 ZIP", "exportArchiveGroup", 177, captionFont, out exportArchiveHeading, exportSelectionCaption, exportArchiveActions);
            exportRoiGroup = CreateExportGroup("分類 ROI ZIP", "exportRoiGroup", 177, captionFont, out exportRoiHeading, exportRoiActions);
            exportJsonGroup = CreateExportGroup("標註 JSON", "exportJsonGroup", 139, captionFont, out exportJsonHeading, exportJson, exportJsonHint);
            exportWorkspace.Controls.AddRange(new Control[]
            {
                exportJsonGroup, new Panel { Dock = DockStyle.Top, Height = 22 }, exportRoiGroup,
                new Panel { Dock = DockStyle.Top, Height = 22 }, exportArchiveGroup,
                new Panel { Dock = DockStyle.Top, Height = 25 }, exportSetCaption
            });
            exportPage.Controls.Add(exportWorkspace);
            foreach (ThemeButton command in new[] { exportSelected, exportAll, exportJson })
            {
                command.Dock = DockStyle.None;
                command.TextSize = 15F;
                command.CenterContent = true;
                command.Margin = new Padding(2, 0, 18, 8);
            }
            exportRoiSelected.Glyph = exportRoiAll.Glyph = UiGlyph.Zip;
            exportRoiSelected.TextSize = exportRoiAll.TextSize = 15F;
            exportRoiSelected.CenterContent = exportRoiAll.CenterContent = true;
            exportRoiSelected.Margin = exportRoiAll.Margin = new Padding(2, 0, 18, 8);
            exportSelected.Glyph = exportAll.Glyph = UiGlyph.Zip;
            exportJson.Glyph = UiGlyph.Json;
            exportWorkspace.SizeChanged += (sender, args) => SizeExportWorkspace();
            SizeExportWorkspace();
        }

        private Panel CreateExportGroup(string title, string name, int height, Font font, out Label caption, params Control[] content)
        {
            var group = new Panel { Name = name, Dock = DockStyle.Top, Height = height, Padding = new Padding(18, 48, 18, 13) };
            for (int index = content.Length - 1; index >= 0; index--) group.Controls.Add(content[index]);
            var badge = new Label
            {
                AutoSize = true,
                Location = new Point(0, 1),
                Text = title,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 5, 20, 5),
                Font = font,
            };
            badge.Paint += DrawExportOutline;
            caption = badge;
            group.Controls.Add(badge);
            badge.BringToFront();
            group.Paint += (sender, args) =>
            {
                int top = badge.Top + badge.Height / 2;
                var frame = new Rectangle(0, top, group.Width - 1, group.Height - top - 1);
                if (frame.Width < 2 || frame.Height < 2) return;
                using (var outline = UiTheme.RoundedFrame(frame, 6 * DeviceDpi / 96))
                using (var pen = new Pen(appearance.Border)) args.Graphics.DrawPath(pen, outline);
            };
            return group;
        }

        private void DrawExportOutline(object sender, PaintEventArgs args)
        {
            Rectangle bounds = ((Control)sender).ClientRectangle;
            if (bounds.Width < 2 || bounds.Height < 2) return;
            bounds.Width--;
            bounds.Height--;
            using (var outline = UiTheme.RoundedFrame(bounds, 6 * DeviceDpi / 96))
            using (var pen = new Pen(appearance.Border)) args.Graphics.DrawPath(pen, outline);
        }

        private void SizeExportWorkspace()
        {
            int scale = DeviceDpi;
            int width = Math.Max(1, exportWorkspace.ClientSize.Width - exportWorkspace.Padding.Horizontal - 6);
            bool wrap = width < 702 * scale / 96;
            int commandWidth = Math.Max(1, Math.Min(382 * scale / 96, wrap ? width - 48 * scale / 96 : (width - 70 * scale / 96) / 2));
            int commandHeight = 63 * scale / 96;
            exportSelected.Size = exportAll.Size = new Size(commandWidth, commandHeight);
            exportRoiSelected.Size = exportRoiAll.Size = new Size(commandWidth, commandHeight);
            exportJson.Size = new Size(Math.Max(1, Math.Min(400 * scale / 96, width - 44 * scale / 96)), commandHeight);
            foreach (ThemeButton command in new[] { exportSelected, exportAll, exportRoiSelected, exportRoiAll })
            {
                bool wide = command.Width >= 360 * scale / 96;
                command.GlyphSize = wide ? 48 : 32;
                command.ContentInset = wide ? 54 : 0;
                command.GlyphTextGap = wide ? (command == exportAll ? 35 : 27) : 9;
                command.Invalidate();
            }
            bool showHint = exportJsonHint.Text.Length != 0;
            int inset = exportJsonGroup.Padding.Left + 2;
            exportJsonHint.Bounds = new Rectangle(inset, 46 * scale / 96, Math.Max(1, width - inset * 2), 31 * scale / 96);
            exportJson.Location = new Point(inset, (showHint ? 86 : 53) * scale / 96);
            exportArchiveActions.Height = (wrap ? 142 : 71) * scale / 96;
            exportRoiActions.Height = exportArchiveActions.Height;
            exportArchiveGroup.Height = (wrap ? 239 : 177) * scale / 96;
            exportRoiGroup.Height = exportArchiveGroup.Height;
            exportJsonGroup.Height = (showHint ? 172 : 139) * scale / 96;
        }

        private void ApplyExportWorkspaceAppearance(UiTheme theme)
        {
            foreach (Control panel in new Control[] { exportPage, exportWorkspace, exportSetCaption, exportArchiveGroup, exportRoiGroup, exportJsonGroup })
            {
                theme.ColorSurface(panel, theme.Background);
                panel.Invalidate();
            }
            foreach (ThemeButton command in new[] { exportSelected, exportAll, exportJson }) command.ApplyTheme(theme);
            theme.ColorSurface(exportArchiveHeading, theme.Panel);
            theme.ColorSurface(exportRoiHeading, theme.Panel);
            theme.ColorSurface(exportJsonHeading, theme.Panel);
            theme.ColorSurface(exportJsonHint, theme.Background);
            exportJsonHint.ForeColor = theme.Muted;
            exportRoiSelected.ApplyTheme(theme);
            exportRoiAll.ApplyTheme(theme);
        }

        private void UpdateExportWorkspace()
        {
            if (exportWorkspace == null) return;
            var set = SelectedAnnotationSet;
            exportSetCaption.Text = set == null ? "目前標註集：未選取" : $"目前標註集：{set.Name}（{set.Type.ToString().ToUpperInvariant()}）";
            int selected = imageBrowser.SelectedImageCount;
            bool hasProject = project != null && !importInProgress;
            bool hasImages = imageBrowser.Rows.Count > 0;
            imageBrowser.ShowExportEmptyState = project != null && !hasImages;
            exportSelectionCaption.Text = $"已選取 {selected} 張" + (project != null && !hasImages ? "　專案尚無圖片可匯出。" : string.Empty);
            exportSelected.Enabled = hasProject && selected > 0;
            exportAll.Enabled = hasProject && hasImages;
            exportJson.Enabled = hasProject && set != null;
            bool canExportRoi = hasProject && hasImages && set != null && (set.Type == AnnotationSetType.Obd || set.Type == AnnotationSetType.Seg);
            exportRoiSelected.Enabled = canExportRoi && selected > 0;
            exportRoiAll.Enabled = canExportRoi;
            string hint = project == null ? string.Empty : set == null ? "沒有可匯出的標註集。" : !hasImages ? "這份 JSON 仍會包含標註集類型與類別定義。" : string.Empty;
            if (exportJsonHint.Text != hint)
            {
                exportJsonHint.Text = hint;
                exportJsonHint.Visible = hint.Length != 0;
                SizeExportWorkspace();
            }
        }
    }
}
