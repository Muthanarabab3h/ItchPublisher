using System;
using System.IO;
using NUnit.Framework;

namespace MuthanaRebabah.ItchPublisher.Tests
{
    public class ButlerTests
    {
        private static PublisherSettings Settings => new PublisherSettings { user = "studio", game = "my-game" };

        [Test]
        public void PushArguments_ContainFolderTargetAndVersion()
        {
            Assert.AreEqual(
                "push \"Temp/Build\" studio/my-game:html5 --userversion \"1.2.0\" --noprogress",
                Butler.PushArguments("Temp/Build", Settings, "1.2.0", false));
        }

        [Test]
        public void PushArguments_DryRunAddsFlag()
        {
            StringAssert.EndsWith(" --dry-run", Butler.PushArguments("Temp/Build", Settings, "1.2.0", true));
        }

        [Test]
        public void PushArguments_RejectInvalidSettings()
        {
            Assert.Throws<ArgumentException>(() => Butler.PushArguments("Temp/Build", new PublisherSettings(), "1.0", true));
        }

        [TestCase("1.0", true)]
        [TestCase("1.0 beta+2", true)]
        [TestCase("", false)]
        [TestCase(null, false)]
        [TestCase("--dry-run", false)]
        [TestCase("1.0\" --hidden", false)]
        public void Version_IsValidated(string version, bool valid)
        {
            Assert.AreEqual(valid, Butler.IsValidVersion(version));
            if (!valid)
                Assert.Throws<ArgumentException>(() => Butler.PushArguments("Temp/Build", Settings, version, false));
        }

        [Test]
        public void FindIn_SearchesEveryFolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            try
            {
                var expected = Path.Combine(folder, "butler.exe");
                File.WriteAllText(expected, "");
                var pathVariable = string.Join(Path.PathSeparator.ToString(), "", "missing-folder", $"\"{folder}\"");

                Assert.AreEqual(expected, Butler.FindIn(pathVariable, "butler.exe"));
                Assert.IsNull(Butler.FindIn("missing-folder", "butler.exe"));
                Assert.IsNull(Butler.FindIn(null, "butler.exe"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Find_DoesNotFallBackWhenConfiguredPathIsWrong()
        {
            Assert.IsNull(Butler.Find("missing-folder/butler.exe"));
        }
    }
}
