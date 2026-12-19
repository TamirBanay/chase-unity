using Chase;
using Xunit;

namespace Chase.Tests
{
    public class WhatsNewTests
    {
        [Fact]
        public void AFreshInstallGetsTheTutorialAndNoCard()
        {
            Assert.True(WhatsNew.ShowTutorial(0));
            Assert.False(WhatsNew.ShowCard(0, 0));
        }

        [Fact]
        public void AfterTheTutorialThereIsNoCardForThisVersion()
        {
            // finishing or skipping the tutorial marks this card seen too (GameManager.MarkTutorialSeen)
            Assert.False(WhatsNew.ShowTutorial(Tutorial.Version));
            Assert.False(WhatsNew.ShowCard(Tutorial.Version, WhatsNew.Version));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(6)]
        [InlineData(7)]
        public void ATesterFromAnOlderVersionGetsTheCardNotTheTutorial(int oldTutorial)
        {
            Assert.False(WhatsNew.ShowTutorial(oldTutorial)); // no more replaying the whole tutorial on an update
            Assert.True(WhatsNew.ShowCard(oldTutorial, 0));
        }

        [Fact]
        public void TheCardShowsOnce()
        {
            Assert.False(WhatsNew.ShowCard(7, WhatsNew.Version));
            Assert.True(WhatsNew.ShowCard(7, WhatsNew.Version - 1));
        }

        [Fact]
        public void TheTutorialButtonStillReplaysIt()
        {
            // the menu's TUTORIAL button sets tutorialSeen to 0
            Assert.True(WhatsNew.ShowTutorial(0));
        }
    }
}
