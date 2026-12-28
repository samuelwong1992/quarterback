using System;
using System.IO;
using UnityEngine;

namespace Quarterback
{
    // Save only a completed league transition. Keep the previous generation until
    // the replacement has been written, closed and moved into place.
    static class CareerStorage
    {
        [Serializable]
        sealed class Legacy
        {
            public int TeamIndex,Season,Games,Victories,Titles,Touchdowns,Picks,Attempts,Completions;
            public float Yards;
            public bool Finished;
        }

        static string FileName(int slot) => Path.Combine(Application.persistentDataPath,$"qb-career-{slot+1}.json");

        public static void Save(int slot,Career career)
        {
            string path=FileName(slot);
            if (!career.IsValidSave()) throw new InvalidDataException("Invalid career state");
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(career));
            if (File.Exists(path))
            {
                if (File.Exists(path+".bak")) File.Delete(path+".bak");
                File.Move(path,path+".bak");
            }
            File.Move(path+".tmp",path);
        }

        public static Career Load(int slot)
        {
            string path=FileName(slot);
            foreach (string source in new[]{path,path+".tmp",path+".bak"})
            {
                if (!File.Exists(source)) continue;
                try
                {
                    var c=JsonUtility.FromJson<Career>(File.ReadAllText(source));
                    if (c!=null && c.Version>2) throw new NotSupportedException("Save requires a newer version");
                    // Older saves stored Touch in the eighth slot.
                    if (c?.Version==2 && c.Skills?.Length==8)
                    {
                        c.Skills[6]=c.Skills[7];
                        Array.Resize(ref c.Skills,Career.Attributes.Length);
                    }
                    if (c!=null && c.IsValidSave())
                    {
                        if (source!=path)
                        {
                            File.Copy(source,path,true);
                            if (source==path+".tmp") File.Delete(source);
                        }
                        return c;
                    }
                }
                catch (NotSupportedException) { throw; }
                catch (Exception e) { Debug.LogWarning(e.Message); }
            }
            if (File.Exists(path) || File.Exists(path+".bak")) throw new InvalidDataException("Unreadable career");
            if (slot!=0 || !PlayerPrefs.HasKey("Career1")) return null;
            var old=JsonUtility.FromJson<Legacy>(PlayerPrefs.GetString("Career1"));
            if (old.TeamIndex<0) return null;
            var imported = new Career { Name="Veteran", Season=Math.Max(1,old.Season+(old.Finished ? 1 : 0)),
                Games=old.Games, Victories=old.Victories, Titles=old.Titles, Last="Legacy totals imported",
                Total=new Passing { Yards=old.Yards, Touchdowns=old.Touchdowns, Picks=old.Picks,
                    Attempts=old.Attempts, Completions=old.Completions } };
            imported.Sign(old.TeamIndex);
            Save(slot,imported);
            return imported;
        }
    }
}
