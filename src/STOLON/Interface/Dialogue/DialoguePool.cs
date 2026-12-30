namespace STOLON
{
    public sealed class DialoguePool
    {
        private readonly struct Entry
        {
            public readonly DialogueChain Chain;
            public readonly float Weight;
            public Entry(DialogueChain chain, float weight)
            {
                Chain = chain;
                Weight = weight;
            }
        }

        public string Id { get; }
        public int Count => _entries.Count;

        private readonly List<Entry> _entries = new List<Entry>();

        public DialoguePool(string id)
        {
            Id = id;
        }

        public DialoguePool Add(DialogueChain chain, float weight = 1f)
        {
            if (weight <= 0f) throw new ArgumentOutOfRangeException(nameof(weight));
            _entries.Add(new Entry(chain, weight));
            return this;
        }

        public DialoguePool AddMonologue(string name, string text, float importance = 0.5f, float weight = 1f)
        {
            return AddMonologue(name, [text], importance, weight);
        }

        public DialoguePool AddMonologue(string name, string[] entryTexts, float importance = 0.5f, float weight = 1f)
        {
            if (entryTexts.Length == 0)
                throw new ArgumentException("Need at least one entry text.", nameof(entryTexts));

            DialogueChain chain = new DialogueChain(entryTexts.Select(t => new DialogueEntry(name, t)), importance: importance);
            return Add(chain, weight);
        }

        /// <summary>
        /// Picks a weighted random chain that the manager allows right now, or null. If possible, avoids returning the same chain that was just played (only falls back to it when it's the sole eligible option).
        /// </summary>
        public DialogueChain? Pick(DialogueManager dialogueManager)
        {
            Console.WriteLine($"picking dailoguechain from dialoguepool with id '{Id}'...");

            List<Entry> eligible = new List<Entry>();
            foreach (Entry e in _entries)
                if (dialogueManager.CanPlay(e.Chain))
                    eligible.Add(e);

            if (eligible.Count == 0)
            {
                Console.WriteLine($"found no eligible entries.");
                return null;
            }

            // prevent back-to-back by dropping the last-played chain if we still have options
            if (dialogueManager.LastPlayedChainId is not null && eligible.Count > 1)
            {
                List<Entry> withoutLast = eligible.FindAll(e => e.Chain.Id != dialogueManager.LastPlayedChainId);
                if (withoutLast.Count > 0)
                    eligible = withoutLast;
            }

            Console.WriteLine($"found {eligible.Count} entries.");
            return Random.Shared.PickWeightedFrom(eligible.Select(e => (e.Weight, e.Chain)));
        }
    }
}