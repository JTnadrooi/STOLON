namespace STOLON
{
    public class ListOrderContainer : OrderContainer<TextElement>
    {
        private bool _capitalize = true;
        private Vector2 _origin;
        private readonly IInputManager _input;
        private readonly Font2D _font;

        public ListOrderContainer(IInputManager input, Font2D font, IEnumerable<TextElement> elements, Vector2? position = null) : base(input, elements, position, backElementFactory: parentId => TextElement.GetDefaultBackElement(font, parentId))
        {
            _input = input;
            _font = font;
        }

        public override void PrepareOrdering(Vector2 origin, int elementCount) => _origin = origin;

        public override UIElementDrawData GetDrawData(TextElement element, int index, out bool isHovered)
        {
            static char GetDecorator(string elementId, bool isPrefix)
            {
                return isPrefix ? (elementId switch
                {
                    "quit" => 'x',
                    "specialThanks" => '!',
                    _ => '>',
                }) : (elementId switch
                {
                    "quit" => 'x',
                    "specialThanks" => '!',
                    _ => '<',
                });
            }

            Vector2 elementPos = Centering.CenterX((int)element.Font.FastMeasure(element.Text).X,
                                index * (-element.Font.Dimensions.Y * 2 - 2) + _origin.Y,
                                STOLON.VWidth, Vector2.One);
            NumberHelper.OnPixel(ref elementPos);

            Rectangle elementBounds = new Rectangle(elementPos.ToPoint(), new Point((int)element.Font.FastMeasure(element.Text).X, (int)element.Font.Dimensions.Y));
            isHovered = elementBounds.Contains(_input.Mouse.Position);

            StringBuilder elementSb = new StringBuilder(element.Text.Length + 8);

            if (isHovered)
            {
                elementSb.Append(GetDecorator(element.Id, true));
                elementSb.Append(' ');
            }

            elementSb.Append(_capitalize ? element.Text.ToUpper() : element.Text);

            if (isHovered)
            {
                elementSb.Append(' ');
                elementSb.Append(GetDecorator(element.Id, false));
            }

            return new UIElementDrawData(element, elementSb.ToString(), element.Font, element.Type, elementPos + (isHovered ? new Point(-(int)element.Font.FastMeasure(2).X, 0) : Point.Zero).ToVector2(), Rectangle.Empty, false);
        }
    }
}
