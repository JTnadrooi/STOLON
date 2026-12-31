using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class GoldsilkEntity : Entity
    {
        public int LastAbilityUse = -1;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public GoldsilkEntity(EntityDefinition definition, MoveHandlerRegistry moveHandlerRegistry, MoveProvider? moveProvider) : base(definition, moveProvider)
        {
            _moveHandlerRegistry = moveHandlerRegistry;

            MEMBytesCapacity = 32_000;
            MEMTurnClearAmount = 20_000;
        }

        public override ReadOnlySpan<SearchTarget> GetSearchTargets(BoardState state)
        {
            return SearchTarget.GetDefaultTargets();
        }

        public override int GetAvailableMoves(BoardState state, Span<MoveData> buffer)
        {
            GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();

            int count = gravityAffectedMoveHandler.GetMoves(state, this, buffer);

            buffer[count++] = MoveData.EndTurn;

            return count;
        }

        public override Stat[] GetStats(BoardState state)
        {
            return Array.Empty<Stat>();
        }

        public override Entity NodeCopy()
        {
            GoldsilkEntity copy = new GoldsilkEntity(Definition, _moveHandlerRegistry, MoveProvider);
            copy.LastGravityMoveTurn = LastGravityMoveTurn;
            copy.MEMBytesUsed = MEMBytesUsed;
            return copy;
        }
    }
}
