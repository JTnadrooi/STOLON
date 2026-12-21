namespace STOLON
{
    public class SiloEntityDefinition : EntityDefinition
    {
        private readonly ITexture2DCollection _textures;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public SiloEntityDefinition(ITexture2DCollection textures, MoveHandlerRegistry moveHandlerRegistry) : base("silo", "Silo", "Sl", textures, "Silo desc", "Silo 28SHA")
        {
            _textures = textures;
            _moveHandlerRegistry = moveHandlerRegistry;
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

        public override Entity GetDefaultEntity(IMoveProvider moveProvider)
        {
            return new SiloEntity(this, _textures, _moveHandlerRegistry, moveProvider);
        }
    }

    public class SiloEntity : Entity
    {
        public int LastAbilityUse = -1;
        private readonly ITexture2DCollection _textures;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public SiloEntity(EntityDefinition definition, ITexture2DCollection textures, MoveHandlerRegistry moveHandlerRegistry, IMoveProvider moveProvider) : base(definition, moveProvider)
        {
            _textures = textures;
            _moveHandlerRegistry = moveHandlerRegistry;

            MEMBytesCapacity = 128 * 1000; // 128kB
            MEMTurnClearAmount = 35 * 1000; // 35kB
        }

        public override bool HasWon(BoardState state)
        {
            //return state.SearchFor(SearchTarget.GetDefaultTargets(), state.GetPlayerIndex(this));
            return IsWinOnCurrentTurnAllowed(state) && state.SearchFor(SearchTarget.GetDefaultTargets(), state.GetPlayerIndex(this));
        }

        public override int GetAvailableMoves(BoardState state, Span<MoveData> buffer)
        {
            GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();
            ColumnDisableMoveHandler columnDisableMoveHandler = _moveHandlerRegistry.Get<ColumnDisableMoveHandler>();

            int count = gravityAffectedMoveHandler.GetMoves(state, this, buffer);

            if (MEMBytesFree > ColumnDisableMoveHandler.MEMBytesRequired)
            {
                for (int i = 0; i < state.Dimensions.X; i++)
                {
                    buffer[count++] = columnDisableMoveHandler.CreateForRow(i);
                }
            }

            buffer[count++] = MoveData.EndTurn;

            return count;
        }

        private bool IsWinOnCurrentTurnAllowed(BoardState state)
        {
            // works but not really any pattern/searchtarget created during this being false still counts when this is true
            // should add a "cannotwinusingthistile" attr
            return LastAbilityUse != state.CurrentTurnIndex - state.PlayerCount;
        }

        public override Stat[] GetStats(BoardState state)
        {
            return [
                Stat.CreateReady("Abilty", MEMBytesFree > ColumnDisableMoveHandler.MEMBytesRequired),
                new Stat("Winnable turn",  IsWinOnCurrentTurnAllowed(state)),
            ];
        }

        public override void OnMove(BoardState state, MoveData move)
        {
            if (move.HandlerTypeCode == _moveHandlerRegistry.Get<ColumnDisableMoveHandler>().TypeCode)
            {
                Console.WriteLine("Not there.");
            }
        }

        public override Entity NodeCopy()
        {
            SiloEntity copy = new SiloEntity(Definition, _textures, _moveHandlerRegistry, MoveProvider);
            copy.LastAbilityUse = LastAbilityUse;
            copy.LastGravityMoveTurn = LastGravityMoveTurn;
            copy.MEMBytesUsed = MEMBytesUsed;
            return copy;
        }
    }
}
