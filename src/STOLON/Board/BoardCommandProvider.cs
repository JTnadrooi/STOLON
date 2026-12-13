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
                throw new CommandException("Current entity is not user controlled.");
            }
        }

        [KernelCommand("Places a token at the specified coordinates.", Aliases = ["@"], RequiredFlag = typeof(BoardCommandFlag))]
        public void PlaceAt([BoardLocation(BoardLocationType.Coordinates)] string coords)
        {
            coords = coords.ToLower();

            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;

            ThrowIfNotUserControlled(flag);

            Point movePos = Board.GetPointFromCoords(coords);
            GravityAffectedMove move = new GravityAffectedMove(movePos.X, movePos.Y);
            Entity entity = flag.BoardWindow.Board.State.CurrentEntity;
            BoardState state = flag.BoardWindow.Board.State;

            if (entity.TurnBytesRemaining < GravityAffectedMove.TurnBytesRequired)
            {
                flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                throw new NotEnoughBytesForMoveCommandException();
            }
            else if (!entity.GetAvailableMoves(state).Any(m => m.Equals(move)))
            {
                //flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                throw new InvalidMoveCommandException($"Move at '{coords}' is not available.");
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
                    Entity player = flag.BoardWindow.Board.State.CurrentEntity;
                    BoardState state = flag.BoardWindow.Board.State;

                    if (!player.GetAvailableMoves(state).Any(m => m.Equals(move)))
                    {
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                        PlayerWindow currentPlayerWindow = flag.BoardWindow.GetPlayerWindow(player);
                        currentPlayerWindow.Focus();
                        currentPlayerWindow.TriggerWiggle();
                        throw new InvalidMoveCommandException($"Ability on column '{column}' is not available.");
                    }

                    if (player.TurnBytesRemaining < ColumnDisableMove.TurnBytesRequired)
                    {
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                        throw new NotEnoughBytesForMoveCommandException($"Not enough bytes remaining.");
                    }
                    else
                    {
                        move.ApplyAndOnMove(flag.BoardWindow.Board.State, player);
                        _shell.WriteLine($"Disabled column '{column}' for 1 move.");
                        _shell.WriteLine($"{player.TurnBytesUsed}/{player.TurnBytesMax} bytes used. (+{ColumnDisableMove.TurnBytesRequired})");
                    }
                    break;
                default:
                    throw new InvalidMoveCommandException("Ability not supported.");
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
                _shell.WriteLine($"Ended turn {turnIndex} with {entityTurnBytesRemaining} bytes remaining.");
            }
            else
            {
                throw new CommandException($"Could not end turn as no bytes where used. Use the '--force' flag to bypass this check.");
            }
        }

        [KernelCommand("Checks if the current entity has won.", Aliases = ["chwin"], RequiredFlag = typeof(BoardCommandFlag))]
        public void CheckWin()
        {
            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;
            Entity entity = flag.BoardWindow.Board.State.CurrentEntity;

            ThrowIfNotUserControlled(flag);

            if (entity.HasWon(flag.BoardWindow.Board.State))
            {
                _shell.WriteLine($"Win condition met for player {flag.BoardWindow.Board.State.CurrentPlayerIndex + 1} ({flag.BoardWindow.Board.State.CurrentEntity.Definition.Name})");
            }
            else
            {
                _shell.WriteLine($"Win condition not met for player {flag.BoardWindow.Board.State.CurrentPlayerIndex + 1} ({flag.BoardWindow.Board.State.CurrentEntity.Definition.Name})");
            }
        }
    }
}