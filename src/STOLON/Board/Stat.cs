namespace STOLON
{
    public class Stat
    {
        public string Label { get; }
        public string Content { get; set; }

        public Stat(string label, string content)
        {
            Label = label;
            Content = content;
        }

        public Stat(string label, int content)
        {
            Label = label;
            Content = content.ToString();
        }

        public Stat(string label, bool content)
        {
            Label = label;
            Content = content ? "TRUE" : "FALSE";
        }

        public override string ToString()
        {
            return $"{{Label: {Label}, Content: {Content}}}";
        }

        public static Stat GetReadyStat(string label, bool isReady)
        {
            return new Stat(label, isReady ? "READY" : "NOT READY");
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

                sb.Append(s.Label).Append(": ").Append(s.Content);
            }

            return sb.ToString();
        }
    }
}
