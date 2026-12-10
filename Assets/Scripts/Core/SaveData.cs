using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>Coins, best time and the garage, saved on the device with PlayerPrefs.</summary>
    [System.Serializable]
    public class SaveData
    {
        const string Key = "chase-save";

        public int coins;
        public int best;
        public List<string> owned = new List<string> { "sedan" };
        public string car = "sedan";

        public static SaveData Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data.owned == null || data.owned.Count == 0) data.owned = new List<string> { "sedan" };
                if (!data.owned.Contains(data.car)) data.car = data.owned[0];
                return data;
            }
            catch
            {
                return new SaveData();
            }
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
