using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public enum BorderScalingStyle
    {
        Repeat,
        Stretch,
    }

    public sealed class Border
    {
        public Texture2D Source { get; }

        public int AddedHeight => PaddingTop + PaddingBottom;
        public int AddedWidth => PaddingLeft + PaddingRight;

        public int PaddingTop { get; }
        public int PaddingLeft { get; }
        public int PaddingBottom { get; }
        public int PaddingRight { get; }

        public Texture2DRegion TopRight { get; } // clockwise. \/
        public Texture2DRegion TopLeft { get; }
        public Texture2DRegion BottomRight { get; }
        public Texture2DRegion BottomLeft { get; }

        public Texture2DRegion Top { get; } // clockwise. \/
        public Texture2DRegion Right { get; }
        public Texture2DRegion Bottom { get; }
        public Texture2DRegion Left { get; }

        public Texture2DRegion Center { get; } // unused.

        public BorderScalingStyle ScalingStyle { get; }

        /// <summary>
        /// Gets the size (in pixels) of each of the nine border regions (corners, edges and center), derived from the source texture dimensions.
        /// </summary>
        public int RegionSize { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Border"/> class using the same border thickness on all sides.
        /// </summary>
        /// <param name="source">The <see cref="Texture2D"/> containing the graphics for the border. Its dimensions must be square and divisible by 3.</param>
        /// <param name="borderThickness">The thickness to apply to all four sides of the border. Border thickness is the difference between the outer edge of the border texture and the inside.</param>
        /// <param name="scalingStyle">The scaling style to use when rendering the border.</param>
        public Border(Texture2D source, int borderThickness, BorderScalingStyle scalingStyle = BorderScalingStyle.Stretch)
            : this(source, borderThickness, borderThickness, borderThickness, borderThickness, scalingStyle) { }

        public Border(Texture2D source, int borderThicknessUp, int borderThicknessLeft, int borderThicknessDown, int borderThicknessRight, BorderScalingStyle scalingStyle = BorderScalingStyle.Stretch)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            if (source.Width != source.Height)
                throw new InvalidOperationException($"Cannot create border from non-square texture; '{source.Width}x{source.Height}'.");

            if (source.Width < 3 || source.Width % 3 != 0)
                throw new InvalidOperationException($"Cannot create border from texture with invalid size; '{source.Width}' is not divisible by 3.");

            Source = source;

            RegionSize = source.Width / 3;

            Texture2DAtlas atlas = Texture2DAtlas.Create(source.Name + "_border", source, RegionSize, RegionSize);

            TopLeft = atlas[0];
            Top = atlas[1];
            TopRight = atlas[2];

            Left = atlas[3];
            Center = atlas[4];
            Right = atlas[5];

            BottomLeft = atlas[6];
            Bottom = atlas[7];
            BottomRight = atlas[8];

            PaddingTop = borderThicknessUp;
            PaddingRight = borderThicknessRight;
            PaddingBottom = borderThicknessDown;
            PaddingLeft = borderThicknessLeft;

            ScalingStyle = scalingStyle;
        }

        public Vector2 GetCompensatingOffset()
        {
            return new Vector2(PaddingBottom, PaddingLeft);
        }
    }

    public static class BorderDrawingExtensions
    {
        public static void DrawBorderAround(this DrawingContext drawingContext, Border border, Rectangle innerBounds, Color? color = null)
        {
            if (border.ScalingStyle == BorderScalingStyle.Repeat) throw new NotImplementedException();

            int cornerTopY = innerBounds.Y + innerBounds.Height - border.RegionSize + border.PaddingTop;
            int cornerBottomY = innerBounds.Y - border.PaddingBottom;

            int borderOffsetX = innerBounds.X + border.RegionSize - border.PaddingLeft;
            int borderOffsetY = innerBounds.Y + border.RegionSize - border.PaddingBottom;

            float borderXStretch = (innerBounds.Width - border.RegionSize * 2 + border.PaddingLeft + border.PaddingRight) / (float)border.RegionSize;
            float borderYStretch = (innerBounds.Height - border.RegionSize * 2 + border.PaddingTop + border.PaddingBottom) / (float)border.RegionSize;

            // a negative stretch would flip the edge regions
            if (borderXStretch < 0 || borderYStretch < 0)
                throw new InvalidOperationException(
                    $"Inner bounds '{innerBounds}' are too small to draw the border. " +
                    $"Consider using a texture with smaller regions or reducing the padding.");

            drawingContext.Draw(border.TopLeft,
                new Vector2(innerBounds.X - border.PaddingLeft, cornerTopY));

            drawingContext.Draw(border.TopRight,
                new Vector2(innerBounds.X + innerBounds.Width - border.RegionSize + border.PaddingRight, cornerTopY));

            drawingContext.Draw(border.BottomLeft,
                new Vector2(innerBounds.X - border.PaddingLeft, cornerBottomY));

            drawingContext.Draw(border.BottomRight,
                new Vector2(innerBounds.X + innerBounds.Width - border.RegionSize + border.PaddingRight, cornerBottomY));

            // border drawing ensues

            drawingContext.Draw(border.Top,
                new Vector2(borderOffsetX, cornerTopY), scale: new Vector2(borderXStretch, 1), color: color);

            drawingContext.Draw(border.Bottom,
                new Vector2(borderOffsetX, cornerBottomY), scale: new Vector2(borderXStretch, 1), color: color);

            drawingContext.Draw(border.Left,
                new Vector2(innerBounds.X - border.PaddingLeft, borderOffsetY), scale: new Vector2(1, borderYStretch), color: color);

            drawingContext.Draw(border.Right,
                new Vector2(innerBounds.X + innerBounds.Width - border.RegionSize + border.PaddingRight, borderOffsetY), scale: new Vector2(1, borderYStretch), color: color);
        }

        public static void DrawBorderInside(this DrawingContext drawingContext, Border border, Rectangle outerBounds, Color? color = null)
        {
            Rectangle innerBounds = new Rectangle(
                outerBounds.X + border.PaddingLeft,
                outerBounds.Y + border.PaddingBottom,
                outerBounds.Width - border.PaddingLeft - border.PaddingRight,
                outerBounds.Height - border.PaddingBottom - border.PaddingTop
            );

            if (innerBounds.Width <= 0 || innerBounds.Height <= 0)
                throw new InvalidOperationException("Border padding exceeds the outer bounds size.");

            drawingContext.DrawBorderAround(border, innerBounds, color);
        }
    }
}