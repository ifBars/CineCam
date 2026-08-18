using CineCam.Models.Playback;
using MelonLoader.Utils;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CineCam.Services.Playback
{
    public sealed class TimelineRepository
    {
        private readonly string timelinesPath;

        public TimelineRepository()
            : this(Path.Combine(MelonEnvironment.UserDataDirectory, "CineCam", "Timelines"))
        {
        }

        public TimelineRepository(string timelinesPath)
        {
            this.timelinesPath = string.IsNullOrWhiteSpace(timelinesPath)
                ? throw new ArgumentException("Timeline path cannot be empty.", nameof(timelinesPath))
                : timelinesPath;
        }

        public string TimelinesPath => timelinesPath;

        public void Initialize()
        {
            Directory.CreateDirectory(timelinesPath);
        }

        public void Save(CineTimelineDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            Initialize();

            string json = JsonConvert.SerializeObject(document, Formatting.Indented);
            File.WriteAllText(GetTimelinePath(document.Name), json);
        }

        public CineTimelineDocument Load(string name)
        {
            string path = GetTimelinePath(name);
            if (!File.Exists(path))
            {
                return null;
            }

            string json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<CineTimelineDocument>(json);
        }

        public IReadOnlyList<CineTimelineDocument> LoadAll()
        {
            Initialize();

            return Directory.GetFiles(timelinesPath, "*.json")
                .OrderBy(path => path)
                .Select(LoadFile)
                .Where(document => document != null)
                .ToList();
        }

        public bool Delete(string name)
        {
            string path = GetTimelinePath(name);
            if (!File.Exists(path))
            {
                return false;
            }

            File.Delete(path);
            return true;
        }

        public string GetTimelinePath(string name)
        {
            string safeName = SanitizeFileName(name);
            return Path.Combine(timelinesPath, $"{safeName}.json");
        }

        public static string SanitizeFileName(string name)
        {
            string safeName = string.IsNullOrWhiteSpace(name) ? "Untitled" : name.Trim();

            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                safeName = safeName.Replace(invalidChar, '_');
            }

            return safeName;
        }

        private static CineTimelineDocument LoadFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<CineTimelineDocument>(json);
            }
            catch
            {
                return null;
            }
        }
    }
}
