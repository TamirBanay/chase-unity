namespace Chase
{
    /// <summary>
    /// What a returning player sees after an update. The full tutorial runs only on a first install (or from the
    /// menu's TUTORIAL button); someone who has played before gets one "what's new" card in the menu instead.
    /// Until 0.2.8 every tutorial change replayed the whole tutorial for everyone (its version went from 4 to 7 in
    /// one day), which testers had to sit through on each update.
    /// Bump Version, and the lines in Loc ("whatsNew1".."whatsNew4"), when an update has something worth telling.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class WhatsNew
    {
        /// <summary>
        /// The card's version. 1: the power bar, NEW RECORD, smarter police and paints (0.2.8).
        /// 2: money moments, fewer police at once, red ring, labelled arrows, easier power buttons (0.2.9).
        /// 3: the realistic city seen from behind the car, the minimap; and version 2's news, which testers never got (0.3.0).
        /// </summary>
        public const int Version = 3;

        /// <summary>The number of lines on the card (Loc keys whatsNew1 to whatsNewLines).</summary>
        public const int Lines = 4;

        /// <summary>Run the full tutorial: only for someone who never finished or skipped it (or asked for it again).</summary>
        public static bool ShowTutorial(int tutorialSeen) => tutorialSeen <= 0;

        /// <summary>Show the card: a player who has been through the tutorial but not this card.</summary>
        public static bool ShowCard(int tutorialSeen, int whatsNewSeen) => tutorialSeen > 0 && whatsNewSeen < Version;
    }
}
