using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Neurocle.WinForms.Resources;
using AnnotationSetKind = Neurocle.Application.Projects.AnnotationSetType;

namespace Neurocle.WinForms
{
    internal sealed partial class AnnotationSetCreationDialog : Form
    {
        private readonly UiTheme theme;
        private readonly Font dialogFont = new Font("Microsoft JhengHei UI", 14F);
        private AnnotationSetKind? selectedType;

        internal AnnotationSetCreationDialog() : this(UiTheme.GraphiteBlue) { }

        internal AnnotationSetCreationDialog(UiTheme theme)
        {
            this.theme = theme;
            Font = dialogFont;
            InitializeComponent();
            Text = Strings.NewAnnotationSet;
            typeLabel.Text = "類型";
            nameLabel.Text = name.AccessibleName = Strings.AnnotationSetNamePrompt;
            theme.ColorSurface(this, theme.Background);
            theme.ColorSurface(name, theme.Input);
            namePanel.BackColor = theme.Input;
            ConfigureCard(claCard, AnnotationSetKind.Cla, UiGlyph.Classification, "CLA", Strings.AnnotationSetTypeCla, Strings.AnnotationSetTypeClaDescription);
            ConfigureCard(obdCard, AnnotationSetKind.Obd, UiGlyph.Detection, "OBD", Strings.AnnotationSetTypeObd, Strings.AnnotationSetTypeObdDescription);
            ConfigureCard(segCard, AnnotationSetKind.Seg, UiGlyph.Segmentation, "SEG", Strings.AnnotationSetTypeSeg, Strings.AnnotationSetTypeSegDescription);
            ConfigureButton(closeButton, UiGlyph.Close, "");
            closeButton.AccessibleName = Strings.Cancel;
            closeButton.UseParentSurface = true;
            closeButton.ShowBorder = false;
            ConfigureButton(createButton, UiGlyph.Check, Strings.CreateAnnotationSet);
            createButton.Primary = true;
            if (theme == UiTheme.GraphiteBlue) createButton.RestingBackground = theme.Focus;
            createButton.Enabled = false;
            ConfigureButton(cancelButton, UiGlyph.Close, Strings.Cancel);
            cancelButton.RestingBorder = theme.Muted;

            headerPanel.Paint += DrawHeader;
            headerPanel.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) WorkspaceCaption.BeginDrag(this, headerPanel.PointToScreen(args.Location));
            };
            footerPanel.Paint += (sender, args) => DrawDivider(args.Graphics, footerPanel.Width, 0);
            namePanel.Paint += DrawNameFrame;
            namePanel.Click += (sender, args) => name.Focus();
            name.Enter += (sender, args) =>
            {
                contentPanel.ScrollControlIntoView(namePanel);
                namePanel.Invalidate();
            };
            name.Leave += (sender, args) => namePanel.Invalidate();
            name.TextChanged += (sender, args) => UpdateCreateButton();
        }

        internal AnnotationSetKind? AnnotationSetType => selectedType;
        internal string AnnotationSetName => name.Text;

        protected override void OnLoad(EventArgs args)
        {
            contentPanel.AutoScrollMinSize = new Size(0, ScaleLogical(270));
            Rectangle area = Screen.FromControl(Owner ?? this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
            base.OnLoad(args);
        }

        private void ConfigureCard(AnnotationTypeCard card, AnnotationSetKind type, UiGlyph glyph, string title, string label, string description)
        {
            card.ApplyAppearance(theme, glyph, title, label, description);
            card.Click += (sender, args) => SelectType(type);
        }

        private void ConfigureButton(ThemeButton button, UiGlyph glyph, string label)
        {
            button.Glyph = glyph;
            button.Text = label;
            button.CenterContent = true;
            button.ApplyTheme(theme);
        }

        private void SelectType(AnnotationSetKind type)
        {
            selectedType = type;
            claCard.SetSelected(type == AnnotationSetKind.Cla);
            obdCard.SetSelected(type == AnnotationSetKind.Obd);
            segCard.SetSelected(type == AnnotationSetKind.Seg);
            UpdateCreateButton();
        }

        private void UpdateCreateButton()
        {
            createButton.Enabled = selectedType.HasValue && !string.IsNullOrWhiteSpace(name.Text);
        }

        private int ScaleLogical(int value) => value * DeviceDpi / 96;

        private void DrawHeader(object sender, PaintEventArgs args)
        {
            int iconSize = ScaleLogical(24);
            UiGlyphs.Draw(args.Graphics, UiGlyph.Brand, new Rectangle(ScaleLogical(14), (headerPanel.Height - iconSize) / 2, iconSize, iconSize), theme.Focus);
            TextRenderer.DrawText(args.Graphics, Text, Font, new Rectangle(ScaleLogical(48), 0, headerPanel.Width - ScaleLogical(100), headerPanel.Height),
                theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            DrawDivider(args.Graphics, headerPanel.Width, headerPanel.Height - 1);
        }

        private void DrawNameFrame(object sender, PaintEventArgs args)
        {
            var bounds = new Rectangle(1, 1, namePanel.Width - 3, namePanel.Height - 3);
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var frame = UiTheme.RoundedFrame(bounds, ScaleLogical(5)))
            using (var edge = new Pen(name.Focused ? theme.Focus : theme.Muted))
                args.Graphics.DrawPath(edge, frame);
        }

        private void DrawDivider(Graphics graphics, int width, int y)
        {
            using (var border = new Pen(theme.Border))
                graphics.DrawLine(border, 0, y, width, y);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) dialogFont.Dispose();
        }
    }

    internal sealed class AnnotationTypeCard : Button
    {
        private UiTheme theme;
        private bool selected;
        private string title;
        private string label;
        private string description;

        internal UiGlyph Glyph { get; private set; }

        public AnnotationTypeCard()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }

        internal void ApplyAppearance(UiTheme value, UiGlyph glyph, string title, string label, string description)
        {
            theme = value;
            Glyph = glyph;
            this.title = title;
            this.label = label;
            this.description = description;
            Text = title + "\r\n" + label + "\r\n" + description;
            AccessibleName = title + " " + label;
            AccessibleDescription = description;
        }

        internal void SetSelected(bool value)
        {
            selected = value;
            Invalidate();
        }

        private int ScaleLogical(int value) => value * DeviceDpi / 96;

        protected override void OnPaint(PaintEventArgs args)
        {
            if (theme == null)
            {
                base.OnPaint(args);
                return;
            }
            Graphics graphics = args.Graphics;
            UiTheme.Fill(graphics, theme.Background, ClientRectangle);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var outline = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = UiTheme.RoundedFrame(outline, ScaleLogical(7)))
            using (var background = new SolidBrush(selected ? theme.Hover : theme.Input))
            using (var border = new Pen(selected || (Focused && ShowFocusCues) ? theme.Focus : theme.Muted, ScaleLogical(selected ? 2 : 1)))
            {
                graphics.FillPath(background, path);
                graphics.DrawPath(border, path);
            }

            int split = ScaleLogical(75);
            int glyphSize = ScaleLogical(52);
            UiGlyphs.Draw(graphics, Glyph, new Rectangle(ScaleLogical(16), (Height - glyphSize) / 2, glyphSize, glyphSize), theme.Text);
            using (var divider = new Pen(theme.Border))
                graphics.DrawLine(divider, split, ScaleLogical(20), split, Height - ScaleLogical(20));
            int left = split + ScaleLogical(14);
            int width = Math.Max(0, Width - left - ScaleLogical(8));
            using (var titleFont = new Font(Font.FontFamily, Font.Size + 2F, FontStyle.Bold))
            using (var descriptionFont = new Font(Font.FontFamily, Font.Size * 0.73F))
            {
                const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
                TextRenderer.DrawText(graphics, title, titleFont, new Rectangle(left, ScaleLogical(14), width, ScaleLogical(24)), theme.Text, flags);
                TextRenderer.DrawText(graphics, label, Font, new Rectangle(left, ScaleLogical(43), width, ScaleLogical(24)), theme.Text, flags);
                TextRenderer.DrawText(graphics, description, descriptionFont, new Rectangle(left, ScaleLogical(71), width, ScaleLogical(22)), theme.Text, flags);
            }
            if (selected)
            {
                int size = ScaleLogical(22);
                var mark = new Rectangle(Width - size - ScaleLogical(9), ScaleLogical(8), size, size);
                Color color = theme == UiTheme.GraphiteBlue ? Color.FromArgb(156, 233, 199) : theme.Focus;
                using (var circle = new Pen(color, ScaleLogical(2))) graphics.DrawEllipse(circle, mark);
                mark.Inflate(-ScaleLogical(4), -ScaleLogical(4));
                UiGlyphs.Draw(graphics, UiGlyph.Check, mark, color);
            }
        }
    }
}
