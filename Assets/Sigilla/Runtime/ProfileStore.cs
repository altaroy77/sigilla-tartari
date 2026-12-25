using System;
using System.IO;
using UnityEngine;

namespace Sigilla
{
    /// <summary>Local profile only. Run boons, enemies, and temporary currency are never serialized here.</summary>
    public sealed class ProfileStore
    {
        private readonly string path;
        public string Path => path;
        public ProfileStore(string path) { this.path = path ?? throw new ArgumentNullException(nameof(path)); }
        public static ProfileStore ForCurrentUser() => new ProfileStore(System.IO.Path.Combine(Application.persistentDataPath, "profile.json"));
        public bool TryLoad(out PlayerProfile profile, out string error)
        {
            profile = null; error = null;
            if (!File.Exists(path)) { profile = new PlayerProfile(); return true; }
            try
            {
                var text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text) || !text.Contains("\"schemaVersion\"")) throw new InvalidDataException("Invalid profile format.");
                var candidate = JsonUtility.FromJson<PlayerProfile>(text);
                if (candidate == null || candidate.schemaVersion != 1 || candidate.embers < 0 || candidate.templeLevel < 0 || candidate.templeLevel > 5 || candidate.relicMask < 0 || (candidate.relicMask & ~14) != 0)
                    throw new InvalidDataException("Invalid profile data or version.");
                profile = candidate; return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }
        public bool TrySave(PlayerProfile profile, out string error)
        {
            error = null;
            if (profile == null) { error = "No profile to save."; return false; }
            if (File.Exists(path) && !TryLoad(out _, out error)) return false;
            string pending = path + ".tmp";
            try
            {
                var dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (var stream = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream))
                { writer.Write(JsonUtility.ToJson(profile, true)); writer.Flush(); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(pending, path, path + ".bak");
                else File.Move(pending, path);
                return true;
            }
            catch(Exception ex) { error = ex.Message; return false; }
        }
    }
}