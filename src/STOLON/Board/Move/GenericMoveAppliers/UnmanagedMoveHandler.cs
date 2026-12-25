using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    // basically just exists so MoveData.ToString(moveHandlerRegistry) is less errorprone
    // might just have some custom logic there instead of this though
    public class UnmanagedMoveHandler : MoveHandler
    {
        public override Point? Apply(BoardState state, Entity performer, in MoveData move)
        {
            throw new InvalidOperationException("Move unmanaged by any movehandler, behavior logic is embedded in boardstate.");
        }

        public override string GetCommand(in MoveData move)
        {
            throw new InvalidOperationException("Move unmanaged by any movehandler, behavior logic is embedded in boardstate.");
        }

        public override void Undo(BoardState state, Entity performer, in MoveData move)
        {
            throw new InvalidOperationException();
        }
    }
}
