using System.Collections.Frozen;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace STOLON
{
    public enum Gamemode
    {
        [AsitLib.CommandLine.Signature("pvcom")]
        PvCOM,
        [AsitLib.CommandLine.Signature("pvp")]
        PvP,
    }

    public sealed class BoardState
    {
        public Point Dimensions => _dimensions;
        public Tile[,] Tiles => _tiles;
        public Entity CurrentEntity => CurrentPlayerIndex == 0 ? Player1 : Player2;
        public Entity OtherEntity => OtherPlayerIndex == 0 ? Player1 : Player2;
        public Entity Player1 => _player1;
        public Entity Player2 => _player2;
        public bool IsMirror => _player1.GetType() == _player2.GetType();
        public bool IsFull => OccupiedTileCount == (_dimensions.X * _dimensions.Y);

        public int CurrentPlayerIndex;
        public int OtherPlayerIndex => CurrentPlayerIndex == 0 ? 1 : 0;
        public int CurrentMoveIndex;
        public int CurrentTurnIndex;
        public int CurrentCycleIndex => (int)((float)CurrentTurnIndex / (float)PlayerCount);

        /// <summary>
        /// Holds the amount of tiles occupied by any player. Used to know when the state is a tie (in a performant manner).
        /// </summary>
        public int OccupiedTileCount = 0;

        private readonly Tile[,] _tiles;
        private readonly Entity _player1;
        private readonly Entity _player2;
        private readonly Point _dimensions;

        public int PlayerCount => 2;

        public BoardState(Tile[,] tiles, Entity player1, Entity player2, int currentPlayerIndex = 0, int currentMoveIndex = 0, int currentTurnIndex = 0, int occupiedTileCount = 0)
        {
            _tiles = tiles;
            _player1 = player1;
            _player2 = player2;
            _dimensions = new Point(tiles.GetLength(0), tiles.GetLength(1));

            OccupiedTileCount = occupiedTileCount;

            CurrentPlayerIndex = currentPlayerIndex;
            CurrentMoveIndex = currentMoveIndex;
            CurrentTurnIndex = currentTurnIndex;
        }

        public void EndTurn()
        {
            CurrentEntity.FreeMEM(CurrentEntity.MEMTurnClearAmount);
            CurrentPlayerIndex = CurrentPlayerIndex == 0 ? 1 : 0;  // 2 player support only for now...
            CurrentTurnIndex++;

            for (int x = 0; x < Tiles.GetLength(0); x++)
                for (int y = 0; y < Tiles.GetLength(1); y++)
                {
                    if (Tiles[x, y].HasAttribute(TileAttributes.Disabled0))
                    {
                        RemoveAttributes(new Point(x, y), TileAttributes.Disabled);
                    }
                    if (Tiles[x, y].HasAttribute(TileAttributes.Disabled1))
                    {
                        RemoveAttributes(new Point(x, y), TileAttributes.Disabled);
                        AddAttributes(new Point(x, y), TileAttributes.Disabled0);
                    }
                }
        }

        //public void GoPreviousPlayer()
        //{
        //    _currentPlayerIndex = _currentPlayerIndex == 0 ? 1 : 0;  // 2 player support only for now...
        //    CurrentTurnIndex--;
        //}

        public BoardState NodeCopy()
        {
            Tile[,] resultTiles = new Tile[_tiles.GetLength(0), _tiles.GetLength(1)];
            for (int x = 0; x < _dimensions.X; x++)
                for (int y = 0; y < _dimensions.Y; y++)
                    resultTiles[x, y] = _tiles[x, y].DeepCopy();

            return new BoardState(resultTiles, _player1.NodeCopy(), _player2.NodeCopy(), CurrentPlayerIndex, CurrentMoveIndex, CurrentTurnIndex, OccupiedTileCount);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref Tile GetTileAt(Point p) => ref _tiles[p.X, p.Y];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetTileAt(Point p, [NotNullWhen(true)] out Tile? tile)
        {
            if (p.X >= 0 && p.X < Dimensions.X && p.Y >= 0 && p.Y < Dimensions.Y)
            {
                tile = _tiles[p.X, p.Y];
                return true;
            }

            tile = default;
            return false;
        }

        public bool SearchFor(ReadOnlySpan<SearchTarget> searchTargets, int playerId = -1)
        {
            foreach (SearchTarget target in searchTargets)
                if (SearchFor(target, playerId)) return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] // search functions kinda too big for this but as they get called in hot loops, the attr
        public bool SearchFor(in SearchTarget target, int playerId = -1)
        {
            for (int x = 0; x < _dimensions.X; x++)
                for (int y = 0; y < _dimensions.Y; y++)
                {
                    int occupiedPlayerId = _tiles[x, y].GetOccupiedByPlayerIndex();

                    if (occupiedPlayerId == -1) continue;
                    if (playerId != -1 && playerId != occupiedPlayerId) continue;

                    int score = 0;

                    for (int i = 0; i < target.Nodes.Length; i++)
                    {
                        if (TryGetTileAt(new Point(target.Nodes[i].X + x, target.Nodes[i].Y + y), out Tile? tile) &&
                            tile.Value.GetOccupiedByPlayerIndex() == occupiedPlayerId &&
                            !tile.Value.HasAttribute(TileAttributes.Unusable))
                        {
                            score++;
                        }
                    }

                    if (score == target.Nodes.Length) return true;
                }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SearchForAt(ReadOnlySpan<SearchTarget> searchTargets, Point origin, int playerIndex = -1) => SearchForAt(searchTargets, origin.X, origin.Y, playerIndex);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SearchForAt(ReadOnlySpan<SearchTarget> searchTargets, int originX, int originY, int playerIndex = -1)
        {
            foreach (SearchTarget target in searchTargets)
                if (SearchForAt(target, originX, originY, playerIndex)) return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SearchForAt(in SearchTarget target, Point origin, int playerIndex = -1) => SearchForAt(target, origin.X, origin.Y, playerIndex);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SearchForAt(in SearchTarget target, int originX, int originY, int playerIndex = -1)
        {
            int occupiedPlayerId = _tiles[originX, originY].GetOccupiedByPlayerIndex();

            if (occupiedPlayerId == -1) return false;
            if (_tiles[originX, originY].HasAttribute(TileAttributes.Unusable)) return false;
            if (playerIndex != -1 && playerIndex != occupiedPlayerId) return false;

            for (int k = 0; k < target.Nodes.Length; k++)
            {
                int offsetOriginX = originX - target.Nodes[k].X;
                int offsetOriginY = originY - target.Nodes[k].Y;

                bool ok = true;
                for (int i = 0; i < target.Nodes.Length; i++)
                {
                    if (i == k) continue;

                    int x = target.Nodes[i].X + offsetOriginX;
                    int y = target.Nodes[i].Y + offsetOriginY;

                    if (x < 0 || x >= _dimensions.X || y < 0 || y >= _dimensions.Y)
                    {
                        ok = false;
                        break;
                    }
                    Tile nodeTile = _tiles[x, y];
                    if (nodeTile.GetOccupiedByPlayerIndex() != occupiedPlayerId ||
                        nodeTile.HasAttribute(TileAttributes.Unusable))
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok) return true;
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetPlayerIndex(Entity entity)
        {
            if (entity == Player1)
            {
                return 0;
            }
            else if (entity == Player2)
            {
                return 1;
            }
            else throw new ArgumentException("Entity not part of state", nameof(entity));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Entity GetPlayer(int playerIndex)
        {
            if (playerIndex == 0)
            {
                return Player1;
            }
            else if (playerIndex == 1)
            {
                return Player2;
            }
            else throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool RemoveAttributes(Point tilePos, TileAttributes attributesToRemove)
        {
            Tiles[tilePos.X, tilePos.Y] = new Tile(tilePos, Tiles[tilePos.X, tilePos.Y].Attributes & ~attributesToRemove);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AddAttributes(Point tilePos, TileAttributes additionalAttributes)
        {
            Tiles[tilePos.X, tilePos.Y] = new Tile(tilePos, Tiles[tilePos.X, tilePos.Y].Attributes | additionalAttributes);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetAttributes(Point tilePos, TileAttributes newAttributes)
        {
            Tiles[tilePos.X, tilePos.Y] = new Tile(tilePos, newAttributes);
            return true;
        }

        public int GetMaxMoves()
        {
            int maxMoveCount = (int)BitOperations.RoundUpToPowerOf2((uint)(Dimensions.X * Dimensions.Y * 2));

            return maxMoveCount;
        }

        public Point? Apply(MoveHandlerRegistry moveHandlerRegistry, in MoveData move, Entity performer)
        {
            if (move == MoveData.EndTurn)
            {
                EndTurn();
            }
            else if (move == MoveData.DeclareWin) // unused
            {

            }
            else

            {
                return moveHandlerRegistry.GetByCode(move.HandlerTypeCode).Apply(this, performer, move);
            }
            return null;
        }

        /// <summary>
        /// Gets all valid completed <see cref="SearchTarget"/> matches that <b>contain</b> the <paramref name="origin"/> point.
        /// </summary>
        public Point[] GetMatchingTiles(ReadOnlySpan<SearchTarget> searchTargets, Point origin, int playerIndex = -1)
        {
            int occupiedPlayerId = _tiles[origin.X, origin.Y].GetOccupiedByPlayerIndex();

            if (occupiedPlayerId == -1) return Array.Empty<Point>();
            if (playerIndex != -1 && playerIndex != occupiedPlayerId) return Array.Empty<Point>();
            if (_tiles[origin.X, origin.Y].HasAttribute(TileAttributes.Unusable)) return Array.Empty<Point>();

            HashSet<Point> result = new HashSet<Point>();

            foreach (SearchTarget target in searchTargets)
            {
                for (int k = 0; k < target.Nodes.Length; k++)
                {
                    int offsetOriginX = origin.X - target.Nodes[k].X;
                    int offsetOriginY = origin.Y - target.Nodes[k].Y;

                    bool ok = true;
                    for (int i = 0; i < target.Nodes.Length; i++)
                    {
                        if (i == k) continue;

                        int x = target.Nodes[i].X + offsetOriginX;
                        int y = target.Nodes[i].Y + offsetOriginY;

                        if (x < 0 || x >= _dimensions.X || y < 0 || y >= _dimensions.Y)
                        {
                            ok = false;
                            break;
                        }

                        Tile nodeTile = _tiles[x, y];
                        if (nodeTile.GetOccupiedByPlayerIndex() != occupiedPlayerId || nodeTile.HasAttribute(TileAttributes.Unusable))
                        {
                            ok = false;
                            break;
                        }
                    }

                    if (ok)
                    {
                        // the whole target is present so record all of its tiles
                        for (int i = 0; i < target.Nodes.Length; i++)
                        {
                            int x = target.Nodes[i].X + offsetOriginX;
                            int y = target.Nodes[i].Y + offsetOriginY;
                            result.Add(new Point(x, y));
                        }
                    }
                }
            }

            return result.ToArray();
        }

        public bool IsTerminal(out int winner, Point? origin = null)
        {
            if (IsFull)
            {
                winner = -1;
                return true;
            }
            if (Player1.HasWon(this, origin))
            {
                winner = 0;
                return true;
            }
            if (Player2.HasWon(this, origin))
            {
                winner = 1;
                return true;
            }

            winner = -1;
            return false;
        }

        public bool TryGetTileUnder(Point position, [NotNullWhen(true)] out Tile? tile)
        {
            if (!TryGetTileAt(position, out Tile? source))
            {
                tile = default;
                return false;
            }

            Point gravity = source.Value.GetGravityVector();

            if (gravity.X == 0 && gravity.Y == 0)
            {
                tile = default;
                return false;
            }

            Point target = new Point(position.X + gravity.X, position.Y + gravity.Y);

            if (TryGetTileAt(target, out Tile? result))
            {
                tile = result;
                return true;
            }

            tile = default;
            return false;
        }

        public bool HasImmediateWin(Entity player, MoveHandlerRegistry moveHandlerRegistry)
        {
            if (IsTerminal(out _)) return false;

            int playerIndex = GetPlayerIndex(player);

            BoardState hypothetical = NodeCopy();

            hypothetical.CurrentPlayerIndex = playerIndex;

            Span<MoveData> buffer = stackalloc MoveData[hypothetical.GetMaxMoves()];
            int moveCount = player.GetAvailableMoves(hypothetical, buffer);

            for (int i = 0; i < moveCount; i++)
            {
                BoardState child = hypothetical.NodeCopy();
                Entity performer = child.CurrentEntity; // == player
                child.Apply(moveHandlerRegistry, buffer[i], performer);

                if (child.IsTerminal(out int winner) && winner == playerIndex)
                {
                    return true;
                }
            }

            return false;
        }

        //public override int GetHashCode()
        //{
        //    unchecked
        //    {
        //        // FNV-1a -ish
        //        const int prime = 16777619;
        //        int hash = (int)2166136261;

        //        hash = (hash ^ CurrentPlayerIndex) * prime;
        //        hash = (hash ^ CurrentMoveIndex) * prime;
        //        hash = (hash ^ CurrentTurnIndex) * prime;
        //        hash = (hash ^ _player1.GetHashCode()) * prime;
        //        hash = (hash ^ _player2.GetHashCode()) * prime;

        //        for (int x = 0; x < _dimensions.X; x++)
        //        {
        //            for (int y = 0; y < _dimensions.Y; y++)
        //            {
        //                Tile t = _tiles[x, y];
        //                hash = (hash ^ (int)t.Attributes) * prime;
        //            }
        //        }

        //        return hash;
        //    }
        //}
    }
}