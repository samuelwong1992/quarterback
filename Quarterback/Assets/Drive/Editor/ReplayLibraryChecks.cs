using System.IO;
using UnityEngine;

namespace Quarterback
{
    public static class ReplayLibraryChecks
    {
        // Exercise Unity's actual TextAsset importer and JsonUtility on both libraries.
        public static void Run()
        {
            Check(null);
            var local = Path.Combine(Application.dataPath,"..","ReplayLibrary");
            if (File.Exists(Path.Combine(local,"index.json"))) Check(local);
        }

        internal static void Check(string root)
        {
            string Read(string name) => DriveController.LoadGameData(root,name);
            var catalog = JsonUtility.FromJson<ReplayLibrary>(Read("index"));
            if (!catalog.Valid()) throw new InvalidDataException("Invalid game index");
            int count = 0;
            foreach (var game in catalog.games)
            {
                var pack = JsonUtility.FromJson<ReplayGameFile>(Read(game.id));
                if (!pack.Valid(game)) throw new InvalidDataException(game.id);
                count += pack.plays.Length;
            }
            Debug.Log($"Loaded {count} plays across {catalog.games.Length} games.");
        }
    }
}
