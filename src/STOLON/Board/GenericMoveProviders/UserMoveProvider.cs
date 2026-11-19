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
            => throw new NotSupportedException("UserMoveProvider emit move commands via TryGetMoveCommand as they do not apply moves directly.");

        public bool TryGetMoveCommand(BoardState state, [NotNullWhen(true)] out string? command)
        {
            BoardWindow window = (BoardWindow)_kernel.Windows.First(w => w is BoardWindow);
            if (!_input.Mouse.IsOn<Board>())
            {
                command = null;
                return false;
            }

            Board board = window.Board;
            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(window.Transform * board.Camera.Transform);
            Point? clickedTile = board.GetTileAtWorldPosition(worldMousePos);

            if (clickedTile is null)
            {
                command = null;
                return false;
            }

            if (_input.Mouse.IsClicked(MouseButton.Right) && state.CurrentEntity is SiloEntity)
            {
                command = state.CurrentEntity switch
                {
                    SiloEntity => new ColumnDisableMove(clickedTile.Value.X).GetCommand(),
                    _ => throw new InvalidOperationException(),
                };
                return true;
            }
            else if (_input.Mouse.IsClicked(MouseButton.Left))
            {
                command = new GravityAffectedMove(clickedTile.Value.X, clickedTile.Value.Y).GetCommand();
                return true;
            }

            command = null;
            return false;
        }
    }
}
