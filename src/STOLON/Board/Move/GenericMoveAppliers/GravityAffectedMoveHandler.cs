using NAudio.Wave;

namespace STOLON
{
    public sealed class GravityAffectedMoveHandler : MoveHandler
    {
        public GravityAffectedMoveHandler() : base()
        {
        }

        public override Point? Apply(BoardState state, Entity performer, in MoveData move)
        {
            ThrowIfInvalidMove(move);

            Span<Point> pathBuffer = stackalloc Point[MaxMovePathLength];
            int pathLength = GetPath(move, pathBuffer, state);
            Point finalPos = pathBuffer[pathLength - 1];

            TileAttributes attributes = TileAttribute.GetOccupiedTileAttributeFor(state.GetPlayerIndex(performer));
            attributes |= TileAttributes.Solid;

            //if (performer is SiloEntity silo)
            //{
            //    //Console.WriteLine(silo.LastAbilityUse + " " + state.CurrentTurnIndex);
            //    if (state.CurrentCycleIndex > 0 && (silo.LastAbilityUse == state.CurrentTurnIndex - 2))
            //    {
            //        attributes |= TileAttributes.Unusable;
            //    }
            //}

            performer.LastGravityMoveTurn = state.CurrentTurnIndex;

            state.AddAttributes(finalPos, attributes);

            state.CurrentMoveIndex++;
            state.OccupiedTileCount++;
            performer.MEMBytesUsed += MEMBytesRequired;

            return finalPos;
        }

        public override void Undo(BoardState state, Entity performer, in MoveData move)
        {
            ThrowIfInvalidMove(move);

            throw new NotImplementedException();
        }

        public override string GetCommand(in MoveData move)
        {
            ThrowIfInvalidMove(move);

            return "@ " + Board.GetCoordsFromPoint(move.Origin);
        }

        /// <summary>
        /// Represents the maxmimum amount of tiles a token can travel.
        /// </summary>
        public const int MaxMovePathLength = 128;
        public const int MEMBytesRequired = 5600;

        /// <summary>
        /// Returns a <see cref="GravityAffectedMoveHandler"/> with the same eventual placement position, but with an origin that maximises the amount of tiles the token passes through.
        /// </summary>
        public MoveData GetNormalized(in MoveData move, BoardState state)
        {
            ThrowIfInvalidMove(move);

            Tile originTile = state.Tiles[move.Origin.X, move.Origin.Y];

            bool hasGravDown = originTile.HasAttribute(TileAttributes.GravDown);
            bool hasGravUp = originTile.HasAttribute(TileAttributes.GravUp);

            if (!hasGravDown && !hasGravUp)
                return move;

            // determine extension direction (opposite of movement direction)
            int stepY;
            TileAttributes requiredAttr;
            if (hasGravDown)
            {
                stepY = 1;
                requiredAttr = TileAttributes.GravDown;
            }
            else
            {
                stepY = -1;
                requiredAttr = TileAttributes.GravUp;
            }

            Point newOrigin = move.Origin;
            while (true)
            {
                Point candidatePos = new Point(newOrigin.X, newOrigin.Y + stepY);

                if (!state.TryGetTileAt(candidatePos, out Tile? candidateTile))
                    break;

                // only extend through non‑solid tiles with the same gravity
                if (candidateTile.Value.IsSolid() || !candidateTile.Value.HasAttribute(requiredAttr))
                    break;

                newOrigin = candidatePos;
            }

            return new MoveData(newOrigin.X, newOrigin.Y, move.HandlerTypeCode);
        }

        /// <summary>
        /// Gets if the token placed by this move passes through the specified <paramref name="pos"/>.
        /// </summary>
        public bool PassesThrough(in MoveData move, Point pos, BoardState state)
        {
            ThrowIfInvalidMove(move);

            Span<Point> buffer = stackalloc Point[MaxMovePathLength];
            int count = GetPath(move, buffer, state);
            for (int i = 0; i < count; i++)
                if (buffer[i] == pos)
                    return true;
            return false;
        }

        public MoveData Create(int x, int y) => new MoveData(x, y, TypeCode);
        public MoveData Create(Point origin) => new MoveData(origin, TypeCode);

        /// <summary>
        /// Fills a <see cref="Span{Point}"/> with the path taken by the token, starting from <see cref="Origin"/> until it stops.
        /// </summary>
        /// <param name="buffer">The span to fill with path points. Preferably longer than <see cref="MaxMovePathLength"/>.</param>
        /// <returns>The number of points written to the buffer.</returns>
        public int GetPath(in MoveData move, Span<Point> buffer, BoardState state)
        {
            ThrowIfInvalidMove(move);

            int count = 0;
            Point current = move.Origin;

            while (state.TryGetTileAt(current, out Tile? tile))
            {
                if (count >= buffer.Length)
                    throw new ArgumentException("Provided buffer is too small.", nameof(buffer));

                buffer[count++] = current;

                Point next;
                if (tile.Value.HasAttribute(TileAttributes.GravDown))
                    next = new Point(current.X, current.Y - 1);
                else if (tile.Value.HasAttribute(TileAttributes.GravUp))
                    next = new Point(current.X, current.Y + 1);
                else
                    break; // no gravity, movement stops

                // stop if the next tile is out of bounds or solid
                if (!state.TryGetTileAt(next, out Tile? nextTile) || nextTile.Value.IsSolid())
                    break;

                current = next;
            }

            return count;
        }

        /// <summary>
        /// Creates an array of all points the token passes through, from <see cref="Origin"/> to its final resting place. See also; <see cref="GetPath(Span{Microsoft.Xna.Framework.Point}, BoardState)"/>.
        /// </summary>
        public Point[] GetPath(in MoveData move, BoardState state)
        {
            Span<Point> buffer = stackalloc Point[MaxMovePathLength];
            int count = GetPath(move, buffer, state);
            return buffer.Slice(0, count).ToArray();
        }

        public int GetMoves(BoardState state, Entity performer, Span<MoveData> buffer)
        {
            if (performer.MEMBytesFree < MEMBytesRequired || performer.LastGravityMoveTurn == state.CurrentTurnIndex)
                return 0;

            int count = 0;
            for (int x = 0; x < state.Dimensions.X; x++)
            {
                for (int y = 0; y < state.Dimensions.Y; y++)
                {
                    Point origin = new Point(x, y);
                    if (!state.TryGetTileAt(origin, out Tile? tile) || tile.Value.IsSolid() || tile.Value.HasAttribute(TileAttributes.Disabled))
                        continue;

                    if (count == buffer.Length)
                        throw new ArgumentException("Buffer too small.", nameof(buffer));

                    buffer[count++] = Create(origin.X, origin.Y);
                }
            }

            return count;
        }
    }
}
