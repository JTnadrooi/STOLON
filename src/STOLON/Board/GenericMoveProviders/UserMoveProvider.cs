using MonoGame.Extended;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class UserMoveProvider : IMoveProvider
    {
        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly MoveApplierRegistry _moveApplierRegistry;

        public UserMoveProvider(IInputManager input, Kernel kernel, MoveApplierRegistry moveApplierRegistry)
        {
            _input = input;
            _kernel = kernel;
            _moveApplierRegistry = moveApplierRegistry;
        }

        public bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveData? pickedMove)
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

                        ColumnDisableMoveApplier columnDisableMoveApplier = _moveApplierRegistry.Get<ColumnDisableMoveApplier>();
                        command = columnDisableMoveApplier.GetCommand(ColumnDisableMove.CreateMoveForRow(clickedTile.Value.X, columnDisableMoveApplier));
                        break;
                    default:
                        throw new InvalidOperationException();
                }
                ;
                return true;
            }
            else if (_input.Mouse.IsClicked(MouseButton.Left))
            {
                GravityAffectedMoveApplier gravityAffectedMoveApplier = _moveApplierRegistry.Get<GravityAffectedMoveApplier>();
                command = gravityAffectedMoveApplier.GetCommand(GravityAffectedMove.Create(clickedTile.Value.X, clickedTile.Value.Y, gravityAffectedMoveApplier));
                return true;
            }

            command = null;
            return false;
        }
    }
}
