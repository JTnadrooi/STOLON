using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class GoldsilkMoveProvider : NegamaxMoveProvider
    {
        public override string Id => _goldSilkDefinition.Id;

        private readonly GoldsilkEntityDefinition _goldSilkDefinition;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public GoldsilkMoveProvider(MoveHandlerRegistry moveHandlerRegistry, GoldsilkEntityDefinition goldSilkDefinition) : base(moveHandlerRegistry)
        {
            _goldSilkDefinition = goldSilkDefinition;
            _moveHandlerRegistry = moveHandlerRegistry;
        }

        protected override int DeepEvaluate(EvaluatedMoveData evaluatedMoveData)
        {
            int score = evaluatedMoveData.Score;
            GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();

            BoardState childState = evaluatedMoveData.ChildState;
            BoardState parentState = evaluatedMoveData.ParentState;
            MoveData move = evaluatedMoveData.Move;
            bool goingToLose = evaluatedMoveData.ChildState.HasImmediateWin(evaluatedMoveData.ChildState.Player1, _moveHandlerRegistry);

            score += childState.CurrentEntity.MEMBytesFree / 10000;

            if (goingToLose) // bandage fix to the com doing weird
            {
                score += -1200;
            }
            if (move == MoveData.EndTurn)
            {
                score += -1000;
            }
            else if (move.HandlerTypeCode == gravityAffectedMoveHandler.TypeCode)
            {
                Point targetPos = gravityAffectedMoveHandler.GetPath(move, parentState)[^1];

                if (childState.TryGetTileUnder(targetPos, out Tile? tileUnderTargetPos) && tileUnderTargetPos.Value.GetOccupiedByPlayerIndex() == childState.OtherPlayerIndex)
                {
                    score += 12;
                }

                int siloPlayerIndex = parentState.CurrentPlayerIndex;
                ReadOnlySpan<Point> neighborOffsets =
                [
                    new Point(-1, 0),
                    new Point( 1, 0),
                    new Point( 0,-1),
                    new Point( 0, 1),

                    new Point(-1,-1),
                    new Point(1,-1),
                    new Point(-1,1),
                    new Point(1,1),
                ];

                foreach (Point offset in neighborOffsets)
                {
                    Point neighbor = new Point(targetPos.X + offset.X, targetPos.Y + offset.Y);
                    if (childState.TryGetTileAt(neighbor, out Tile? neighborTile) && neighborTile.Value.GetOccupiedByPlayerIndex() == siloPlayerIndex)
                    {
                        score += 3;
                    }
                }
            }

            return score;
        }
    }
}
