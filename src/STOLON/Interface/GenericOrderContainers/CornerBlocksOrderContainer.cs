namespace STOLON
{
    public class CornerBlocksOrderContainer : OrderContainer<TextureElement>
    {
        public const int ButtonSize = 11;
        private readonly IInputManager _input;

        public CornerBlocksOrderContainer(IInputManager input, IEnumerable<TextureElement> elements, Vector2 position, int columns) : base(input, elements, position)
        {
            _input = input;
        }

        protected override bool VerifyElement(TextureElement element)
        {
            return base.VerifyElement(element) && element.Texture is not null && element.Texture.Height == ButtonSize && element.Texture.Width == ButtonSize;
        }

        public override UIElementDrawData GetDrawData(TextureElement element, int orderIndex, out bool isHovered)
        {
            int x = (int)Position.X + (orderIndex % 2 == 0 ? (ButtonSize - 1) : 0);
            int y = (int)Position.Y + (int)(orderIndex / 2f) * (ButtonSize - 1) - 1;

            Vector2 pos = new Vector2(x, y);
            Rectangle bounds = new Rectangle((int)pos.X, (int)pos.Y, ButtonSize, ButtonSize);

            isHovered = bounds.Contains(_input.Mouse.GetTransformedMousePosition(Transform));
            if (isHovered) Console.WriteLine("AAA");
            return new UIElementDrawData(element, element.Texture!, element.Type, pos, bounds, false);
        }
    }
}
