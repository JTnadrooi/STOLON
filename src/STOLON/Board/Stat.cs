namespace STOLON
{
    public class Stat
    {
        public string? Label { get; }
        public string Content { get; set; }

        public Stat(string label, int content) : this(label, content.ToString()) { }
        public Stat(string label, bool content) : this(label, content ? "TRUE" : "FALSE") { }

        public Stat(string content)
        {
            Label = null;
            Content = content;
        }

        public Stat(string label, string content)
        {
            Label = label;
            Content = content;
        }

        public override string ToString()
        {
            return $"{{Label: {Label ?? "NULL"}, Content: {Content}}}";
        }

        public static Stat CreateReady(string label, bool isReady)
        {
            return new Stat(label, isReady ? "READY" : "NOT READY");
        }

        public static Stat CreateDivider(int length = 5)
        {
            return new Stat(new string('-', length));
        }

        public static Stat CreateTitle(string title)
        {
            return new Stat(title);
        }
    }

    public static class Stats
    {
        public static string Compile(ReadOnlySpan<Stat> stats)
        {
            StringBuilder sb = new StringBuilder();
            bool first = true;

            foreach (Stat s in stats)
            {
                if (!first) sb.Append('\n');
                first = false;

                if (s.Label is null)
                {
                    sb.Append(s.Content);
                }
                else
                {
                    sb.Append(s.Label);
                    sb.Append(": ");
                    sb.Append(s.Content);
                }
            }

            return sb.ToString();
        }
    }
}
