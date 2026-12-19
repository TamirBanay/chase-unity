using UnityEngine;

namespace Chase
{
    /// <summary>
    /// A leaderboard for the daily challenge (0.2.8): the challenge is the same for everyone on a given day, so
    /// players can compare. Google Play Games on Android and Game Center on iOS are both free, but each needs
    /// setting up first: a Play Games service and a leaderboard in the Play Console (and the Play Games plugin
    /// in the project), a Game Center leaderboard in App Store Connect. Until then the game uses NoLeaderboard,
    /// scores go nowhere, and the LEADERBOARD button stays hidden. In the editor a fake logs the scores.
    /// See docs/14-improvements.md for the setup steps.
    /// </summary>
    public interface ILeaderboard
    {
        /// <summary>True when signed in and the board can take scores and be shown.</summary>
        bool Ready { get; }

        /// <summary>Sends today's daily-challenge score (the challenge's own progress number, higher is better).</summary>
        void SubmitDaily(int score);

        /// <summary>Opens the platform's leaderboard screen for the daily challenge.</summary>
        void ShowDaily();
    }

    /// <summary>No leaderboard service set up yet: nothing is sent and nothing is shown.</summary>
    public class NoLeaderboard : ILeaderboard
    {
        public bool Ready => false;
        public void SubmitDaily(int score) { }
        public void ShowDaily() { }
    }

    /// <summary>The editor's stand-in: logs the scores, so the flow can be checked without a service.</summary>
    public class EditorLeaderboard : ILeaderboard
    {
        public bool Ready => true;
        public void SubmitDaily(int score) => Debug.Log("[Leaderboard] daily score " + score);
        public void ShowDaily() => Debug.Log("[Leaderboard] show the daily board");
    }
}
