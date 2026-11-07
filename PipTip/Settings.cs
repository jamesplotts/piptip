using System;
using System.IO;
using UnityEngine;

namespace PipTip
{
    // PipTip.json in the mod folder. The game's mod loader has no settings screen, so the
    // file is written with the defaults on first load for players to edit (then restart).
    [Serializable]
    internal sealed class Settings
    {
        private const string FileName = "PipTip.json";

        // The extra lines on the floating car tags (Tab). Off leaves the game's own tags alone.
        public bool richTags = true;
        public bool tagSpeed = true;
        public bool tagCondition = true;
        // Wheel oil % on every tag, even when it's fine; "Needs oil" shows either way.
        public bool tagOil = true;
        // "Needs oil" under this percent.
        public int needsOilPercent = 15;
        public bool tagLoad = true;
        public bool tagPassengers = true;
        // An engine's AE mode (or Manual) and its crew.
        public bool tagEngineCrew = true;
        // mpg for diesels, coal and water per mile for steam, from the miles run since the last fill-up.
        public bool tagFuelEconomy = true;
        // Derailed, hotbox, needs oil, handbrake, worn.
        public bool tagIssues = true;

        public static Settings Current { get; private set; } = new Settings();

        public static void Load(string modDirectory)
        {
            string path = Path.Combine(modDirectory, FileName);
            try
            {
                if (File.Exists(path))
                    Current = JsonUtility.FromJson<Settings>(File.ReadAllText(path)) ?? new Settings();
                // Rewrite it so settings added in newer versions show up in the file.
                File.WriteAllText(path, JsonUtility.ToJson(Current, true));
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Error("PipTip: couldn't read " + path + ", using the defaults: " + ex.Message);
                Current = new Settings();
            }
        }
    }
}
