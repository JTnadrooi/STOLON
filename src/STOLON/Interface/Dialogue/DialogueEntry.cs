using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class DialogueEntry
    {
        public string Text { get; }

        public string Name { get; }

        /// <summary>
        /// The milliseconds the <see cref="DialogueEntry"/> stagnates after all the <see cref="Text"/> is displayed.
        /// </summary>
        public int PostMilliseconds { get; }

        public DialogueEntry(string name, string text, int postMs = Textframe.PostReadMilliseconds)
        {
            Text = text;
            Name = name;
            PostMilliseconds = postMs;
        }
    }
}
