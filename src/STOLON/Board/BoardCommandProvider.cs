using AsitLib.CommandLine;
using MonoGame.Extended.ECS;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public sealed class BoardCommandProvider : CommandProvider
    {
        private readonly CommandManager _commandManager;
        private readonly Shell _shell;

        public BoardCommandProvider(CommandManager commandManager, Shell shell) : base("board")
        {
            _commandManager = commandManager;
            _shell = shell;
        }

        private void ThrowIfNotUserControlled(BoardCommandFlag flag)
        {
            if (!flag.IsCurrentEntityUserControlled)
            {
                throw new InvalidOperationException("Current entity is not user controlled.");
            }
        }

        private static bool IsMoveAvailable(ReadOnlySpan<IMove> availableMoves, IMove candidate)
        {
            string candidateCommand = candidate.GetCommand();

            foreach (IMove availableMove in availableMoves)
            {
                if (string.Equals(candidateCommand, availableMove.GetCommand(), StringComparison.OrdinalIgnoreCase)) return true;
            }

            return false;
        }

        [KernelCommand("Places a token at the specified coordinates.", Aliases = ["@"], RequiredFlag = typeof(BoardCommandFlag))]
        public void PlaceAt(string coords)
        {
            coords = coords.ToLower();

            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;

            ThrowIfNotUserControlled(flag);

            Point movePos = Board.GetPointFromCoords(coords);
            GravityAffectedMove move = new GravityAffectedMove(movePos.X, movePos.Y);
            Entity entity = flag.BoardWindow.Board.State.CurrentEntity;
            BoardState state = flag.BoardWindow.Board.State;

            if (!IsMoveAvailable(entity.GetAvailableMoves(state), move))
            {
                _shell.WriteLine($"Move at '{coords}' is not available.");
                flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                return;
            }

            if (entity.TurnBytesRemaining < GravityAffectedMove.TurnBytesRequired)
            {
                _shell.WriteLine($"Not enough bytes remaining.");
                flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
            }
            else
            {
                move.ApplyAndOnMove(state, entity);

                _shell.WriteLine($"Placed token at '{coords}'.");
                _shell.WriteLine($"{entity.TurnBytesUsed}/{entity.TurnBytesMax} bytes used. (+{GravityAffectedMove.TurnBytesRequired})");
            }
        }

        [KernelCommand("Initiates the current entity's ability.", Aliases = ["a@"], RequiredFlag = typeof(BoardCommandFlag))]
        public void AbiltyAt(string arg)
        {
            arg = arg.ToLower();

            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;

            ThrowIfNotUserControlled(flag);

            switch (flag.BoardWindow.Board.State.CurrentEntity)
            {
                case SiloEntity silo:
                    char column = arg.Length > 1 ? throw new ArgumentException("Invalid column coords length.", nameof(arg)) : arg[0];

                    ColumnDisableMove move = new ColumnDisableMove(Board.GetColumnIndexFromChar(column));
                    Entity entity = flag.BoardWindow.Board.State.CurrentEntity;
                    BoardState state = flag.BoardWindow.Board.State;

                    if (!IsMoveAvailable(entity.GetAvailableMoves(state), move))
                    {
                        _shell.WriteLine($"Ability on column '{column}' is not available.");
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                        flag.BoardWindow.TriggerFocusToPlayerWindow();
                        return;
                    }

                    if (entity.TurnBytesRemaining < ColumnDisableMove.TurnBytesRequired)
                    {
                        _shell.WriteLine($"Not enough bytes remaining.");
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                    }
                    else
                    {
                        move.ApplyAndOnMove(flag.BoardWindow.Board.State, entity);
                        _shell.WriteLine($"Disabled column '{column}' for 1 move.");
                        _shell.WriteLine($"{entity.TurnBytesUsed}/{entity.TurnBytesMax} bytes used. (+{ColumnDisableMove.TurnBytesRequired})");
                    }
                    break;
                default:
                    throw new InvalidOperationException("Ability not supported.");
            }
        }

        [KernelCommand("Ends the current turn.", Id = "turn-end", Aliases = ["tend"], RequiredFlag = typeof(BoardCommandFlag))]
        public void EndTurn(bool force)
        {
            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;
            Entity entity = flag.BoardWindow.Board.State.CurrentEntity;

            int turnIndex = flag.BoardWindow.Board.State.CurrentTurnIndex;
            int entityTurnBytesRemaining = entity.TurnBytesRemaining;

            ThrowIfNotUserControlled(flag);

            if (force || flag.BoardWindow.Board.State.CurrentEntity.TurnBytesUsed > 0)
            {
                flag.BoardWindow.Board.State.EndTurn();
                _shell.WriteLine($"Ended turn '{turnIndex}' with {entityTurnBytesRemaining} bytes remaining.");
            }
            else
            {
                _shell.WriteLine($"Could not end turn as no bytes where used. Use the '--force' flag to bypass this check.");
            }

        }
    }
}