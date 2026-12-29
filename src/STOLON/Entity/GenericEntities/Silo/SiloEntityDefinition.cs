namespace STOLON
{
    public class SiloEntityDefinition : EntityDefinition
    {
        private readonly ITexture2DCollection _textures;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        private readonly DialoguePool _columnDisablePool;
        private readonly DialoguePool _mostlyLosingPool;
        private readonly DialoguePool _multipleWinsPool;
        private readonly DialoguePool _allLosingPool;
        private readonly DialoguePool _singleWinPool;
        private readonly DialoguePool _winPool;
        private readonly DialoguePool _selectPool;
        private readonly DialoguePool _tiePool;
        private readonly DialoguePool _losePool;

        public SiloEntityDefinition(ITexture2DCollection textures, MoveHandlerRegistry moveHandlerRegistry) : base("silo", "Silo", "Sl", textures, "Silo desc", "Silo 28SHA")
        {
            _textures = textures;
            _moveHandlerRegistry = moveHandlerRegistry;

            _columnDisablePool = new DialoguePool("silo.columnDisable")
                .AddMonologue(Name, "Not there.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "Make different choises.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "Pick the other columns.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "You like the other colums more.", importance: 0.2f, weight: 0.5f)
                .AddMonologue(Name, "Less you can do.", importance: 0.2f, weight: 0.2f);

            _mostlyLosingPool = new DialoguePool("silo.mostlyLosing")
                .AddMonologue(Name, "This won't work on me.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "Out.", importance: 0.2f, weight: 0.5f);

            _multipleWinsPool = new DialoguePool("silo.multipleWins")
                .AddMonologue(Name, "*whistles~*", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "I'm good at this.", importance: 0.2f, weight: 1f);

            _allLosingPool = new DialoguePool("silo.allLosing")
                .AddMonologue(Name, "Huh...?", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "Eh...?", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "My eye hurts.", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, "...", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, "I should practise a bit. Probably.", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, ["Locked up for 200 years.", "For this."], importance: 0.2f, weight: 0.1f)
                .AddMonologue(Name, ["You should be locked up for 200 years.", "Because I feel like it."], importance: 0.2f, weight: 0.1f)
                .AddMonologue(Name, ["If this was a battle to the death this would've ended differently.", "Very much so."], importance: 0.2f, weight: 0.1f);

            _singleWinPool = new DialoguePool("silo.singleWin")
                .AddMonologue(Name, ["You should do better next time.", "I mean... thats how it works."], importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "I played this game before you know.", importance: 0.2f, weight: 1f)
                .AddMonologue(Name, "You should practise.", importance: 0.2f, weight: 0.5f)
                .AddMonologue(Name, "Want to help me find my other eye later?", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, "*whistles~*", importance: 0.2f, weight: 0.2f)
                .AddMonologue(Name, ["..", "...", "...I'm letting the silence speak."], importance: 0.2f, weight: 0.1f);

            _winPool = new DialoguePool("silo.win")
                .AddMonologue(Name, "Yay.", importance: 1f, weight: 1f)
                .AddMonologue(Name, "You playing like that was all your doing.", importance: 1f, weight: 0.5f);

            _selectPool = new DialoguePool("silo.select")
                .AddMonologue(Name, "*whistles~*", importance: 1f, weight: 1f);

            _tiePool = new DialoguePool("silo.tie")
                .AddMonologue(Name, "Tie? Bleh.", importance: 1f, weight: 1f);

            _losePool = new DialoguePool("silo.lose")
                .AddMonologue(Name, "...", importance: 1f, weight: 1f);
            //.AddMonologue(Name, "You playing like that was all your doing.", importance: 1f, weight: 0.5f);
            //.AddMonologue(Name, ".", importance: 1f, weight: 0.3f);
        }

        protected override EntityProfile ResolveProfile(ITexture2DCollection textures)
            => new EntityProfile("silo", textures, new Point(245, 180));

        protected override (ConditionalNote[] allocationNotes, ConditionalNote[] abilityNotes) ResolveNotes() // unusued
            => (
            [
                new ConditionalNote(this, "Gains 20% valloc when Deceit is selected.", i => i.Contains("deceit"), ConditionalNotePolarity.Positive),
                new ConditionalNote(this, "Loses 50% valloc when more than 3 entities are selected.", i => i.Count > 3, ConditionalNotePolarity.Negative),
            ],
            [
                new ConditionalNote(this, "If valloc is above 50, gain the abilty to decide where the opponent places their marker. You will not be able to win in one of the 3 moves after.", i => i.GetVirtualAllocation("silo") > 50, ConditionalNotePolarity.Positive),
                new ConditionalNote(this, "If valloc is above 20, gain the abilty to remove oppenent markers from a row, must be normal gravity.", i => i.GetVirtualAllocation("silo") > 20, ConditionalNotePolarity.Positive),
            ]);

        public override int GetVirtualAllocation(EntitySelection info)
            => new AllocationBuilder(info, this)
                .ApplyMultiplierWhen(info.Contains("deceit"), 1.2f)
                .ApplyMultiplierWhen(info.Entries.Count > 3, 0.5f)
                .End();

        public override Entity GetDefaultEntity(MoveProvider? moveProvider)
        {
            return new SiloEntity(this, _textures, _moveHandlerRegistry, moveProvider);
        }

        public override MoveProvider GetDefaultMoveProvider(MoveProviderRegistry moveProviderRegistry)
        {
            return moveProviderRegistry.Get<SiloMoveProvider>();
        }

        public override DialoguePool? GetDialoguePoolOnEvaluate(IEnumerable<EvaluatedMoveData> evaluatedMoves, Entity entity)
        {
            EvaluatedMoveData[] moves = evaluatedMoves.ToArray();

            if (moves.Length == 1 && moves[0].Move == MoveData.EndTurn) return null;

            EvaluatedMoveData picked = EvaluatedMoveData.PickHighestMoveWithScore(moves);

            if (picked.Move.HandlerTypeCode == _moveHandlerRegistry.Get<ColumnDisableMoveHandler>().TypeCode)
                return _columnDisablePool;

            if (Random.Shared.NextBool(0.4))
            {
                return null;
            }

            //if (picked.ChildState.IsTerminal(out int winner))
            //{
            //    Console.WriteLine(winner == picked.ParentState.GetPlayerIndex(entity));
            //    //if ()
            //    //{

            //    //}
            //    return _winPool;
            //}
            //else
            //{
            //    Console.WriteLine("NA");
            //}

            return EvaluatedMoveData.GetSituation(moves) switch
            {
                MoveSituation.MostlyLosing => _mostlyLosingPool,
                MoveSituation.MultipleWins => _multipleWinsPool,
                MoveSituation.AllLosing => _allLosingPool,
                MoveSituation.SingleWin => _singleWinPool,
                _ => null,
            };
        }

        public override DialoguePool? GetDialoguePoolOnTerminalState(BoardState state, Entity entity)
        {
            if (state.IsTerminal(out int winner))
            {
                if (winner == state.GetPlayerIndex(entity))
                {
                    return _winPool;
                }
                else if (winner == -1)
                {
                    return _tiePool;
                }
                else
                {
                    return _losePool;
                }
            }

            return null;
        }

        public override DialoguePool? GetDialoguePoolOnSelect()
        {
            return _selectPool;
        }
    }
}
