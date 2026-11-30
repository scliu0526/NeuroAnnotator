using System.Drawing;
using System.Drawing.Drawing2D;

namespace Neurocle.WinForms
{
    internal enum UiGlyph
    {
        None, Settings, Images, Annotation, Dataset, Export, ImportImages, ImportFolder, Delete, DeleteAll, Fit, Check,
        Add, Subtract, Edit, ImportFile, Eye, EyeOff, Brand, Search, Unassigned, Blocked, Flag, Shuffle, Zip, Json, Close,
        ChevronUp, ChevronDown, Copy, Folder, ClearRetest, ClearAnnotation, Classification, Detection, Segmentation, Color, ChevronRight,
        Relink, Backup, Restore, NewProject, SaveProject, SaveProjectAs, WorkQueue, MissingImages, Document, Keyboard,
        Pointer, RectangleTool, EllipseTool, PolygonTool, BrushTool, LineTool, EraserTool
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
                        case UiGlyph.Pointer:
                            using (var fill = new SolidBrush(color))
                                graphics.FillPolygon(fill, new[] { P(6, 3), P(18, 13), P(13, 14), P(15, 20), P(12, 21), P(9, 15), P(6, 18) });
                            break;
                        case UiGlyph.RectangleTool:
                            graphics.DrawRectangle(pen, 2.5f, 4.5f, 19f, 15f);
                            break;
                        case UiGlyph.EllipseTool:
                            graphics.DrawEllipse(pen, 2.25f, 3.5f, 19.5f, 17f);
                            break;
                        case UiGlyph.PolygonTool:
                            Point[] vertices = { P(12, 3), P(21, 9), P(18, 20), P(6, 20), P(3, 9) };
                            graphics.DrawPolygon(pen, vertices);
                            using (var fill = new SolidBrush(color))
                                foreach (Point vertex in vertices)
                                    graphics.FillEllipse(fill, vertex.X - 1.65f, vertex.Y - 1.65f, 3.3f, 3.3f);
                            break;
                        case UiGlyph.BrushTool:
                            graphics.DrawBezier(pen, P(9, 13), P(11, 8), P(19, 2), P(21, 3));
                            graphics.DrawBezier(pen, P(21, 3), P(23, 5), P(17, 12), P(12, 15));
                            graphics.DrawBezier(pen, P(12, 15), P(10, 13), P(7, 12), P(6, 17));
                            graphics.DrawBezier(pen, P(6, 17), P(6, 19), P(3, 21), P(2, 21));
                            graphics.DrawBezier(pen, P(2, 21), P(8, 23), P(11, 19), P(12, 15));
                            break;
                        case UiGlyph.LineTool:
                            graphics.DrawLine(pen, 3, 21, 21, 3);
                            break;
                        case UiGlyph.EraserTool:
                            graphics.DrawPolygon(pen, new[] { P(2, 15), P(15, 2), P(22, 9), P(9, 22) });
                            graphics.DrawLine(pen, 7, 10, 14, 17);
                            break;
                        case UiGlyph.NewProject:
                            graphics.DrawLines(pen, new[] { P(12, 22), P(3, 22), P(3, 2), P(13, 2), P(19, 8), P(19, 11) });
                            graphics.DrawLines(pen, new[] { P(13, 2), P(13, 8), P(19, 8) });
                            graphics.DrawLine(pen, 13, 17, 23, 17);
                            graphics.DrawLine(pen, 18, 12, 18, 22);
                            break;
                        case UiGlyph.SaveProject:
                            graphics.DrawPolygon(pen, new[] { P(2, 2), P(18, 2), P(22, 6), P(22, 22), P(2, 22) });
                            graphics.DrawLines(pen, new[] { P(6, 2), P(6, 9), P(16, 9), P(16, 2) });
                            graphics.DrawLines(pen, new[] { P(6, 22), P(6, 14), P(18, 14), P(18, 22) });
                            break;
                        case UiGlyph.SaveProjectAs:
                            graphics.DrawLines(pen, new[] { P(12, 22), P(3, 22), P(3, 2), P(13, 2), P(19, 8), P(19, 10) });
                            graphics.DrawLines(pen, new[] { P(13, 2), P(13, 8), P(19, 8) });
                            graphics.DrawPolygon(pen, new[] { P(12, 20), P(20, 12), P(23, 15), P(15, 23), P(12, 23) });
                            break;
                        case UiGlyph.WorkQueue:
                            graphics.DrawLine(pen, 2, 3, 20, 3);
                            graphics.DrawLine(pen, 2, 8, 14, 8);
                            graphics.DrawLine(pen, 2, 13, 10, 13);
                            graphics.DrawLine(pen, 2, 18, 8, 18);
                            graphics.DrawEllipse(pen, 11, 11, 11, 11);
                            graphics.DrawLines(pen, new[] { P(17, 13), P(17, 17), P(20, 18) });
                            break;
                        case UiGlyph.MissingImages:
                            graphics.DrawLines(pen, new[] { P(13, 20), P(2, 20), P(2, 4), P(22, 4), P(22, 12) });
                            graphics.DrawEllipse(pen, 6, 7, 3, 3);
                            graphics.DrawLines(pen, new[] { P(3, 18), P(11, 12), P(15, 16) });
                            graphics.DrawLine(pen, 17, 15, 23, 21);
                            graphics.DrawLine(pen, 23, 15, 17, 21);
                            break;
                        case UiGlyph.Document:
                            graphics.DrawPolygon(pen, new[] { P(4, 2), P(14, 2), P(20, 8), P(20, 22), P(4, 22) });
                            graphics.DrawLines(pen, new[] { P(14, 2), P(14, 8), P(20, 8) });
                            graphics.DrawLine(pen, 8, 12, 16, 12);
                            graphics.DrawLine(pen, 8, 16, 16, 16);
                            break;
                        case UiGlyph.Keyboard:
                            using (GraphicsPath keyboard = UiTheme.RoundedFrame(new Rectangle(2, 5, 20, 14), 3))
                                graphics.DrawPath(pen, keyboard);
                            foreach (int x in new[] { 6, 10, 14, 18 })
                            {
                                graphics.DrawLine(pen, x, 9, x + 1, 9);
                                graphics.DrawLine(pen, x, 12, x + 1, 12);
                            }
                            graphics.DrawLine(pen, 9, 15, 16, 15);
                            break;
                        case UiGlyph.Relink:
                            graphics.DrawArc(pen, 2, 10, 11, 11, 27, 266);
                            graphics.DrawArc(pen, 10, 2, 11, 11, 207, 266);
                            graphics.DrawLine(pen, 8, 16, 16, 8);
                            break;
                        case UiGlyph.Backup:
                            graphics.DrawEllipse(pen, 4, 2, 16, 6);
                            graphics.DrawLine(pen, 4, 5, 4, 19);
                            graphics.DrawLine(pen, 20, 5, 20, 19);
                            graphics.DrawArc(pen, 4, 9, 16, 5, 0, 180);
                            graphics.DrawArc(pen, 4, 14, 16, 5, 0, 180);
                            graphics.DrawArc(pen, 4, 16, 16, 6, 0, 180);
                            break;
                        case UiGlyph.Restore:
                            graphics.DrawArc(pen, 3, 3, 18, 18, 188, 309);
                            graphics.DrawLines(pen, new[] { P(2, 7), P(3, 13), P(8, 10) });
                            graphics.DrawLines(pen, new[] { P(12, 6), P(12, 12), P(16, 15) });
                            break;
                        case UiGlyph.ChevronRight:
                            graphics.DrawLines(pen, new[] { P(9, 5), P(16, 12), P(9, 19) });
                            break;
                        case UiGlyph.Classification:
                            pen.Width = 1.25f;
                            graphics.DrawPolygon(pen, new[] { P(2, 14), P(13, 3), P(21, 3), P(21, 12), P(10, 23) });
                            graphics.DrawEllipse(pen, 15, 6, 3, 3);
                            break;
                        case UiGlyph.Detection:
                            pen.Width = 1.25f;
                            graphics.DrawLine(pen, 7, 5, 17, 5);
                            graphics.DrawLine(pen, 7, 19, 17, 19);
                            graphics.DrawLine(pen, 5, 7, 5, 17);
                            graphics.DrawLine(pen, 19, 7, 19, 17);
                            foreach (Point point in new[] { P(5, 5), P(19, 5), P(19, 19), P(5, 19) })
                                graphics.DrawRectangle(pen, point.X - 2, point.Y - 2, 4, 4);
                            break;
                        case UiGlyph.Segmentation:
                            pen.Width = 1.25f;
                            Point[] points = { P(2, 14), P(10, 4), P(20, 5), P(20, 16), P(13, 18), P(7, 22) };
                            for (int i = 0; i < points.Length; i++)
                            {
                                Point p1 = points[i];
                                Point p2 = points[(i + 1) % points.Length];
                                double length = System.Math.Sqrt((p2.X - p1.X) * (p2.X - p1.X) + (p2.Y - p1.Y) * (p2.Y - p1.Y));
                                float dx = (float)((p2.X - p1.X) * 1.6 / length);
                                float dy = (float)((p2.Y - p1.Y) * 1.6 / length);
                                graphics.DrawLine(pen, p1.X + dx, p1.Y + dy, p2.X - dx, p2.Y - dy);
                                graphics.DrawEllipse(pen, p1.X - 1.6F, p1.Y - 1.6F, 3.2F, 3.2F);
                            }
                            break;
                        case UiGlyph.Color:
                            graphics.DrawEllipse(pen, 3, 3, 18, 18);
                            graphics.DrawLines(pen, new[] { P(5, 17), P(14, 8), P(18, 12) });
                            graphics.DrawEllipse(pen, 7, 6, 3, 3);
                            break;
                        case UiGlyph.Settings:
                            graphics.DrawPolygon(pen, new[] { P(9, 2), P(15, 2), P(16, 5), P(19, 5), P(22, 10), P(20, 12), P(22, 14), P(19, 19), P(16, 19), P(15, 22), P(9, 22), P(8, 19), P(5, 19), P(2, 14), P(4, 12), P(2, 10), P(5, 5), P(8, 5) });
                            graphics.DrawEllipse(pen, 9, 9, 6, 6);
                            break;
                        case UiGlyph.Brand:
                            graphics.DrawPolygon(pen, new[] { P(12, 1), P(22, 7), P(22, 17), P(12, 23), P(2, 17), P(2, 7) });
                            graphics.DrawLines(pen, new[] { P(7, 7), P(12, 4), P(18, 8), P(18, 15), P(14, 18), P(14, 11), P(7, 7) });
                            graphics.DrawLines(pen, new[] { P(5, 11), P(10, 14), P(10, 20) });
                            break;
                        case UiGlyph.Search:
                            graphics.DrawEllipse(pen, 3, 3, 12, 12);
                            graphics.DrawLine(pen, 13, 13, 21, 21);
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
                        case UiGlyph.ClearAnnotation:
                        case UiGlyph.Annotation:
                            graphics.DrawPolygon(pen, new[] { P(3, 16), P(16, 3), P(21, 8), P(8, 21), P(3, 21) });
                            graphics.DrawLine(pen, 13, 6, 18, 11);
                            if (glyph == UiGlyph.ClearAnnotation)
                            {
                                graphics.DrawEllipse(pen, 15, 15, 8, 8);
                                graphics.DrawLine(pen, 17.5F, 17.5F, 20.5F, 20.5F);
                                graphics.DrawLine(pen, 20.5F, 17.5F, 17.5F, 20.5F);
                            }
                            break;
                        case UiGlyph.Dataset:
                        case UiGlyph.Unassigned:
                            graphics.DrawPolygon(pen, new[] { P(2, 8), P(12, 3), P(22, 8), P(12, 13) });
                            graphics.DrawLines(pen, new[] { P(2, 12), P(12, 17), P(22, 12) });
                            graphics.DrawLines(pen, new[] { P(2, 16), P(12, 21), P(22, 16) });
                            if (glyph == UiGlyph.Unassigned)
                            {
                                graphics.DrawEllipse(pen, 15, 15, 7, 7);
                                graphics.DrawLine(pen, 17, 18.5F, 20, 18.5F);
                            }
                            break;
                        case UiGlyph.Blocked:
                            graphics.DrawEllipse(pen, 3, 3, 18, 18);
                            graphics.DrawLine(pen, 6, 6, 18, 18);
                            break;
                        case UiGlyph.ClearRetest:
                        case UiGlyph.Flag:
                            graphics.DrawLine(pen, 4, 3, 4, 22);
                            graphics.DrawLines(pen, new[] { P(4, 4), P(9, 3), P(16, 6), P(21, 5), P(19, 12), P(14, 13), P(8, 10), P(4, 11) });
                            if (glyph == UiGlyph.ClearRetest)
                            {
                                graphics.DrawEllipse(pen, 14, 14, 9, 9);
                                graphics.DrawLine(pen, 16.5F, 18.5F, 20.5F, 18.5F);
                            }
                            break;
                        case UiGlyph.Shuffle:
                            graphics.DrawLines(pen, new[] { P(2, 6), P(7, 6), P(16, 18), P(21, 18) });
                            graphics.DrawLines(pen, new[] { P(2, 18), P(7, 18), P(16, 6), P(21, 6) });
                            graphics.DrawLines(pen, new[] { P(18, 3), P(21, 6), P(18, 9) });
                            graphics.DrawLines(pen, new[] { P(18, 15), P(21, 18), P(18, 21) });
                            break;
                        case UiGlyph.Export:
                            graphics.DrawLines(pen, new[] { P(11, 4), P(3, 4), P(3, 21), P(20, 21), P(20, 13) });
                            graphics.DrawLines(pen, new[] { P(14, 3), P(21, 3), P(21, 10) });
                            graphics.DrawLine(pen, 10, 14, 21, 3);
                            break;
                        case UiGlyph.Folder:
                        case UiGlyph.ImportFolder:
                            graphics.DrawPolygon(pen, new[] { P(2, 5), P(9, 5), P(12, 8), P(22, 8), P(22, 20), P(2, 20) });
                            if (glyph == UiGlyph.ImportFolder)
                            {
                                graphics.DrawLine(pen, 13, 14, 19, 14);
                                graphics.DrawLine(pen, 16, 11, 16, 17);
                            }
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
                        case UiGlyph.Close:
                            graphics.DrawLine(pen, 4, 4, 20, 20);
                            graphics.DrawLine(pen, 4, 20, 20, 4);
                            break;
                        case UiGlyph.ChevronUp:
                            graphics.DrawLines(pen, new[] { new PointF(5, 15), new PointF(12, 8), new PointF(19, 15) });
                            break;
                        case UiGlyph.ChevronDown:
                            graphics.DrawLines(pen, new[] { new PointF(5, 9), new PointF(12, 16), new PointF(19, 9) });
                            break;
                        case UiGlyph.Copy:
                            graphics.DrawRectangle(pen, 8, 4, 11, 14);
                            graphics.DrawLines(pen, new[] { new PointF(5, 7), new PointF(4, 7), new PointF(4, 21), new PointF(15, 21), new PointF(15, 20) });
                            break;
                        case UiGlyph.Add:
                        case UiGlyph.Subtract:
                            if (glyph == UiGlyph.Add) graphics.DrawLine(pen, 12, 4, 12, 20);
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
                        case UiGlyph.Zip:
                        case UiGlyph.Json:
                            graphics.DrawPolygon(pen, new[] { P(5, 2), P(15, 2), P(20, 7), P(20, 22), P(5, 22) });
                            graphics.DrawLines(pen, new[] { P(15, 2), P(15, 7), P(20, 7) });
                            if (glyph == UiGlyph.Zip)
                            {
                                graphics.DrawLines(pen, new[] { P(10, 3), P(12, 5), P(10, 7), P(12, 9), P(10, 11), P(12, 13), P(10, 15) });
                                graphics.DrawEllipse(pen, 9, 16, 4, 3);
                            }
                            else
                            {
                                graphics.DrawLines(pen, new[] { P(10, 10), P(8, 12), P(9, 14), P(8, 16), P(10, 18) });
                                graphics.DrawLines(pen, new[] { P(15, 10), P(17, 12), P(16, 14), P(17, 16), P(15, 18) });
                            }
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
