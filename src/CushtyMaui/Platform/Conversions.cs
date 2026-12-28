using CushtyUI;
using CushtyUI.Imaging;
using CushtyUI.Text;

namespace CushtyMaui.Platform;

/// <summary>MAUI values as CushtyUI's.</summary>
public static class Conversions
{
    /// <summary>A MAUI colour as CushtyUI's.</summary>
    public static ColorF ToCushty(this Color color) => new(color.Red, color.Green, color.Blue, color.Alpha);

    /// <summary>A MAUI colour as CushtyUI's, null for none.</summary>
    public static ColorF? ToCushtyOrNull(this Color? color) => color?.ToCushty();

    /// <summary>
    /// A paint's one colour: a solid paint's, or a gradient's first, for what can only be drawn in one.
    /// </summary>
    public static ColorF? ToCushtyColor(this Paint? paint) => paint switch
    {
        SolidPaint solid => solid.Color.ToCushtyOrNull(),
        GradientPaint { GradientStops.Length: > 0 } gradient => gradient.GetSortedStops()[0].Color.ToCushtyOrNull(),
        _ => null,
    };

    /// <summary>Fills an element with a paint. CushtyUI's gradients have two stops: the first and last are used.</summary>
    public static void Paint(this CushtyContainer element, Paint? paint)
    {
        switch (paint)
        {
            case GradientPaint { GradientStops.Length: > 1 } gradient:
                PaintGradientStop[] stops = gradient.GetSortedStops();
                ColorF from = stops[0].Color.ToCushty();
                ColorF to = stops[^1].Color.ToCushty();
                if (gradient is LinearGradientPaint linear)
                {
                    double dx = linear.EndPoint.X - linear.StartPoint.X;
                    double dy = linear.EndPoint.Y - linear.StartPoint.Y;
                    double degrees = Math.Atan2(dx, -dy) * 180 / Math.PI; // CSS's angle: 0 is up, 90 to the right
                    element.Gradient(GradientFill.Linear(from, to, (float)degrees));
                }
                else
                {
                    element.Gradient(GradientFill.Radial(from, to, RadialExtent.Edges));
                }

                break;
            default:
                element.Fill(paint.ToCushtyColor());
                break;
        }
    }

    /// <summary>A text alignment as CushtyUI's.</summary>
    public static TextAlign ToCushty(this TextAlignment alignment) => alignment switch
    {
        TextAlignment.Center => TextAlign.Center,
        TextAlignment.End => TextAlign.End,
        _ => TextAlign.Start,
    };

    /// <summary>A text alignment as where a child goes along an axis.</summary>
    public static Justify ToJustify(this TextAlignment alignment) => alignment switch
    {
        TextAlignment.Center => Justify.Center,
        TextAlignment.End => Justify.End,
        _ => Justify.Start,
    };

    /// <summary>How an image fills its room, as CushtyUI's.</summary>
    public static ImageFit ToCushty(this Aspect aspect) => aspect switch
    {
        Aspect.AspectFill => ImageFit.Cover,
        Aspect.Fill => ImageFit.Fill,
        Aspect.Center => ImageFit.None,
        _ => ImageFit.Contain,
    };

    /// <summary>A path in a box of this size, null for one with nothing to draw.</summary>
    public static VectorPath? ToCushty(this PathF path, float width, float height, PathStroke stroke = default)
    {
        if (path.OperationCount == 0 || width <= 0 || height <= 0)
        {
            return null;
        }

        // PathF's arcs are parts of an ellipse in a box, which has no counterpart here: such a path is drawn in short lines.
        PathF source = path.SegmentTypes.Contains(PathOperation.Arc) ? path.GetFlattenedPath(0.05f, true) : path;
        CushtyUI.Imaging.PathBuilder builder = new();
        int index = 0;
        foreach (PathOperation operation in source.SegmentTypes)
        {
            switch (operation)
            {
                case PathOperation.Move:
                    builder.MoveTo(source[index].X, source[index].Y);
                    index++;
                    break;
                case PathOperation.Line:
                    builder.LineTo(source[index].X, source[index].Y);
                    index++;
                    break;
                case PathOperation.Quad:
                    builder.QuadTo(source[index].X, source[index].Y, source[index + 1].X, source[index + 1].Y);
                    index += 2;
                    break;
                case PathOperation.Cubic:
                    builder.CubicTo(source[index].X, source[index].Y, source[index + 1].X, source[index + 1].Y,
                        source[index + 2].X, source[index + 2].Y);
                    index += 3;
                    break;
                case PathOperation.Close:
                    builder.Close();
                    break;
            }
        }

        return builder.Build(new CushtyUI.RectF(0, 0, width, height), FillRule.NonZero, stroke);
    }
}
