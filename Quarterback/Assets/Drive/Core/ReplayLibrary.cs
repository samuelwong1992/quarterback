using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Quarterback
{
    [Serializable]
    public sealed class ReplayGame
    {
        public string id, title, context;
        public int category, count, total;
    }

    [Serializable]
    public sealed class ReplayLibrary
    {
        public ReplayGame[] games;
        public static readonly string[] Categories =
            { "SUPER BOWLS", "CONF. FINALS", "PLAYOFF CLASSICS", "REGULAR SEASON" };

        public bool Valid()
        {
            if (games == null || games.Length == 0) return false;
            var seen = new HashSet<string>();
            foreach (var g in games)
                if (g == null || string.IsNullOrEmpty(g.id) || !seen.Add(g.id) ||
                    !System.Text.RegularExpressions.Regex.IsMatch(g.id, @"^[0-9]{4}_[0-9]{2}_[A-Z]{2,3}_[A-Z]{2,3}$") ||
                    string.IsNullOrEmpty(g.title) || string.IsNullOrEmpty(g.context) ||
                    g.category < 0 || g.category >= Categories.Length || g.count < 1 || g.total < g.count)
                    return false;
            return true;
        }

        public static string Unpack(byte[] bytes)
        {
            using var input = new MemoryStream(bytes);
            using var stream = new GZipStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }

    [Serializable]
    public sealed class ReplayGameFile
    {
        public ReplayClip[] plays;

        public bool Valid(ReplayGame entry)
        {
            if (plays == null || plays.Length != entry.count) return false;
            var ids = new HashSet<string>();
            foreach (var p in plays)
                if (p == null || !p.Valid() || p.gameId != entry.id || !ids.Add(p.playId) ||
                    p.target > 5 || p.Offense == null || p.Defense == null || p.Offense == p.Defense)
                    return false;
            return true;
        }
    }
}
