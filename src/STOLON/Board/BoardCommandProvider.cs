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
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public BoardCommandProvider(CommandManager commandManager, Shell shell, MoveHandlerRegistry moveHandlerRegistry) : base("board")
        {
            _commandManager = commandManager;
            _shell = shell;
            _moveHandlerRegistry = moveHandlerRegistry;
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
            MoveData move = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>().Create(movePos.X, movePos.Y);
            Entity performer = flag.BoardWindow.Board.State.CurrentEntity;
            BoardState state = flag.BoardWindow.Board.State;

            if (performer.MEMBytesFree < GravityAffectedMoveHandler.MEMBytesRequired)
            {
                flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                throw new NotEnoughBytesForMoveCommandException();
            }
            else if (!performer.GetAvailableMoves(state).Any(m => m.Equals(move)))
            {
                //Console.WriteLine(performer.GetAvailableMoves(state).ToJoinedString(", \n"));
                //flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                throw new InvalidMoveCommandException($"Move at '{coords}' is not available.");
            }
            else
            {
                state.Apply(_moveHandlerRegistry, move, performer);

                _shell.WriteLine($"Placed token at '{coords}'.");
                _shell.WriteLine($"{(performer.MEMBytesUsed / 1000f).ToString("0.0#")}/{(performer.MEMBytesCapacity / 1000f).ToString("0.0#")}kB used. (+{(GravityAffectedMoveHandler.MEMBytesRequired / 1000f).ToString("0.0#")}kB)");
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

                    MoveData move = _moveHandlerRegistry.Get<ColumnDisableMoveHandler>().CreateForRow(Board.GetColumnIndexFromChar(column));
                    Entity performer = flag.BoardWindow.Board.State.CurrentEntity;
                    BoardState state = flag.BoardWindow.Board.State;

                    if (!performer.GetAvailableMoves(state).Any(m => m.Equals(move)))
                    {
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                        PlayerWindow currentPlayerWindow = flag.BoardWindow.GetPlayerWindow(performer);
                        currentPlayerWindow.Focus();
                        currentPlayerWindow.TriggerWiggle();
                        throw new InvalidMoveCommandException($"Ability on column '{column}' is not available.");
                    }

                    if (performer.MEMBytesFree < ColumnDisableMoveHandler.MEMBytesRequired)
                    {
                        flag.BoardWindow.Shortcuts.TriggerEndTurnWiggle();
                        throw new NotEnoughBytesForMoveCommandException($"Not enough MEM remaining.");
                    }
                    else
                    {
                        state.Apply(_moveHandlerRegistry, move, performer);
                        _shell.WriteLine($"Disabled column '{column}' for 1 move.");
                        _shell.WriteLine($"{(performer.MEMBytesUsed / 1000f).ToString("0.0#")}/{(performer.MEMBytesCapacity / 1000f).ToString("0.0#")}kB used. (+{(ColumnDisableMoveHandler.MEMBytesRequired / 1000f).ToString("0.0#")}kB)");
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
            Entity performer = flag.BoardWindow.Board.State.CurrentEntity;

            int turnIndex = flag.BoardWindow.Board.State.CurrentTurnIndex;

            ThrowIfNotUserControlled(flag);

            if (force || performer.LastGravityMoveTurn == flag.BoardWindow.Board.State.CurrentTurnIndex)
            {
                flag.BoardWindow.Board.State.EndTurn();
                _shell.WriteLine($"Ended turn {turnIndex} with {(performer.MEMBytesFree / 1000f).ToString("0.0#")} kB remaining.");
            }
            else
            {
                throw new CommandException($"Could not end turn as no gravity affected move has been played. Use the '--force' flag to bypass this check.");
            }
        }

        [KernelCommand("Checks if the current entity has won.", Aliases = ["chwin"], RequiredFlag = typeof(BoardCommandFlag))]
        public void CheckWin(string coords)
        {
            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;
            Entity entity = flag.BoardWindow.Board.State.CurrentEntity;

            Point origin = Board.GetPointFromCoords(coords);

            ThrowIfNotUserControlled(flag);

            if (entity.HasWon(flag.BoardWindow.Board.State, origin))
            {
                _shell.WriteLine($"Win condition met for player {flag.BoardWindow.Board.State.CurrentPlayerIndex + 1} ({flag.BoardWindow.Board.State.CurrentEntity.Definition.Name})");
                flag.BoardWindow.EndGame(flag.BoardWindow.Board.State.GetPlayerIndex(entity), origin);
            }
            else
            {
                _shell.WriteLine($"Win condition not met for player {flag.BoardWindow.Board.State.CurrentPlayerIndex + 1} ({flag.BoardWindow.Board.State.CurrentEntity.Definition.Name})");
            }
        }
    }
}