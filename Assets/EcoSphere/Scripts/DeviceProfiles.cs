using System;
using System.Collections.Generic;

namespace EcoSphere
{
    // How a profile's sphere looks: an icon over a turning surface, by ProfileSettings ids (never the art itself, so a save
    // stays small and survives art being re-imported).
    [Serializable]
    public sealed class ProfileLook
    {
        public string iconId = "", textureId = "";
        public bool HasIcon => !string.IsNullOrEmpty(iconId);
        public bool HasTexture => !string.IsNullOrEmpty(textureId);
        public bool IsEmpty => !HasIcon && !HasTexture;
        public bool IsComplete => HasIcon && HasTexture;
        public ProfileLook Copy() => new ProfileLook { iconId = iconId, textureId = textureId };
    }

    // One player's identity on this device: who they are and how their sphere looks. Their game progress is a separate
    // PlayerProfile (ProfileService), which will be saved under this id once progress is kept per profile.
    [Serializable]
    public sealed class DeviceProfile
    {
        public string id = Guid.NewGuid().ToString("N");
        public string name = "";
        public ProfileLook look = new ProfileLook();
    }

    // Everything a save store will write for the device: its profiles in the order they were made, and the current one.
    [Serializable]
    public sealed class DeviceProfileRoster
    {
        public int version = 1;
        public List<DeviceProfile> profiles = new List<DeviceProfile>();
        public string currentId = "";
    }

    // Owns the device's profiles (GameServices.DeviceProfiles) and which one is playing: each profile has its own progress (a
    // PlayerProfile with the same id), and the current profile's is the one GameServices.Profile plays and shows. For now all
    // of it lives for the running session only; a save store will load the roster through Restore, write it whenever Changed
    // fires, and keep each profile's progress under its id.
    public sealed class DeviceProfileService
    {
        DeviceProfileRoster roster = new DeviceProfileRoster();
        readonly Dictionary<string, PlayerProfile> progress = new Dictionary<string, PlayerProfile>();
        public event Action Changed;
        public IReadOnlyList<DeviceProfile> Profiles => roster.profiles;
        public DeviceProfile Current => Find(roster.currentId);
        public DeviceProfileRoster Roster => roster;
        // Whether another profile fits on this device (ProfileSettings.maxProfiles).
        public bool CanAdd => roster.profiles.Count < ProfileSettings.Current.maxProfiles;

        public DeviceProfile Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var profile in roster.profiles) if (profile.id == id) return profile;
            return null;
        }

        // A profile's game progress (its stats, unlocks and worlds).
        public PlayerProfile Progress(DeviceProfile profile)
        {
            if (profile == null || Find(profile.id) != profile) throw new ArgumentException("Not a profile on this device");
            if (!progress.TryGetValue(profile.id, out var found)) { found = ProfileService.NewProgress(); found.id = profile.id; progress[profile.id] = found; }   // a restored profile before its save loads
            return found;
        }

        // The name as it will be kept: trimmed and cut to the settings' limit; empty when there is nothing to keep.
        public static string CleanName(string name, ProfileSettings settings)
        {
            name = (name ?? "").Trim();
            return name.Length > settings.maxNameLength ? name.Substring(0, settings.maxNameLength).TrimEnd() : name;
        }
        public static bool CanCreate(string name, ProfileLook look, ProfileSettings settings)
            => CleanName(name, settings).Length > 0 && look != null && settings.Resolves(look);
        // Deleting asks for the profile's exact name, as shown.
        public static bool NameMatches(DeviceProfile profile, string typed) => profile != null && string.Equals(typed, profile.name, StringComparison.Ordinal);

        // Adds a profile with this name and look and makes it the current one. The first profile keeps the progress played so
        // far without one; every later profile starts fresh.
        public DeviceProfile Create(string name, ProfileLook look)
        {
            var settings = ProfileSettings.Current;
            if (!CanCreate(name, look, settings)) throw new ArgumentException("A profile needs a name and a complete look from the profile catalog");
            if (!CanAdd) throw new InvalidOperationException("This device already has " + settings.maxProfiles + " profiles");
            var profile = new DeviceProfile { name = CleanName(name, settings), look = look.Copy() };
            var played = GameServices.Profile.Active;
            var own = progress.ContainsValue(played) ? ProfileService.NewProgress() : played;
            own.id = profile.id; progress[profile.id] = own;
            roster.profiles.Add(profile);
            MakeCurrent(profile);
            return profile;
        }

        public void Select(string id)
        {
            var profile = Find(id) ?? throw new ArgumentException("No profile " + id);
            if (roster.currentId == id) return;
            MakeCurrent(profile);
        }

        // Removes a profile and all its progress. When it was the current one, the first remaining profile takes over, or with
        // none left the game plays fresh progress without a profile.
        public void Delete(string id)
        {
            var profile = Find(id) ?? throw new ArgumentException("No profile " + id);
            roster.profiles.Remove(profile); progress.Remove(id);
            if (roster.currentId != id) { Changed?.Invoke(); return; }
            if (roster.profiles.Count > 0) { MakeCurrent(roster.profiles[0]); return; }
            roster.currentId = ""; GameServices.Profile.Use(ProfileService.NewProgress());
            Changed?.Invoke();
        }

        void MakeCurrent(DeviceProfile profile)
        {
            roster.currentId = profile.id;
            GameServices.Profile.Use(Progress(profile));
            Changed?.Invoke();
        }

        // Takes a roster a save store loaded (or a check made); a missing current profile falls back to none.
        public void Restore(DeviceProfileRoster loaded)
        {
            roster = loaded ?? new DeviceProfileRoster();
            progress.Clear();
            if (Current == null) roster.currentId = "";
            else GameServices.Profile.Use(Progress(Current));
            Changed?.Invoke();
        }
    }
}
