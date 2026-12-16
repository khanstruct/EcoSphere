using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace EcoSphere
{
    // Profiles kept across game launches (ProfileTools.SaveCheck), in two Unity processes that share a -saveFolder:
    // -profileSaveWrite plays without a profile, makes profiles, plays on them and deletes one; -profileSaveRead starts
    // the game again and checks that the roster, the current profile and each profile's own progress came back from disk.
    // Run both with -noDevMode, so ownership is the real thing.
    public sealed class ProfileSaveCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch()
        {
            if (LaunchFlags.Has("-profileSaveWrite") || LaunchFlags.Has("-profileSaveRead")) new GameObject("Profile save checks").AddComponent<ProfileSaveCheck>();
        }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Profile saves: " + message); }
        const string First = "Ada", Second = "Bea", Third = "Cy";

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type != LogType.Exception || !(message.Contains("Profile saves:") || trace.Contains("EcoSphere."))) return;
                Debug.Log("ECOSPHERE_PROFILE_SAVE_FAILED: " + message);
                UnityEditor.EditorApplication.Exit(1);
            };
#endif
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode");
            Expect(ProfileSaveStore.FolderOverridden && GameServices.Profile.PersistenceEnabled, "run with -saveFolder, which turns saving on");
            if (LaunchFlags.Has("-profileSaveWrite")) Write(); else Read();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        // A sphere players unlock by playing (not one they start with).
        static int Unlockable()
        {
            foreach (var sphere in SphereCatalog.Current.spheres) if (sphere.selectable && sphere.AmmoEligible && !sphere.availableAtStart) return sphere.id;
            throw new Exception("Profile saves: no unlockable sphere");
        }
        static ProfileLook Look(int icon) { var settings = ProfileSettings.Current; return new ProfileLook { iconId = settings.icons[icon].id, textureId = settings.textures[0].id }; }
        static bool Saved(string id) => File.Exists(ProfileSaveStore.ProgressPath(id));

        void Write()
        {
            var devices = GameServices.DeviceProfiles; var profile = GameServices.Profile; int sphere = Unlockable();
            Expect(devices.Profiles.Count == 0 && !File.Exists(ProfileSaveStore.RosterPath), "the check starts with an empty save folder");

            // Played before any profile: kept as unclaimed progress.
            Expect(profile.UnlockSphere(sphere), "an unlock before any profile");
            Expect(Saved(ProfileSaveStore.UnclaimedId) && ProfileSaveStore.LoadProgress(ProfileSaveStore.UnclaimedId).unlockedSpheres.Contains(sphere), "progress without a profile is saved as unclaimed");
            Expect(profile.IsNewSphere(sphere) && ProfileSaveStore.LoadProgress(ProfileSaveStore.UnclaimedId).newSpheres.Contains(sphere), "an unlocked sphere is saved marked new (setup's red dot)");

            // The first profile adopts it, under its own id.
            var ada = devices.Create(First, Look(0));
            Expect(!Saved(ProfileSaveStore.UnclaimedId) && Saved(ada.id), "the first profile takes over the unclaimed save");
            Expect(ProfileSaveStore.LoadRoster().currentId == ada.id, "the roster is saved with the new profile current");
            var gains = new double[Enum.GetValues(typeof(ElementId)).Length]; gains[(int)ElementId.Fire] = gains[(int)ElementId.Void] = 620;
            GameServices.Progress.GetSystem(1); GameServices.Progress.Complete(1, 0, .43f, 123, null, gains); GameServices.Progress.ClearPending();
            Expect(profile.GrantPowerup(PowerupCatalog.Current.powerups[0]), "a power-up is stored");
            profile.Active.audio.master = .4f; profile.Save();
            var adaSaved = ProfileSaveStore.LoadProgress(ada.id);
            Expect(ProfileService.CompletedWorlds(adaSaved) == 1 && adaSaved.powerups.Count == 1 && Mathf.Approximately(adaSaved.audio.master, .4f),
                "play on a profile is written to its file as it happens");

            // Later profiles start fresh, in their own files.
            var bea = devices.Create(Second, Look(1));
            Expect(!profile.OwnsSphere(sphere) && ProfileService.CompletedWorlds(profile.Active) == 0, "a second profile starts fresh");
            profile.Active.audio.music = .2f; profile.Save();
            var cy = devices.Create(Third, Look(2));
            Expect(Saved(cy.id), "a third profile is saved");
            devices.Delete(cy.id);
            Expect(!Saved(cy.id) && ProfileSaveStore.LoadRoster().profiles.Count == 2, "deleting a profile removes its file and its roster entry");
            devices.Select(ada.id);
            Expect(ProfileSaveStore.LoadRoster().currentId == ada.id, "choosing a profile is saved");

            // A file that cannot be read is set aside and play goes on without it.
            ProfileSaveStore.Write(ProfileSaveStore.ProgressPath("broken"), "{ not a save");
            Expect(ProfileSaveStore.LoadProgress("broken") == null && !Saved("broken"), "an unreadable save is set aside");
            foreach (var kept in Directory.GetFiles(ProfileSaveStore.Folder, "broken.json.*.corrupt")) File.Delete(kept);
            Debug.Log("ECOSPHERE_PROFILE_SAVE_WRITE_PASSED: unclaimed play adopted by the first profile, progress written as played, fresh later profiles, delete and choice saved, unreadable files set aside");
        }

        void Read()
        {
            var devices = GameServices.DeviceProfiles; var profile = GameServices.Profile; int sphere = Unlockable();
            Expect(devices.Profiles.Count == 2 && devices.Profiles[0].name == First && devices.Profiles[1].name == Second, "the roster came back in order, without the deleted profile");
            var ada = devices.Current;
            Expect(ada != null && ada.name == First && ada.look.iconId == ProfileSettings.Current.icons[0].id, "the current profile and its look came back");
            Expect(devices.SaveId(profile.Active) == ada.id, "the game plays the current profile's progress");
            var world = GameServices.Progress.Find(1, 0);
            Expect(profile.OwnsSphere(sphere) && world != null && Mathf.Approximately(world.seaLevel, .43f) && profile.Powerups.Count == 1 && Mathf.Approximately(profile.Active.audio.master, .4f),
                "the current profile's unlocks, completed world, power-ups and audio came back");
            var title = FindAnyObjectByType<TitleView>();
            Expect(title && title.ProfileLabel.text == First, "the title shows the saved profile");
            Expect(!File.Exists(ProfileSaveStore.ProgressPath(ProfileSaveStore.UnclaimedId)), "no unclaimed save is left behind");

            var bea = devices.Profiles[1];
            devices.Select(bea.id);
            Expect(!profile.OwnsSphere(sphere) && GameServices.Progress.Find(1, 0) == null && Mathf.Approximately(profile.Active.audio.music, .2f) && Mathf.Approximately(profile.Active.audio.master, 1),
                "the second profile's own progress came back");
            Expect(ProfileSaveStore.LoadRoster().currentId == bea.id && title.ProfileLabel.text == Second, "switching after a restart is saved and shown");
            Debug.Log("ECOSPHERE_PROFILE_SAVE_READ_PASSED: roster, current profile, each profile's progress and the title restored after a restart");
        }
    }
}
