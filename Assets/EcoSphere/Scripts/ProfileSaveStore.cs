using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EcoSphere
{
    // Where the device's profiles are kept on disk: one roster (DeviceProfileRoster: who plays here and who is current) and
    // one progress file (PlayerProfile) per profile, named by its id. Progress played before any profile exists is kept as
    // "unclaimed" until the first profile adopts it. Every write goes to a temporary file first, so a crash mid-write leaves
    // the previous save intact; a file that cannot be read is set aside (".corrupt") rather than overwritten or thrown at the player.
    public static class ProfileSaveStore
    {
        // "-saveFolder <path>" saves there instead, even in the Editor or a check (the save checks use it).
        public const string FolderFlag = "-saveFolder", UnclaimedId = "unclaimed";
        static readonly Regex SafeId = new Regex("^[A-Za-z0-9_-]{1,64}$");

        public static bool FolderOverridden => !string.IsNullOrEmpty(LaunchFlags.Value(FolderFlag));
        public static string Folder => FolderOverridden ? Path.GetFullPath(LaunchFlags.Value(FolderFlag)) : Path.Combine(Application.persistentDataPath, "profiles");
        public static string RosterPath => Path.Combine(Folder, "roster.json");
        public static string ProgressPath(string id) => Path.Combine(Folder, CheckedId(id) + ".json");

        // The one save policy (WorldCatalog): builds keep progress, the Editor does unless told not to, and checks never touch
        // the player's saves (only a folder given with -saveFolder).
        public static bool Enabled
        {
            get
            {
                if (!Application.isPlaying) return false;
                if (FolderOverridden) return true;
                if (LaunchFlags.IsSmokeRun) return false;
                var catalog = WorldCatalog.Current;
                return Application.isEditor ? catalog.persistInEditor : catalog.persistInBuilds;
            }
        }

        // The saved roster; an empty one when there is none (or it could not be read).
        public static DeviceProfileRoster LoadRoster()
        {
            var roster = Read(RosterPath, json =>
            {
                var loaded = JsonUtility.FromJson<DeviceProfileRoster>(json);
                if (loaded == null || loaded.profiles == null) throw new InvalidDataException("Invalid EcoSphere profile roster");
                loaded.profiles.RemoveAll(profile => profile == null || !SafeId.IsMatch(profile.id ?? "") || profile.id == UnclaimedId);
                foreach (var profile in loaded.profiles) { profile.name = profile.name ?? ""; profile.look = profile.look ?? new ProfileLook(); }
                loaded.currentId = loaded.currentId ?? "";
                return loaded;
            });
            return roster ?? new DeviceProfileRoster();
        }
        public static void SaveRoster(DeviceProfileRoster roster) => Write(RosterPath, JsonUtility.ToJson(roster, true));

        // A profile's saved progress (UnclaimedId for progress without a profile); null when it has none.
        public static PlayerProfile LoadProgress(string id) => Read(ProgressPath(id), WorldSaveStore.Deserialize);
        public static void SaveProgress(string id, PlayerProfile progress) => Write(ProgressPath(id), WorldSaveStore.Serialize(progress));
        public static void DeleteProgress(string id) { string path = ProgressPath(id); if (File.Exists(path)) File.Delete(path); }

        static string CheckedId(string id)
        {
            if (string.IsNullOrEmpty(id) || !SafeId.IsMatch(id)) throw new ArgumentException("Not a profile save id: " + id);
            return id;
        }

        static T Read<T>(string path, Func<string, T> parse) where T : class
        {
            if (!File.Exists(path)) return null;
            try { return parse(File.ReadAllText(path)); }
            catch (Exception error)
            {
                string kept = path + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".corrupt";
                try { File.Move(path, kept); } catch (IOException) { }
                Debug.LogError("EcoSphere could not read " + path + " (" + error.Message + "); it was set aside as " + kept + " and play continues without it.");
                return null;
            }
        }

        // Writes the whole file or nothing: a temporary file replaces the old one once it is complete.
        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
        }
    }
}
