using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class DialogueEntry
    {
        public string Text { get; }

        public string Name { get; }

        public DialogueEntry(string name, string text)
        {
            Text = text;
            Name = name;
        }
    }
}
