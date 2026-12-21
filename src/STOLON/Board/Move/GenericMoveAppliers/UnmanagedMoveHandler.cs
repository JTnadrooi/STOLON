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
        public override void Apply(BoardState state, Entity performer, in MoveData move)
        {
            throw new InvalidOperationException();
        }

        public override string GetCommand(in MoveData move)
        {
            throw new InvalidOperationException();
        }

        public override void Undo(BoardState state, Entity performer, in MoveData move)
        {
            throw new InvalidOperationException();
        }
    }
}
