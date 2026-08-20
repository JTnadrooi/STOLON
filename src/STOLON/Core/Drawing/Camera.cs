namespace STOLON
{
    public class Camera2D
    {
        private float _zoom;

        public Point Dimensions;
        public Vector2 Position;
        public float MaxZoom;
        public float MinZoom;
        public float Rotation;

        public Vector2 AntiScale => new Vector2(1f / Zoom);

        public Matrix Projection => Matrix.CreateOrthographicOffCenter(0, ScreenSize.X, ScreenSize.Y, 0, -1, 1);

        public Rectangle ScreenRectangle => new Rectangle(0, 0, Dimensions.X, Dimensions.Y);

        public Vector2 ScreenSize => new Vector2(Dimensions.X, Dimensions.Y);

        public float Zoom
        {
            get => _zoom;
            set
            {
                _zoom = value;
                if (_zoom < MinZoom) _zoom = MinZoom;
                if (_zoom > MaxZoom) _zoom = MaxZoom;
            }
        }

        public Vector2 ScreenOffset { get; set; }

        public Matrix DrawTransform =>
            Matrix.CreateTranslation(-Position.X, -Position.Y, 0) *
            Matrix.CreateScale(Zoom) *
            Matrix.CreateRotationZ(Rotation) *
            Matrix.CreateTranslation(ScreenSize.X / 2 + ScreenOffset.X,
                                     ScreenSize.Y / 2 + ScreenOffset.Y, 0);

        public Matrix Transform => Matrix.Invert(DrawTransform);

        public Camera2D(Point? dimensions = null)
        {
            Dimensions = dimensions ?? STOLON.Instance.GetVirtualDimensions();

            MinZoom = 0.1f;
            MaxZoom = 100f;
            Rotation = 0;

            Zoom = 1;
        }

        public Vector2 Project(Vector2 worldPosition)
            => Vector2.Transform(worldPosition, DrawTransform);

        public Vector2 Unproject(Vector2 screenPosition)
            => Vector2.Transform(screenPosition, Transform);

        public Rectangle Project(Rectangle rectangle)
            => TransformRectangle(rectangle, DrawTransform);

        public Rectangle Unproject(Rectangle rectangle)
            => TransformRectangle(rectangle, Transform);

        public Line Project(Line line)
            => TransformLine(line, DrawTransform);

        public Line Unproject(Line line)
            => TransformLine(line, Transform);

        private Rectangle TransformRectangle(Rectangle rect, Matrix matrix)
        {
            Vector2 topLeft = new Vector2(rect.X, rect.Y);
            Vector2 topRight = new Vector2(rect.X + rect.Width, rect.Y);
            Vector2 bottomLeft = new Vector2(rect.X, rect.Y + rect.Height);
            Vector2 bottomRight = new Vector2(rect.X + rect.Width, rect.Y + rect.Height);

            Vector2.Transform(ref topLeft, ref matrix, out Vector2 tl);
            Vector2.Transform(ref topRight, ref matrix, out Vector2 tr);
            Vector2.Transform(ref bottomLeft, ref matrix, out Vector2 bl);
            Vector2.Transform(ref bottomRight, ref matrix, out Vector2 br);

            float minX = Math.Min(Math.Min(tl.X, tr.X), Math.Min(bl.X, br.X));
            float maxX = Math.Max(Math.Max(tl.X, tr.X), Math.Max(bl.X, br.X));
            float minY = Math.Min(Math.Min(tl.Y, tr.Y), Math.Min(bl.Y, br.Y));
            float maxY = Math.Max(Math.Max(tl.Y, tr.Y), Math.Max(bl.Y, br.Y));

            return new Rectangle(
                (int)Math.Round(minX),
                (int)Math.Round(minY),
                (int)Math.Round(maxX - minX),
                (int)Math.Round(maxY - minY)
            );
        }

        private Line TransformLine(Line line, Matrix matrix)
        {
            Vector2 inStart = line.Start;
            Vector2 inEnd = line.End;
            Vector2.Transform(ref inStart, ref matrix, out Vector2 start);
            Vector2.Transform(ref inEnd, ref matrix, out Vector2 end);
            return new Line(start, end);
        }

        public void OnPixel(ref Vector2 worldPosition)
        {
            Vector2 screenPosition = Project(worldPosition);
            NumberHelper.OnPixel(ref screenPosition);
            worldPosition = Unproject(screenPosition);
        }

        public override string ToString() => string.Format("Camera, pos: {0} area: {1}", Position, GetVisibleArea());

        public Rectangle GetVisibleArea()
        {
            Vector2 r = Unproject(Vector2.Zero);
            return new Rectangle((int)r.X, (int)r.Y, (int)(ScreenSize.X / Zoom), (int)(ScreenSize.Y / Zoom));
        }
    }
}
