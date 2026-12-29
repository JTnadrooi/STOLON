using MonoGame.Extended;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class UserMoveProvider : MoveProvider
    {
        public override string Id => "user";

        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public UserMoveProvider(IInputManager input, Kernel kernel, MoveHandlerRegistry moveHandlerRegistry)
        {
            _input = input;
            _kernel = kernel;
            _moveHandlerRegistry = moveHandlerRegistry;
        }

        public override bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveProviderGetMoveResult? result)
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
                switch (state.CurrentEntity)
                {
                    case SiloEntity:

                        ColumnDisableMoveHandler columnDisableMoveHandler = _moveHandlerRegistry.Get<ColumnDisableMoveHandler>();
                        command = columnDisableMoveHandler.GetCommand(columnDisableMoveHandler.CreateForRow(clickedTile.Value.X));
                        break;
                    default:
                        throw new InvalidOperationException();
                }
                ;
                return true;
            }
            else if (_input.Mouse.IsClicked(MouseButton.Left))
            {
                GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();
                command = gravityAffectedMoveHandler.GetCommand(gravityAffectedMoveHandler.Create(clickedTile.Value.X, clickedTile.Value.Y));
                return true;
            }

            command = null;
            return false;
        }
    }
}
