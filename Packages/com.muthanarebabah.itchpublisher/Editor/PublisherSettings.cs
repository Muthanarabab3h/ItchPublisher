using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MuthanaRebabah.ItchPublisher
{
    /// <summary>Per-project settings, saved as JSON in the ProjectSettings folder.</summary>
    [Serializable]
    public class PublisherSettings
    {
        public const string DefaultPath = "ProjectSettings/ItchPublisherSettings.json";

        // Also keeps values from being read as command-line flags.
        private static readonly Regex Slug = new Regex(@"^[a-z0-9][a-z0-9_-]*\z");

        public string user = "";
        public string game = "";
        public string channel = "html5";
        public string butlerPath = "";

        public string Target => $"{user}/{game}:{channel}";
        public string GameUrl => $"https://{user}.itch.io/{game}";

        /// <summary>Returns what is wrong with the settings, or null when they are valid.</summary>
        public string GetError()
        {
            if (!Slug.IsMatch(user))
                return "Itch user must be the lowercase name from your itch.io address.";
            if (!Slug.IsMatch(game))
                return "Game must be the lowercase slug from the game page address.";
            if (!Slug.IsMatch(channel))
                return "Channel can only use lowercase letters, digits, '-' and '_'.";
            return null;
        }

        public static PublisherSettings Load(string path = DefaultPath)
        {
            var settings = new PublisherSettings();
            if (!File.Exists(path))
                return settings;

            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), settings);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"Itch Publisher: {path} is not valid JSON, using default settings.");
            }

            return settings;
        }

        public void Save(string path = DefaultPath)
        {
            File.WriteAllText(path, JsonUtility.ToJson(this, true) + "\n");
        }
    }
}
