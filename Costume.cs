using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace BD2CutsceneViewer
{
    internal class Costume
    {
        internal int Id { get; }
        internal string Character { get; }
        internal string Name { get; }

        internal Costume(int id, string character,  string name)
        {
            Id = id;
            Character = character;
            Name = name;
        }

        internal bool Matches(string query)
        {
            if (Id.ToString().IndexOf(query,
                StringComparison.OrdinalIgnoreCase) >= 0
                || Character.IndexOf(query,
                StringComparison.OrdinalIgnoreCase) >= 0
                || Name.IndexOf(query,
                StringComparison.OrdinalIgnoreCase) >= 0
                )
                return true;
            return false;
        }

        internal static List<Costume> Load(string path, out int skipped)
        {
            List<Costume> costumes = new List<Costume>();
            string json = File.ReadAllText(path);
            JArray rows = JArray.Parse(json);
            skipped = 0;
            foreach (var row in rows)
            {
                var entry = row as JObject;
                string character = (entry?["charName"] as JValue)?.Value as string;
                string name = (entry?["costumeName"] as JValue)?.Value as string;
                if (!int.TryParse(entry?["id"]?.ToString(), out int id) || id <= 0
                    || string.IsNullOrWhiteSpace(character) || string.IsNullOrWhiteSpace(name))
                {
                    skipped++;
                    continue;
                }
                costumes.Add(new Costume(id, character, name));
            }
            return costumes;
        }
    }
}
