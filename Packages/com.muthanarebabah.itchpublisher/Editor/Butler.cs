using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MuthanaRebabah.ItchPublisher
{
    /// <summary>Finds itch's butler and builds its command line.</summary>
    public static class Butler
    {
        public const string DocsUrl = "https://itch.io/docs/butler/";
        public const string InstallUrl = DocsUrl + "installing.html";
        public const string LoginUrl = DocsUrl + "login.html";

        private static readonly Regex SafeVersion = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._+ -]*\z");

        private static bool IsWindows => Path.DirectorySeparatorChar == '\\';

        /// <summary>Returns the configured path if set, otherwise looks on PATH. Null when not found.</summary>
        public static string Find(string configuredPath)
        {
            if (!string.IsNullOrEmpty(configuredPath))
                return File.Exists(configuredPath) ? configuredPath : null;

            return FindIn(Environment.GetEnvironmentVariable("PATH"), IsWindows ? "butler.exe" : "butler");
        }

        public static string FindIn(string pathVariable, string fileName)
        {
            foreach (var entry in (pathVariable ?? "").Split(Path.PathSeparator))
            {
                var folder = entry.Trim().Trim('"');
                if (folder.Length == 0 || folder.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                    continue;

                var candidate = Path.Combine(folder, fileName);
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        /// <summary>Only checks that butler has a saved login. The key itself is never read.</summary>
        public static bool HasLogin()
        {
            return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BUTLER_API_KEY"))
                   || File.Exists(CredentialsPath);
        }

        private static string CredentialsPath
        {
            get
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
#if UNITY_EDITOR_OSX
                return Path.Combine(home, "Library/Application Support/itch/butler_creds");
#else
                return Path.Combine(home, ".config", "itch", "butler_creds");
#endif
            }
        }

        public static bool IsValidVersion(string version)
        {
            return version != null && SafeVersion.IsMatch(version);
        }

        public static string PushArguments(string folder, PublisherSettings settings, string version, bool dryRun)
        {
            var error = settings.GetError();
            if (error != null)
                throw new ArgumentException(error);
            if (!IsValidVersion(version))
                throw new ArgumentException("Version can only use letters, digits, spaces and . _ + -", nameof(version));

            var arguments = $"push \"{folder}\" {settings.Target} --userversion \"{version}\" --noprogress";
            return dryRun ? arguments + " --dry-run" : arguments;
        }

        /// <summary>Starts butler from the project folder and sends each output line to onLine (on a worker thread).</summary>
        public static Process Start(string butlerPath, string arguments, Action<string> onLine)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo(butlerPath, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                }
            };
            process.OutputDataReceived += (_, e) => { if (e.Data != null) onLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) onLine(e.Data); };

            process.Start();
            process.StandardInput.Close(); // A question from butler must fail, not hang the window.
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }
    }
}
