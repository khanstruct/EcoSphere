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

    // Owns the device's profiles (GameServices.DeviceProfiles). For now they live for the running session only; a save store
    // will load the roster through Restore and write it whenever Changed fires.
    public sealed class DeviceProfileService
    {
        DeviceProfileRoster roster = new DeviceProfileRoster();
        public event Action Changed;
        public IReadOnlyList<DeviceProfile> Profiles => roster.profiles;
        public DeviceProfile Current => Find(roster.currentId);
        public DeviceProfileRoster Roster => roster;

        public DeviceProfile Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var profile in roster.profiles) if (profile.id == id) return profile;
            return null;
        }

        // The name as it will be kept: trimmed and cut to the settings' limit; empty when there is nothing to keep.
        public static string CleanName(string name, ProfileSettings settings)
        {
            name = (name ?? "").Trim();
            return name.Length > settings.maxNameLength ? name.Substring(0, settings.maxNameLength).TrimEnd() : name;
        }
        public static bool CanCreate(string name, ProfileLook look, ProfileSettings settings)
            => CleanName(name, settings).Length > 0 && look != null && settings.Resolves(look);

        // Adds a profile with this name and look and makes it the current one.
        public DeviceProfile Create(string name, ProfileLook look)
        {
            var settings = ProfileSettings.Current;
            if (!CanCreate(name, look, settings)) throw new ArgumentException("A profile needs a name and a complete look from the profile catalog");
            var profile = new DeviceProfile { name = CleanName(name, settings), look = look.Copy() };
            roster.profiles.Add(profile); roster.currentId = profile.id;
            Changed?.Invoke();
            return profile;
        }

        public void Select(string id)
        {
            if (Find(id) == null) throw new ArgumentException("No profile " + id);
            if (roster.currentId == id) return;
            roster.currentId = id; Changed?.Invoke();
        }

        // Takes a roster a save store loaded (or a check made); a missing current profile falls back to none.
        public void Restore(DeviceProfileRoster loaded)
        {
            roster = loaded ?? new DeviceProfileRoster();
            if (Current == null) roster.currentId = "";
            Changed?.Invoke();
        }
    }
}
