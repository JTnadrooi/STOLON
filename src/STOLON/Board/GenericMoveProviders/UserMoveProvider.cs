using MonoGame.Extended;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class UserMoveProvider : IMoveProvider
    {
        private readonly IInputManager _input;
        private readonly Kernel _kernel;

        public UserMoveProvider(IInputManager input, Kernel kernel)
        {
            _input = input;
            _kernel = kernel;
        }

        public bool TryGetMove(BoardState state, ReadOnlySpan<IMove> availableMoves, [NotNullWhen(true)] out IMove? pickedMove)
        {
            BoardWindow window = (BoardWindow)_kernel.Windows.First(w => w is BoardWindow);
            if (!_input.IsMouseOn<Board>())
            {
                pickedMove = null;
                return false;
            }

            Board board = window.Board;
            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(window.Transform * board.Camera.Transform);

            foreach (IMove move in availableMoves)
            {
                switch (move)
                {
                    case GravityAffectedMove gravMove:
                        Span<Point> path = gravMove.GetPath(state);
                        foreach (Point pos in path)
                        {
                            if (state.TryGetTileAt(pos, out Tile? tile))
                            {
                                if (tile.Value.GetHitbox().Contains(worldMousePos))
                                {
                                    if (_input.Mouse.IsClicked(MouseButton.Left))
                                    {
                                        pickedMove = move;
                                        return true;
                                    }
                                    break;
                                }
                            }
                        }
                        break;
                    case ColumnDisableMove columnDisableMove:
                        for (int y = 0; y < state.Dimensions.Y; y++)
                        {
                            if (state.Tiles[columnDisableMove.ColumnIndex, y].GetHitbox().Contains(worldMousePos))
                            {
                                if (_input.Mouse.IsClicked(MouseButton.Right))
                                {
                                    pickedMove = move;
                                    return true;
                                }
                                break;
                            }
                        }
                        break;
                    default:
                        break;
                }
            }

            pickedMove = null;
            return false;
        }
    }
}
