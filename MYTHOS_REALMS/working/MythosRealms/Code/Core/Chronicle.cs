using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// A small rolling log of notable events (guild founded, legendary item forged, dungeon cleared...).
    /// Shown in the Chronicle window. Session-only by design: it is a news feed, not save data.
    /// </summary>
    public static class Chronicle
    {
        public const int Capacity = 120;
        private static readonly LinkedList<string> _entries = new LinkedList<string>();

        public static IEnumerable<string> Entries { get { return _entries; } }
        public static int Count { get { return _entries.Count; } }

        public static void Add(string pText)
        {
            if (string.IsNullOrEmpty(pText)) return;
            string line = "Y" + Mfe.CurrentYear + "  " + pText;
            _entries.AddFirst(line);
            while (_entries.Count > Capacity) _entries.RemoveLast();
        }

        public static void Clear() { _entries.Clear(); }
    }
}
