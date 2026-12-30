using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace STOLON
{
    public sealed class DialogueChain
    {
        public ImmutableArray<DialogueEntry> Entries { get; }

        public bool IsMonologue { get; }

        /// <summary>
        /// Gets the importance of the <see cref="DialogueChain"/>.<br/>
        /// Lower values will require a longer time since the previous dialogue before this one will be playable.<br/>
        /// 0 = Requires the full <see cref="DialogueManager.BaseGapMs"/>.<br/>
        /// 1 = Always plays.
        /// </summary>
        public float Importance { get; }

        /// <summary>
        /// Gets the id used for repeat tracking.
        /// </summary>
        public string Id { get; }

        public int EstimatedDurationMs { get; }

        /// <param name="id">Defaults to content hash.</param>
        public DialogueChain(IEnumerable<DialogueEntry> entries, float importance = 0.5f, string? id = null)
        {
            Entries = entries.ToImmutableArray();
            IsMonologue = Entries.Length == 0 || Entries.All(e => e.Name == Entries[0].Name);
            Importance = Math.Clamp(importance, 0f, 1f);
            Id = id ?? ComputeContentId(Entries);

            int estimatedDuration = 0;
            foreach (DialogueEntry e in Entries)
                estimatedDuration += e.Text.Length * Textframe.MsPerCharacter + Textframe.PostEntryMs;
            EstimatedDurationMs = estimatedDuration;
        }

        private static string ComputeContentId(ImmutableArray<DialogueEntry> entries)
        {
            StringBuilder sb = new StringBuilder();
            foreach (DialogueEntry e in entries)
            {
                sb.Append(e.Name).Append('\u001f');
                sb.Append(e.Text).Append('\u001e');
            }
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
            return Convert.ToHexString(hash.AsSpan(0, 8));
        }

        public static DialogueChain GetMonologue(string name, float importance, params string[] entryTexts)
            => new DialogueChain(entryTexts.Select(t => new DialogueEntry(name, t)), importance);

        public override string ToString()
        {
            return $"{{Entries: [{Entries.ToJoinedString(", ")}], Importance: {Importance}}}";
        }
    }
}