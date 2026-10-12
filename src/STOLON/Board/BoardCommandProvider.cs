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

        [KernelCommand("Places a token at the specified coordinates.", Aliases = ["@"], RequiredFlag = typeof(BoardCommandFlag))]
        public void PlaceAt(string coords)
        {
            coords = coords.ToLower();

            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;

            ThrowIfNotUserControlled(flag);

            Point movePos = Board.GetPointFromCoords(coords);
            GravityAffectedMove move = new GravityAffectedMove(movePos.X, movePos.Y);
            Entity entity = flag.Board.State.CurrentEntity;
            BoardState state = flag.Board.State;

            move.ApplyAndOnMove(flag.Board.State, entity);

            _shell.WriteLine($"Placed token at '{coords}'.");
            _shell.WriteLine($"{entity.TurnBytesUsed}/{entity.TurnBytesMax} bytes used. (+{GravityAffectedMove.TurnBytesRequired})");
        }

        [KernelCommand("Initiates the current entity's ability.", Aliases = ["a@"], RequiredFlag = typeof(BoardCommandFlag))]
        public void AbiltyAt(string arg)
        {
            arg = arg.ToLower();

            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;

            ThrowIfNotUserControlled(flag);

            switch (flag.Board.State.CurrentEntity)
            {
                case SiloEntity silo:
                    char column = arg.Length > 1 ? throw new ArgumentException("Invalid column coords length.", nameof(arg)) : arg[0];

                    ColumnDisableMove move = new ColumnDisableMove(Board.GetColumnIndexFromChar(column));
                    Entity entity = flag.Board.State.CurrentEntity;
                    move.ApplyAndOnMove(flag.Board.State, entity);
                    _shell.WriteLine($"Disabled column '{column}' for 1 move.");
                    _shell.WriteLine($"{entity.TurnBytesUsed}/{entity.TurnBytesMax} bytes used. (+{ColumnDisableMove.TurnBytesRequired})");
                    break;
                default:
                    throw new InvalidOperationException("Ability not supported.");
            }

        }

        [KernelCommand("Ends the current turn.", Id = "turn-end", Aliases = ["tend"], RequiredFlag = typeof(BoardCommandFlag))]
        public void EndTurn()
        {
            BoardCommandFlag flag = (BoardCommandFlag)_commandManager.ActiveFlag!;
            Entity entity = flag.Board.State.CurrentEntity;

            int turnIndex = flag.Board.State.CurrentTurnIndex;
            int entityTurnBytesRemaining = entity.TurnBytesRemaining;

            ThrowIfNotUserControlled(flag);

            flag.Board.State.EndTurn();

            _shell.WriteLine($"Ended turn '{turnIndex}' with {entityTurnBytesRemaining} bytes remaining.");
        }
    }
}
