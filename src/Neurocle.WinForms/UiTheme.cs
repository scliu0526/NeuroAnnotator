using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    // 色彩由風格提供，控制項的圖示、字型和版面使用共用尺寸。
    internal sealed class UiTheme
    {
        internal static readonly UiTheme GraphiteBlue = new UiTheme("graphiteBlue", "石墨藍",
            "#081828", "#112234", "#081929", "#F1F5FA", "#B0C2D2", "#304352",
            "#0E5CAA", "#FFFFFF", "#17344F", "#1B466B", "#1499ED", "#112234", "#8294A6", "#F85E64",
            "#081525", "#1C3049", "#0E5CAA", "#FFFFFF", "#1A3F6C", "#0E5CAA");
        internal static readonly UiTheme MistWhiteBlue = new UiTheme("mistWhiteBlue", "霧白藍",
            "#EAEFF5", "#F2F5FC", "#FEFEFE", "#111921", "#4F647B", "#B4C3D4",
            "#004CEA", "#FFFFFF", "#D7E8FF", "#BDD7FA", "#1A62CF", "#F5F7F9", "#667586", "#C72C36",
            "#27282C", "#EBF0F6", "#DDEFFF", "#111921", "#D7E8FC", "#D7E8FF");
        internal static readonly UiTheme HighContrast = new UiTheme("highContrast", "高對比黑黃",
            "#0D0D0D", "#101010", "#0F0F0F", "#F5F5F5", "#BDBDBD", "#808080",
            "#FFFB43", "#111111", "#22220D", "#373717", "#FFFB43", "#101010", "#9A9A9A", "#F44B53",
            "#0D0D0D", "#2E2E2E", "#19190D", "#FFFB43", "#181A19", "#0F0F0F");

        internal static readonly UiTheme[] Choices = { GraphiteBlue, MistWhiteBlue, HighContrast };

        private UiTheme(string key, string name, string background, string panel, string input, string text, string muted, string border,
            string accent, string accentText, string hover, string pressed, string focus, string disabled, string disabledText, string danger,
            string canvas, string listHeader, string selection, string selectionText, string classSelection, string annotationToolSelection)
        {
            Key = key;
            Name = name;
            Background = ColorTranslator.FromHtml(background);
            Panel = ColorTranslator.FromHtml(panel);
            Input = ColorTranslator.FromHtml(input);
            Text = ColorTranslator.FromHtml(text);
            Muted = ColorTranslator.FromHtml(muted);
            Border = ColorTranslator.FromHtml(border);
            Accent = ColorTranslator.FromHtml(accent);
            AccentText = ColorTranslator.FromHtml(accentText);
            Hover = ColorTranslator.FromHtml(hover);
            Pressed = ColorTranslator.FromHtml(pressed);
            Focus = ColorTranslator.FromHtml(focus);
            Disabled = ColorTranslator.FromHtml(disabled);
            DisabledText = ColorTranslator.FromHtml(disabledText);
            Danger = ColorTranslator.FromHtml(danger);
            Canvas = ColorTranslator.FromHtml(canvas);
            ListHeader = ColorTranslator.FromHtml(listHeader);
            Selection = ColorTranslator.FromHtml(selection);
            SelectionText = ColorTranslator.FromHtml(selectionText);
            ClassSelection = ColorTranslator.FromHtml(classSelection);
            AnnotationToolSelection = ColorTranslator.FromHtml(annotationToolSelection);
        }

        internal string Key { get; }
        internal string Name { get; }
        internal Color Background { get; }
        internal Color Panel { get; }
        internal Color Input { get; }
        internal Color Text { get; }
        internal Color Muted { get; }
        internal Color Border { get; }
        internal Color Accent { get; }
        internal Color AccentText { get; }
        internal Color Hover { get; }
        internal Color Pressed { get; }
        internal Color Focus { get; }
        internal Color Disabled { get; }
        internal Color DisabledText { get; }
        internal Color Danger { get; }
        internal Color Canvas { get; }
        internal Color ListHeader { get; }
        internal Color Selection { get; }
        internal Color SelectionText { get; }
        internal Color ClassSelection { get; }
        internal Color AnnotationToolSelection { get; }

        internal void ColorSurface(Control control, Color background)
        {
            control.BackColor = background;
            control.ForeColor = Text;
        }

        internal static void Fill(Graphics graphics, Color color, Rectangle bounds)
        {
            using (var brush = new SolidBrush(color)) graphics.FillRectangle(brush, bounds);
        }

        internal static GraphicsPath RoundedFrame(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 2) path.AddRectangle(bounds);
            else
            {
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            }
            path.CloseFigure();
            return path;
        }
    }
}
