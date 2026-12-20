using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MuthanaRebabah.ItchPublisher.Tests
{
    public class PublisherSettingsTests
    {
        private string path;

        [SetUp]
        public void SetUp() => path = Path.GetTempFileName();

        [TearDown]
        public void TearDown() => File.Delete(path);

        [Test]
        public void MissingFile_GivesDefaults()
        {
            File.Delete(path);
            var settings = PublisherSettings.Load(path);

            Assert.AreEqual("html5", settings.channel);
            Assert.AreEqual("", settings.user);
        }

        [Test]
        public void SaveAndLoad_KeepsEveryField()
        {
            new PublisherSettings { user = "studio", game = "my-game", channel = "web", butlerPath = "tools/butler" }.Save(path);
            var loaded = PublisherSettings.Load(path);

            Assert.AreEqual("studio/my-game:web", loaded.Target);
            Assert.AreEqual("tools/butler", loaded.butlerPath);
        }

        [Test]
        public void BrokenFile_GivesDefaultsAndWarns()
        {
            File.WriteAllText(path, "not json");
            LogAssert.Expect(LogType.Warning, new Regex("not valid JSON"));

            Assert.AreEqual("html5", PublisherSettings.Load(path).channel);
        }

        [TestCase("studio", "my-game", "html5", true)]
        [TestCase("studio_1", "game2", "web-beta", true)]
        [TestCase("", "my-game", "html5", false)]
        [TestCase("studio", "", "html5", false)]
        [TestCase("studio", "my-game", "", false)]
        [TestCase("Studio", "my-game", "html5", false)]
        [TestCase("studio", "my game", "html5", false)]
        [TestCase("studio", "--help", "html5", false)]
        [TestCase("studio", "my-game", "html5 --hidden", false)]
        [TestCase("studio", "my-game\n", "html5", false)]
        public void GetError_ChecksEveryField(string user, string game, string channel, bool valid)
        {
            var settings = new PublisherSettings { user = user, game = game, channel = channel };
            Assert.AreEqual(valid, settings.GetError() == null);
        }

        [Test]
        public void GameUrl_UsesUserAndGame()
        {
            var settings = new PublisherSettings { user = "studio", game = "my-game" };
            Assert.AreEqual("https://studio.itch.io/my-game", settings.GameUrl);
        }
    }
}
