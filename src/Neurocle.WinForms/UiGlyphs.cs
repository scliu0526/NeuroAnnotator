using System.Drawing;
using System.Drawing.Drawing2D;

namespace Neurocle.WinForms
{
    internal enum UiGlyph
    {
        None, Settings, Images, Annotation, Dataset, Export, ImportImages, ImportFolder, Delete, DeleteAll, Fit, Check,
        Add, Edit, ImportFile, Eye, EyeOff
    }

    internal static class UiGlyphs
    {
        internal static void Draw(Graphics graphics, UiGlyph glyph, Rectangle bounds, Color color)
        {
            if (glyph == UiGlyph.None || bounds.Width <= 0 || bounds.Height <= 0) return;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(bounds.X, bounds.Y);
                graphics.ScaleTransform(bounds.Width / 24f, bounds.Height / 24f);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(color, 1.7f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    switch (glyph)
                    {
                        case UiGlyph.Settings:
                            graphics.DrawPolygon(pen, new[] { P(9, 2), P(15, 2), P(16, 5), P(19, 5), P(22, 10), P(20, 12), P(22, 14), P(19, 19), P(16, 19), P(15, 22), P(9, 22), P(8, 19), P(5, 19), P(2, 14), P(4, 12), P(2, 10), P(5, 5), P(8, 5) });
                            graphics.DrawEllipse(pen, 9, 9, 6, 6);
                            break;
                        case UiGlyph.Images:
                        case UiGlyph.ImportImages:
                            graphics.DrawRectangle(pen, 2, 4, 20, 16);
                            graphics.DrawEllipse(pen, 6, 7, 3, 3);
                            graphics.DrawLines(pen, new[] { P(2, 17), P(8, 12), P(12, 15), P(17, 10), P(22, 15) });
                            if (glyph == UiGlyph.ImportImages)
                            {
                                graphics.DrawLine(pen, 19, 2, 19, 6);
                                graphics.DrawLine(pen, 17, 4, 21, 4);
                            }
                            break;
                        case UiGlyph.Annotation:
                            graphics.DrawPolygon(pen, new[] { P(3, 16), P(16, 3), P(21, 8), P(8, 21), P(3, 21) });
                            graphics.DrawLine(pen, 13, 6, 18, 11);
                            break;
                        case UiGlyph.Dataset:
                            graphics.DrawPolygon(pen, new[] { P(2, 8), P(12, 3), P(22, 8), P(12, 13) });
                            graphics.DrawLines(pen, new[] { P(2, 12), P(12, 17), P(22, 12) });
                            graphics.DrawLines(pen, new[] { P(2, 16), P(12, 21), P(22, 16) });
                            break;
                        case UiGlyph.Export:
                            graphics.DrawLines(pen, new[] { P(11, 4), P(3, 4), P(3, 21), P(20, 21), P(20, 13) });
                            graphics.DrawLines(pen, new[] { P(14, 3), P(21, 3), P(21, 10) });
                            graphics.DrawLine(pen, 10, 14, 21, 3);
                            break;
                        case UiGlyph.ImportFolder:
                            graphics.DrawPolygon(pen, new[] { P(2, 5), P(9, 5), P(12, 8), P(22, 8), P(22, 20), P(2, 20) });
                            graphics.DrawLine(pen, 13, 14, 19, 14);
                            graphics.DrawLine(pen, 16, 11, 16, 17);
                            break;
                        case UiGlyph.Delete:
                        case UiGlyph.DeleteAll:
                            graphics.DrawLines(pen, new[] { P(6, 7), P(7, 21), P(17, 21), P(18, 7) });
                            graphics.DrawLines(pen, new[] { P(3, 7), P(21, 7) });
                            graphics.DrawLines(pen, new[] { P(9, 6), P(9, 3), P(15, 3), P(15, 6) });
                            graphics.DrawLine(pen, 10, 10, 10, 18);
                            graphics.DrawLine(pen, 14, 10, 14, 18);
                            if (glyph == UiGlyph.DeleteAll) graphics.DrawLines(pen, new[] { P(21, 10), P(20, 18), P(19, 19) });
                            break;
                        case UiGlyph.Fit:
                            graphics.DrawLines(pen, new[] { P(3, 9), P(3, 3), P(9, 3) });
                            graphics.DrawLines(pen, new[] { P(15, 3), P(21, 3), P(21, 9) });
                            graphics.DrawLines(pen, new[] { P(3, 15), P(3, 21), P(9, 21) });
                            graphics.DrawLines(pen, new[] { P(15, 21), P(21, 21), P(21, 15) });
                            break;
                        case UiGlyph.Check:
                            graphics.DrawLines(pen, new[] { P(4, 12), P(9, 17), P(20, 6) });
                            break;
                        case UiGlyph.Add:
                            graphics.DrawLine(pen, 12, 4, 12, 20);
                            graphics.DrawLine(pen, 4, 12, 20, 12);
                            break;
                        case UiGlyph.Edit:
                            graphics.DrawLines(pen, new[] { P(4, 21), P(20, 21) });
                            graphics.DrawPolygon(pen, new[] { P(4, 14), P(16, 2), P(20, 6), P(8, 18), P(4, 18) });
                            break;
                        case UiGlyph.ImportFile:
                            graphics.DrawLines(pen, new[] { P(8, 7), P(8, 3), P(17, 3), P(21, 7), P(21, 21), P(8, 21), P(8, 17) });
                            graphics.DrawLines(pen, new[] { P(17, 3), P(17, 7), P(21, 7) });
                            graphics.DrawLine(pen, 2, 12, 13, 12);
                            graphics.DrawLines(pen, new[] { P(10, 9), P(13, 12), P(10, 15) });
                            break;
                        case UiGlyph.Eye:
                        case UiGlyph.EyeOff:
                            graphics.DrawBezier(pen, P(2, 12), P(8, 3), P(16, 3), P(22, 12));
                            graphics.DrawBezier(pen, P(2, 12), P(8, 21), P(16, 21), P(22, 12));
                            graphics.DrawEllipse(pen, 9, 9, 6, 6);
                            if (glyph == UiGlyph.EyeOff) graphics.DrawLine(pen, 3, 3, 21, 21);
                            break;
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private static Point P(int x, int y) { return new Point(x, y); }
    }
}
