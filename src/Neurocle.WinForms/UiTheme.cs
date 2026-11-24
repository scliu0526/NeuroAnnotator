using System.Drawing;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    // 色彩由風格提供，控制項的圖示、字型和版面使用共用尺寸。
    internal sealed class UiTheme
    {
        internal static readonly UiTheme GraphiteBlue = new UiTheme("graphiteBlue", "石墨藍",
            "#162331", "#213244", "#19293a", "#edf5ff", "#a9bccf", "#4e6a85",
            "#2867a6", "#ffffff", "#354f69", "#244766", "#80c4ff", "#293747", "#a3afbb", "#ff7b83");
        internal static readonly UiTheme MistWhiteBlue = new UiTheme("mistWhiteBlue", "霧白藍",
            "#eaf1fa", "#f8fbff", "#ffffff", "#172b42", "#4f647b", "#8ba4c1",
            "#1d61bf", "#ffffff", "#d7e8ff", "#bdd7fa", "#1a62cf", "#e4eaf1", "#596877", "#a22a35");
        internal static readonly UiTheme HighContrast = new UiTheme("highContrast", "高對比黑黃",
            "#101010", "#191919", "#111111", "#fff4bf", "#e0d39a", "#dbbf3a",
            "#f8dd49", "#141414", "#352d13", "#574713", "#ffe15b", "#303030", "#b2b2b2", "#ff8a91");

        internal static readonly UiTheme[] Choices = { GraphiteBlue, MistWhiteBlue, HighContrast };

        private UiTheme(string key, string name, string background, string panel, string input, string text, string muted, string border,
            string accent, string accentText, string hover, string pressed, string focus, string disabled, string disabledText, string danger)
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

        internal void ColorSurface(Control control, Color background)
        {
            control.BackColor = background;
            control.ForeColor = Text;
        }

        internal static void Fill(Graphics graphics, Color color, Rectangle bounds)
        {
            using (var brush = new SolidBrush(color)) graphics.FillRectangle(brush, bounds);
        }
    }
}
