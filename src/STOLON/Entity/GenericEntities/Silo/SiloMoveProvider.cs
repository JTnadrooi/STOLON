using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public class SiloMoveProvider : NegamaxMoveProvider
    {
        public override string Id => _siloDefinition.Id;

        private readonly SiloEntityDefinition _siloDefinition;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public SiloMoveProvider(MoveHandlerRegistry moveHandlerRegistry, SiloEntityDefinition siloDefinition) : base(moveHandlerRegistry)
        {
            _siloDefinition = siloDefinition;
            _moveHandlerRegistry = moveHandlerRegistry;
        }

        //protected override int Evaluate(EvaluatedMoveData move, BoardState postApplyState)
        //{
        //    return base.Evaluate(move, postApplyState);
        //}

        //protected override int Evaluate(BoardState state)
        //{
        //    //return 10;
        //    //return state.CurrentEntity.MEMBytesFree;
        //    return state.CurrentEntity == state.Player2 ? state.CurrentEntity.MEMBytesFree : -state.CurrentEntity.MEMBytesFree;
        //}

        protected override int DeepEvaluate(EvaluatedMoveData evaluatedMoveData)
        {
            int score = evaluatedMoveData.Score;
            ColumnDisableMoveHandler columnDisableMoveHandler = _moveHandlerRegistry.Get<ColumnDisableMoveHandler>();
            GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();

            BoardState childState = evaluatedMoveData.ChildState;
            BoardState parentState = evaluatedMoveData.ParentState;
            MoveData move = evaluatedMoveData.Move;
            bool goingToLose = evaluatedMoveData.ChildState.HasImmediateWin(evaluatedMoveData.ChildState.Player1, _moveHandlerRegistry);

            score += childState.CurrentEntity.MEMBytesFree / 10000;

            if (goingToLose)
            {
                score += -1200;
            }
            if (move == MoveData.EndTurn)
            {
                score += -1000;
            }
            else if (move.HandlerTypeCode == columnDisableMoveHandler.TypeCode)
            {
                score += -1500;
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