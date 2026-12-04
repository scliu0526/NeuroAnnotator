using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Neurocle.WinForms
{
    /// <summary>
    /// 以圓角色塊與右側名稱呈現標註類別的可點擊按鈕。
    /// </summary>
    internal sealed class ClassLabelButton : Button
    {
        public Color ClassColor { get; set; }
        public bool IsActive { get; set; }
        internal UiTheme Theme { get; set; }

        /// <summary>
        /// 繪製類別按鈕背景、類別色塊、名稱及目前選取狀態。
        /// </summary>
        /// <param name="args">提供繪製表面與裁切資訊的事件資料。</param>
        protected override void OnPaint(PaintEventArgs args)
        {
            Graphics graphics = args.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(1, 1, Width - 2, Height - 2);
            Color backgroundColor = Theme?.Input ?? (IsActive ? SystemColors.Control : BackColor);
            Color accentColor = Theme?.Focus ?? SystemColors.Highlight;
            using (var background = new SolidBrush(backgroundColor)) graphics.FillRectangle(background, ClientRectangle);
            if (IsActive)
            {
                using (var frame = UiTheme.RoundedFrame(bounds, 6 * DeviceDpi / 96))
                using (var selection = new SolidBrush(Theme?.ClassSelection ?? Color.FromArgb(48, accentColor)))
                using (var border = new Pen(accentColor, Math.Max(1f, 1.5f * DeviceDpi / 96)))
                {
                    graphics.FillPath(selection, frame);
                    graphics.DrawPath(border, frame);
                }
                if (Theme == null)
                    using (var accent = new SolidBrush(accentColor)) graphics.FillRectangle(accent, 0, 0, 3, Height);
            }
            else using (var divider = new Pen(Theme?.Border ?? SystemColors.ControlDark))
                graphics.DrawLine(divider, bounds.Left, bounds.Bottom, bounds.Right, bounds.Bottom);
            int swatch = 29 * DeviceDpi / 96;
            Rectangle colorBounds = new Rectangle(Theme == null ? 10 : swatch, (Height - swatch) / 2, swatch, swatch);
            using (var path = RoundedRectangle(colorBounds, 6))
            using (var fill = new SolidBrush(ClassColor)) graphics.FillPath(fill, path);
            Color textColor = Theme == null ? ForeColor : Enabled ? Theme.Text : Theme.DisabledText;
            int textStart = colorBounds.Right + 16 * DeviceDpi / 96;
            TextRenderer.DrawText(graphics, Text, Font, new Rectangle(textStart, 0, Math.Max(0, Width - textStart), Height), textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues && Theme != null && bounds.Width > 6 && bounds.Height > 6)
                ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(bounds, -3, -3), Theme.Focus, backgroundColor);
        }

        /// <summary>
        /// 建立指定範圍與圓角半徑的封閉矩形路徑。
        /// </summary>
        /// <param name="bounds">圓角矩形的外框範圍。</param>
        /// <param name="radius">每個角的半徑。</param>
        /// <returns>可供繪圖填色的封閉圖形路徑。</returns>
        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
