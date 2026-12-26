using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Upgrade levels bought for one car.</summary>
    [System.Serializable]
    public class CarUpgrades
    {
        public string car;
        public int speed, handling, armor;
    }

    /// <summary>Coins, best time, the garage, today's missions and settings, saved on the device with PlayerPrefs.</summary>
    [System.Serializable]
    public class SaveData
    {
        const string Key = "chase-save";

        public int coins;
        public int best;
        public List<string> owned = new List<string> { "sedan" };
        public string car = "sedan";
        public List<CarUpgrades> upgrades = new List<CarUpgrades>();

        // daily missions (see Missions.cs)
        public string missionDay = "";
        public List<int> missionKinds = new List<int>(), missionTargets = new List<int>(), missionProgress = new List<int>();
        public List<bool> missionDone = new List<bool>();

        public List<int> topRuns = new List<int>(); // the five longest runs on this phone

        public int xp; // experience: sets the player's rank (see Ranks.cs)

        // today's daily challenge (see Daily.cs)
        public string dailyDay = "";
        public int dailyBest;
        public bool dailyDone;

        public bool tutorialDone;
        public List<string> hintsSeen = new List<string>(); // first-time hint cards already shown (see GameManager.Hint)
        public int tutorialSeen; // the Tutorial.Version last finished or skipped; 0 runs the tutorial (see WhatsNew)
        public List<RunStats> runLog = new List<RunStats>(); // the last RunStats.Keep runs, for tuning (stays on the device)
        public string paint = Paints.Stock;                     // the paint every car wears (see Core/Paints.cs)
        public List<string> paintsOwned = new List<string>();
        public int whatsNewSeen; // the WhatsNew.Version whose card was last shown (or skipped by doing the tutorial)
        public bool muted;
        public bool noAds; // bought "Remove ads": no interstitials (rewarded ads stay optional)
        public string language = "";

        public CarUpgrades UpgradesFor(string carId)
        {
            foreach (var u in upgrades) if (u.car == carId) return u;
            var created = new CarUpgrades { car = carId };
            upgrades.Add(created);
            return created;
        }

        /// <summary>Adds a run to the top five. Returns its place (1-5), or 0 if it did not make it.</summary>
        public int AddRun(int seconds)
        {
            if (seconds <= 0) return 0;
            topRuns.Add(seconds);
            topRuns.Sort((a, b) => b.CompareTo(a));
            if (topRuns.Count > 5) topRuns.RemoveRange(5, topRuns.Count - 5);
            int place = topRuns.IndexOf(seconds) + 1;
            Save();
            return place;
        }

        public static SaveData Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data.owned == null || data.owned.Count == 0) data.owned = new List<string> { "sedan" };
                if (!data.owned.Contains(data.car)) data.car = data.owned[0];
                data.upgrades ??= new List<CarUpgrades>();
                data.missionKinds ??= new List<int>();
                data.missionTargets ??= new List<int>();
                data.missionProgress ??= new List<int>();
                data.missionDone ??= new List<bool>();
                data.topRuns ??= new List<int>();
                data.hintsSeen ??= new List<string>();
                return data;
            }
            catch
            {
                return new SaveData();
            }
        }

        /// <summary>Set while the frame rate is measured, so a test drive never touches the player's progress.</summary>
        public static bool Frozen;

        public void Save()
        {
            if (Frozen) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
