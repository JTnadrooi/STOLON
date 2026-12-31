namespace STOLON
{
    public record class GetDialoguePoolOnEvaluateContext(Entity Instance, IEnumerable<EvaluatedMoveData> EvaluatedMoves, MoveData Picked);
    public record class GetDialoguePoolOnTerminalStateContext(Entity Instance, BoardState State, Entity? Winner);

    [Dependency(ServiceLifetime.Singleton)]
    public abstract class EntityDefinition : IMipmapped, IEquatable<EntityDefinition>
    {
        /// <summary>
        /// Gets the full/display name of this <see cref="Entity"/>.
        /// </summary>
        public string FullName { get; }

        public EntityProfile Profile { get; }

        public IReadOnlyDictionary<int, Texture2D> Mipmaps => Profile.Mipmaps;

        public string Description { get; }

        /// <summary>
        /// Gets the unique Id of this <see cref="Entity"/>, no capitals.
        /// </summary>
        public string Id { get; }

        public string Name { get; }

        public string SymbolNotation { get; }

        public ConditionalNote[] AbilityNotes { get; }

        public ConditionalNote[] AllocationNotes { get; }

        public EntityDefinition(string id, string name, string symbolNotation, ITexture2DCollection textures, string? description = null, string? fullName = null)
        {
            Id = id;
            Name = name;
            SymbolNotation = symbolNotation;
            FullName = fullName ?? name;
            Description = description ?? string.Empty;

            Profile = ResolveProfile(textures);
            (AllocationNotes, AbilityNotes) = ResolveNotes();
        }

        protected virtual EntityProfile ResolveProfile(ITexture2DCollection textures)
            => new EntityProfile(Id, textures);

        protected virtual (ConditionalNote[] allocationNotes, ConditionalNote[] abilityNotes) ResolveNotes()
            => (Array.Empty<ConditionalNote>(), Array.Empty<ConditionalNote>());

        public bool Equals(EntityDefinition? other) => other is not null && other.Id == Id;

        public virtual int GetVirtualAllocation(EntitySelection info)
            => info.GetAllocation(Id);

        public abstract Entity CreateDefaultEntity(MoveProvider? moveProvider);
        public abstract MoveProvider GetDefaultMoveProvider(MoveProviderRegistry moveProviderRegistry);

        public Entity CreateDefaultEntityWithDefaultMoveProvider(MoveProviderRegistry moveProviderRegistry)
        {
            return CreateDefaultEntity(GetDefaultMoveProvider(moveProviderRegistry));
        }

        public virtual DialoguePool? GetDialoguePoolOnEvaluate(GetDialoguePoolOnEvaluateContext context) => null;

        public virtual DialoguePool? GetDialoguePoolOnTerminalState(GetDialoguePoolOnTerminalStateContext context) => null;

        public virtual DialoguePool? GetDialoguePoolOnSelect() => null;
    }
}
