namespace STOLON
{
    public class SiloEntity : Entity
    {
        public int LastAbilityUse = -1;
        private readonly ITexture2DCollection _textures;
        private readonly MoveHandlerRegistry _moveHandlerRegistry;

        public SiloEntity(EntityDefinition definition, ITexture2DCollection textures, MoveHandlerRegistry moveHandlerRegistry, MoveProvider? moveProvider) : base(definition, moveProvider)
        {
            _textures = textures;
            _moveHandlerRegistry = moveHandlerRegistry;

            MEMBytesCapacity = 128_000; // 128kB
            MEMTurnClearAmount = 35_000; // 35kB
        }

        public override bool HasWon(BoardState state, Point? origin = null)
        {
            if (origin.HasValue)
            {
                return state.SearchForAt(SearchTarget.GetDefaultTargets(), origin.Value, state.GetPlayerIndex(this));
            }
            else
            {
                return state.SearchFor(SearchTarget.GetDefaultTargets(), state.GetPlayerIndex(this));
            }
            //return state.SearchForAt(SearchTarget.GetDefaultTargets(), state.GetPlayerIndex(this));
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

        // not really any pattern/searchtarget created during this being false still counts when this is true
        // should add a "cannotwinusingthistile" attr
        private bool IsWinOnCurrentTurnAllowed(BoardState state)
        {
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
