using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class GoldsilkEntityDefinition : EntityDefinition
    {
        private readonly ITexture2DCollection _textures;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        private readonly DialoguePool _mostlyLosingPool;
        private readonly DialoguePool _multipleWinsPool;
        private readonly DialoguePool _allLosingPool;
        private readonly DialoguePool _singleWinPool;
        private readonly DialoguePool _winPool;
        private readonly DialoguePool _selectPool;
        private readonly DialoguePool _tiePool;
        private readonly DialoguePool _losePool;

        public GoldsilkEntityDefinition(ITexture2DCollection textures, MoveHandlerRegistry moveHandlerRegistry) : base(
            "goldsilk",
            "Goldsilk",
            "Gs",
            textures,
            "Hates the player. Has no abilities.",
            "Goldsilk")
        {
            _textures = textures;
            _moveHandlerRegistry = moveHandlerRegistry;

            _mostlyLosingPool = new DialoguePool("goldsilk.mostlyLosing")
                .AddMonologue(Name, "Try or whatever.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "I'm not losing this.", importance: 0.2f, weight: 0.5f);

            _multipleWinsPool = new DialoguePool("goldsilk.multipleWins")
                .AddMonologue(Name, "...Heh.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, ["Had nothing to worry.", "Me."], importance: 0.2f, weight: 1f)
                .AddMonologue(Name, ["You played well.", "...Fax told me to be nicer but I just can't do it.", "You played horrible."], importance: 0.2f, weight: 0.5f);

            _allLosingPool = new DialoguePool("goldsilk.allLosing")
                .AddMonologue(Name, "Wait. Wait. Wait.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, ["Sorry, I got distracted.", "What was happening again hm?"], importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "...", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, "...This is not fair at all...", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, "I hate being abilityless.", importance: 0.2f, weight: 0.15f);

            _singleWinPool = new DialoguePool("goldsilk.singleWin")
                .AddMonologue(Name, "You should really do better next time.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "You. Practice.", importance: 0.2f, weight: 0.5f)
                .AddMonologue(Name, ["Pfft.", "That was bad."], importance: 0.2f, weight: 0.2f);

            _winPool = new DialoguePool("goldsilk.win")
                .AddMonologue(Name, "That's gold.", importance: 1f, weight: 1f)
                .AddMonologue(Name, ["I'm not going to explain the game to you.", "...Ask someone."], importance: 1f, weight: 1f)
                //.AddMonologue(Name, "This is four in a row not four scattered on the grid.", importance: 1f, weight: 1f)
                .AddMonologue(Name, "Winning is fun.", importance: 1f, weight: 0.5f);

            _selectPool = new DialoguePool("goldsilk.select")
                .AddMonologue(Name, "What?", importance: 1f, weight: 1f)
                .AddMonologue(Name, "Why me.", importance: 1f, weight: 1f);

            _tiePool = new DialoguePool("goldsilk.tie")
                .AddMonologue(Name, "Whatever.", importance: 1f, weight: 1f);

            _losePool = new DialoguePool("goldsilk.lose")
                .AddMonologue(Name, ["I... uhm...", "W-whatever."], importance: 1f, weight: 1f)
                .AddMonologue(Name, "This never happens", importance: 1f, weight: 1f);
            //.AddMonologue(Name, "You playing like that was all your doing.", importance: 1f, weight: 0.5f);
            //.AddMonologue(Name, ".", importance: 1f, weight: 0.3f);
        }

        protected override EntityProfile ResolveProfile(ITexture2DCollection textures)
            => new EntityProfile("goldsilk", textures, new Point(245, 180));

        public override Entity CreateDefaultEntity(MoveProvider? moveProvider)
        {
            return new GoldsilkEntity(this, _moveHandlerRegistry, moveProvider);
        }

        public override MoveProvider GetDefaultMoveProvider(MoveProviderRegistry moveProviderRegistry)
        {
            return moveProviderRegistry.Get<GoldsilkMoveProvider>();
        }

        public override DialoguePool? GetDialoguePoolOnEvaluate(GetDialoguePoolOnEvaluateContext context)
        {
            EvaluatedMoveData[] moves = context.EvaluatedMoves.ToArray();

            if (moves.Length == 1 && moves[0].Move == MoveData.EndTurn) return null;

            return EvaluatedMoveData.GetSituation(moves) switch
            {
                MoveSituation.MostlyLosing => _mostlyLosingPool,
                MoveSituation.MultipleWins => _multipleWinsPool,
                MoveSituation.AllLosing => _allLosingPool,
                MoveSituation.SingleWin => _singleWinPool,
                _ => null,
            };
        }

        public override DialoguePool? GetDialoguePoolOnTerminalState(GetDialoguePoolOnTerminalStateContext context)
        {
            if (context.Winner == context.Instance)
            {
                return _winPool;
            }
            else if (context.Winner is null)
            {
                return _tiePool;
            }
            else
            {
                return _losePool;
            }
        }

        public override DialoguePool? GetDialoguePoolOnSelect()
        {
            return _selectPool;
        }
    }
}
