using System.Collections.Generic;

namespace Chase
{
    /// <summary>All the game's on-screen words (English only).</summary>
    public static class Loc
    {
        static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            ["title"] = "CHASE",
            ["subtitle"] = "Survive. Make the cops crash.",
            ["best"] = "Best {0}s",
            ["coins"] = "{0} coins",
            ["garage"] = "GARAGE",
            ["drive"] = "DRIVE",
            ["missions"] = "DAILY MISSIONS",
            ["selected"] = "SELECTED",
            ["carline"] = "speed {0} · {1} lives",
            ["need"] = "You need {0} more coins",
            ["up_speed"] = "Speed",
            ["up_handling"] = "Handling",
            ["up_armor"] = "Armor",
            ["max"] = "MAX",
            ["busted"] = "BUSTED!",
            ["overstats"] = "{0}s survived      {1} coins      best {2}s",
            ["newbest"] = "NEW BEST!",
            ["continue"] = "CONTINUE · watch ad",
            ["newrun"] = "New run",
            ["toGarage"] = "Garage",
            ["ad"] = "A rewarded ad plays here (simulated)",
            ["adBreak"] = "Ad break (simulated)",
            ["getReady"] = "GET READY",
            ["paused"] = "PAUSED",
            ["resume"] = "Resume",
            ["quit"] = "Quit to garage",
            ["wanted"] = "WANTED",
            ["tapLeft"] = "TAP HERE\nTO TURN LEFT",
            ["tapRight"] = "TAP HERE\nTO TURN RIGHT",
            ["closeCall"] = "CLOSE CALL +{0}",
            ["crash"] = "CRASH +{0}",
            ["combo"] = "COMBO x{0}  +{1}",
            ["nitro"] = "NITRO",
            ["shield"] = "SHIELD",
            ["magnet"] = "MAGNET",
            ["missionDone"] = "MISSION DONE +{0}",
            ["spotted"] = "SPOTTED!",
            ["roadblock"] = "ROADBLOCK!",
            ["swatHit"] = "SWAT! -2",
            ["car_sedan"] = "Sedan",
            ["car_sport"] = "Sport",
            ["car_van"] = "Van",
            ["car_turbo"] = "Turbo Taxi",
            ["topRuns"] = "TOP RUNS",
            ["helicopter"] = "HELICOPTER!",
            ["upgrades"] = "UPGRADES",
            ["m_crash"] = "Crash {0} police cars",
            ["m_survive"] = "Survive {0}s in one run",
            ["m_coins"] = "Collect {0} coins",
            ["m_near"] = "{0} close calls",
            ["m_power"] = "Grab {0} power-ups",
            ["m_heist"] = "Deliver {0} heists",
            ["loot"] = "LOOT +{0}  ·  DELIVER IT!",
            ["heistDone"] = "HEIST DONE +{0}",
            ["goalHeist"] = "HEIST  ·  {0}m",
            ["goalDeliver"] = "DELIVER {0}  ·  {1}m",
            ["lostThem"] = "LOST THEM!",
            ["repaired"] = "REPAIRED -{0}",
            ["repairNeed"] = "REPAIR: NEED {0} MORE",
            ["soundOn"] = "SOUND ON",
            ["soundOff"] = "SOUND OFF",
            ["privacy"] = "PRIVACY",
        };

        /// <summary>The text for a key, filled in and ready to put on screen.</summary>
        public static string T(string key, params object[] args) => L(key, args);

        public static string L(string key, params object[] args)
        {
            if (!Texts.TryGetValue(key, out var s)) return key;
            if (args != null && args.Length > 0) s = string.Format(s, args);
            return s;
        }
    }
}
