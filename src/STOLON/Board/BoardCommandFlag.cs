using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class BoardCommandFlag : CommandFlag
    {
        public BoardWindow BoardWindow { get; }

        public override bool IsWeak => false;

        public BoardCommandFlag(BoardWindow boardWindow, Entity targetEntity)
        {
            BoardWindow = boardWindow;
        }

        public bool IsCurrentEntityUserControlled => BoardWindow.Board.State.CurrentEntity.MoveProvider is UserMoveProvider;
    }
}
