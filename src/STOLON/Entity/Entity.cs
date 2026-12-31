using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    /// <summary>
    /// Represent the character/other that can interact with the board. Be it as part of a group or solo.
    /// </summary>
    public abstract class Entity
    {
        public int LastGravityMoveTurn = -1; // used to track if entity did grav move this turn, (limited to 1)

        public EntityDefinition Definition { get; }

        private MoveProvider? _moveProvider;
        [AllowNull]
        public MoveProvider MoveProvider
        {
            get => _moveProvider ?? throw new InvalidOperationException(this.GetType().Name + " instance has no MoveProvider.");
            set => _moveProvider = value;
        }

        public ImmutableArray<ConditionalNote> ActiveNotes { get; }

        /// <summary>
        /// The amount of bytes currently in use.
        /// </summary>
        public int MEMBytesUsed { get; set; }

        /// <summary>
        /// The amount of bytes currently free.
        /// </summary>
        public int MEMBytesFree => MEMBytesCapacity - MEMBytesUsed;

        /// <summary>
        /// The maximum MEM capacity, of this <see cref="Entity"/> instance. (In bytes.)
        /// </summary>
        public int MEMBytesCapacity { get; protected set; }

        /// <summary>
        /// The amount of bytes cleared from MEM at the end of each turn.
        /// </summary>
        public int MEMTurnClearAmount { get; protected set; }

        public Entity(EntityDefinition definition, MoveProvider? moveProvider)
        {
            _moveProvider = moveProvider;

            Definition = definition;
        }

        public bool HasWon(BoardState state, Point? origin = null)
        {
            if (origin.HasValue)
            {
                return state.SearchForAt(GetSearchTargets(state), origin.Value, state.GetPlayerIndex(this));
            }
            else
            {
                return state.SearchFor(GetSearchTargets(state), state.GetPlayerIndex(this));
            }
        }

        public virtual ReadOnlySpan<SearchTarget> GetSearchTargets(BoardState state)
        {
            throw new NotImplementedException();
        }

        public virtual int GetAvailableMoves(BoardState state, Span<MoveData> buffer)
        {
            throw new NotImplementedException();
        }

        public abstract Entity NodeCopy();

        public virtual Stat[] GetStats(BoardState state)
        {
            return Array.Empty<Stat>();
        }
        // utils

        public void FreeMEM(int amountBytes)
        {
            MEMBytesUsed = Math.Max(0, MEMBytesUsed - amountBytes);
        }

        public MoveData[] GetAvailableMoves(BoardState state)
        {
            MoveData[] buffer = new MoveData[state.GetMaxMoves()];
            int n = GetAvailableMoves(state, buffer);
            if (n < 0 || n > buffer.Length) throw new InvalidOperationException("Buffer invalid.");
            return buffer.AsSpan(0, n).ToArray();
        }

        //public bool HasAvailableMoves(BoardState state)
        //{
        //    Span<MoveData> buffer = stackalloc MoveData[state.GetMaxMoves()];
        //    int n = GetAvailableMoves(state, buffer);
        //    return n > 0;
        //}
    }

    public static class EntityDrawingExtensions
    {
        public static void DrawEntity(this DrawingContext context, EntityDefinition entity, int res, Vector2 position, Vector2 scale, float rotation = 0f, Vector2? origin = null, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f, EntityDrawMode drawMode = EntityDrawMode.None)
            => context.DrawEntity(entity.Profile, res, position, scale, rotation, origin, effects, layerDepth, drawMode);
        public static void DrawEntity(this DrawingContext context, EntityDefinition entity, int res, Vector2 position, float scale = 1f, float rotation = 0f, Vector2? origin = null, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f, EntityDrawMode drawMode = EntityDrawMode.None)
            => context.DrawEntity(entity.Profile, res, position, scale, rotation, origin, effects, layerDepth, drawMode);
        public static void DrawEntity(this DrawingContext context, EntityProfile entityProfile, int res, Vector2 position, float scale = 1f, float rotation = 0f, Vector2? origin = null, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f, EntityDrawMode drawMode = EntityDrawMode.None)
            => context.DrawEntity(entityProfile, res, position, new Vector2(scale), rotation, origin, effects, layerDepth, drawMode);
        public static void DrawEntity(this DrawingContext context, EntityProfile entityProfile, int res, Vector2 position, Vector2 scale, float rotation = 0f, Vector2? origin = null, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f, EntityDrawMode drawMode = EntityDrawMode.None)
        {
            void DrawEntity(Texture2D texture, Vector2 position, Vector2 scale, float rotation = 0f, Vector2? origin = null, Rectangle? sourceRectangle = null, Color? color = null, SpriteEffects effects = SpriteEffects.None, float layerDepth = 0f)
            {
                if (drawMode == EntityDrawMode.WithBackground) context.DrawArea(new RectangleF(position, new Vector2(res) * scale).ToRectangle(), Color.Black);
                context.Draw(texture, position, scale, rotation, origin, sourceRectangle, color, effects, layerDepth);
            }
            Rectangle sourceRec;
            Texture2D? texture;
            if (entityProfile.TryGetMipmap(res, out texture))
                DrawEntity(texture!, position, scale, rotation, origin, null, null, effects, layerDepth);
            else
            {
                switch (res)
                {
                    case 128:
                        texture = entityProfile.Mipmaps[512];
                        sourceRec = new Rectangle(entityProfile.Focus - new Point(128), new Size(256, 256));
                        scale *= 0.25f;
                        DrawEntity(texture, position + (drawMode == EntityDrawMode.Menu ? entityProfile.MenuOffset : Point.Zero).ToVector2(), scale, rotation, origin, sourceRec, null, effects, layerDepth);
                        break;
                    default: throw new Exception();
                }
            }
        }

        public static void DrawSymbolNotation(this DrawingContext context, Font2D font, string symbolNotationStr, Rectangle bounds)
        {
            Vector2 dimensions = font.FastMeasure(symbolNotationStr);
            Vector2 scale = Vector2.One;

            context.DrawArea(bounds, Color.Black);
            context.DrawRectangle(bounds, Color.White, Interface.LineWidth);

            if (dimensions.X > bounds.Width - 10) scale = new Vector2(0.8f, 1);
            dimensions *= scale;

            Vector2 strPos = Centering.Center(dimensions.ToPoint(), bounds);
            NumberHelper.OnPixel(ref strPos);

            context.DrawString(font, symbolNotationStr, strPos, scale: scale);
        }
    }
}
