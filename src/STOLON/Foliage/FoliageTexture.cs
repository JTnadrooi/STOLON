namespace STOLON
{
    internal readonly struct FoliageTexture
    {
        public readonly Texture2D Texture;
        public readonly Sides SupportedSides;
        public readonly int BaseX;
        public readonly int BaseY;
        public readonly int BaseLength;
        public readonly bool IsCorner;
        public readonly CornerType? CornerType;

        private const string FoliageCornerPrefix = "foliage_c";
        private const string FoliagePrefix = "foliage";

        public FoliageTexture(Texture2D texture)
        {
            Texture = texture;

            string textureName = Path.GetFileNameWithoutExtension(texture.Name);
            IsCorner = textureName.StartsWith(FoliageCornerPrefix);

            if (!textureName.StartsWith(FoliagePrefix))
                throw new InvalidResourceException($"Foliage texture '{texture.Name}' does not start with '{FoliagePrefix}'.");

            string metadataStr = textureName[(IsCorner ? FoliageCornerPrefix : FoliagePrefix).Length..].Split("-").Last();
            string[] parts = metadataStr.Split(';');

            if (parts.Length != 3 && parts.Length != 4)
                throw new InvalidResourceException($"Invalid foliage '{texture.Name}' with {parts.Length} metadata parts.");

            SupportedSides = IsCorner ? Sides.Top : parts[0] switch
            {
                "t" => Sides.Top,
                _ => throw new InvalidResourceException($"Invalid side specification '{parts[0]}' for texture '{texture.Name}'.")
            };

            if (IsCorner)
                CornerType = parts[0] switch
                {
                    "t" => global::STOLON.CornerType.Top,
                    _ => throw new InvalidResourceException($"Invalid corner type '{parts[0]}' for texture '{texture.Name}'.")
                };
            else
                CornerType = null;

            if (!int.TryParse(parts[1], out BaseX))
                throw new InvalidResourceException($"Invalid BaseX value '{parts[1]}' for texture '{texture.Name}'.");

            if (!int.TryParse(parts[2], out BaseY))
                throw new InvalidResourceException($"Invalid BaseY value '{parts[2]}' for texture '{texture.Name}'.");

            int defaultBaseLength = texture.Width - BaseX;

            if (parts.Length == 4)
            {
                if (int.TryParse(parts[3], out int parsedLength))
                    BaseLength = parsedLength <= 0 ? defaultBaseLength : parsedLength;
                else
                    throw new InvalidResourceException($"Invalid BaseLength value '{parts[3]}' for texture '{texture.Name}'.");
            }
            else
                BaseLength = defaultBaseLength;
        }

        public override readonly string ToString()
        {
            string cornerInfo = IsCorner ? $", CornerType: {CornerType}" : string.Empty;
            return $"{{Texture: {Texture.Name}, SupportedSides: {SupportedSides}, Base: ({BaseX}, {BaseY}), BaseLength: {BaseLength}, IsCorner: {IsCorner}{cornerInfo}}}";
        }
    }
}
