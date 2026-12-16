using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    [Serializable] public sealed class ProfileIconEntry { public string id; public Sprite sprite; }
    [Serializable] public sealed class ProfileTextureEntry { public string id; public Texture2D texture; }

    // The profile spheres' art and the Profiles screen (Resources/ProfileSettings). EcoSphere/Build Profiles Scene fills the
    // icon and texture lists from Art/Profiles/Profile Icons and Profile Textures; ids are the files' names, which saved
    // profiles keep. The screen's shared look (backdrop, font, button, text colour) is the title's (TitleSettings).
    [CreateAssetMenu(menuName = "EcoSphere/Profile Settings")]
    public sealed class ProfileSettings : ScriptableObject
    {
        public const string IconFolder = "Profile Icons", TextureFolder = "Profile Textures";
        [Header("Art (synced from Art/Profiles by EcoSphere/Build Profiles Scene)")]
        public List<ProfileIconEntry> icons = new List<ProfileIconEntry>();
        public List<ProfileTextureEntry> textures = new List<ProfileTextureEntry>();
        [Header("Sphere")]
        [Tooltip("The New sphere's disc, and a profile sphere's body before a texture is picked.")] public Color emptySphereColor = Color.black;
        [Min(1)] public int maxNameLength = 16;
        [Min(1), Tooltip("Profiles one device can hold (each takes a place along the top of the Profiles screen).")] public int maxProfiles = 3;
        [Header("Text")]
        public string heading = "Profiles", newLabel = "New", iconsTab = "Icons", texturesTab = "Textures";
        public string pickHeading = "New Profile", nameHeading = "Name your profile", namePlaceholder = "Name";
        public string cancelLabel = "Cancel", applyLabel = "Apply", createLabel = "Create", backLabel = "Back", leaveLabel = "Back";
        [Min(8)] public float headingSize = 46, nameSize = 28, newSize = 34, tabSize = 30, fieldSize = 40;
        [Header("Selected profile's stats")]
        public string spheresStat = "Spheres unlocked", systemStat = "System", worldsStat = "Worlds completed";
        public string storageLabel = "Powerup Storage:", storageHint = "Gain more storage by finding all recipes for elemental spheres";
        public string modifiersHeading = "Level Modifiers Unlocked", noModifiers = "None unlocked yet";
        [Min(8)] public float statValueSize = 44, statLabelSize = 20, storageSize = 30, hintSize = 20, modifierNameSize = 16;
        [Min(8)] public float hintCircleSize = 18, modifierIconSize = 72, modifierItemWidth = 124;
        [Min(100)] public float statsWidth = 820;
        public Color statLabelColor = new Color(.72f, .76f, .84f);
        [Header("Deleting a profile")]
        public string deleteLabel = "Delete Profile", continueLabel = "Continue", deleteConfirmLabel = "Delete";
        [Tooltip("{0} is the profile's name.")] public string deleteNameHeading = "Type {0} to delete this profile";
        [Tooltip("{0} is the profile's name.")] public string deleteConfirmHeading = "Permanently delete {0} and all of its progress?";
        [Header("Layout (reference canvas 900 x 1600 portrait, 1600 x 900 wide)")]
        [Min(0)] public float top = 40;
        [Min(40), Tooltip("A profile sphere's box; the globe fills SpherePreview.SphereFraction of it.")] public float sphereSize = 190;
        [Min(0)] public float entrySpacing = 24;
        [Min(200)] public Vector2 windowSize = new Vector2(820, 900);
        [Min(40)] public float optionSize = 150;
        [Min(0)] public float optionSpacing = 18;
        [Tooltip("Celestial button sizes (CelestialButton draws its art smaller as a whole below the art's own height).")]
        public Vector2 headingButtonSize = new Vector2(260, 110), footerButtonSize = new Vector2(300, 110);
        [Min(0)] public float bottomMargin = 40;
        public Color windowColor = new Color(.015f, .025f, .045f, .96f), windowEdgeColor = new Color(1, .79f, .36f, .45f), selectedColor = new Color(1, .79f, .36f, .9f), tabColor = new Color(1, 1, 1, .08f);

        static ProfileSettings current;
        public static ProfileSettings Current
        {
            get
            {
                if (!current) current = Resources.Load<ProfileSettings>("ProfileSettings");
                if (!current) throw new InvalidOperationException("Missing Resources/ProfileSettings. Run EcoSphere/Build Profiles Scene.");
                return current;
            }
        }

        public Sprite Icon(string id) { foreach (var entry in icons) if (entry.id == id) return entry.sprite; return null; }
        public Texture2D Texture(string id) { foreach (var entry in textures) if (entry.id == id) return entry.texture; return null; }
        // A complete look whose icon and texture are both in the catalog.
        public bool Resolves(ProfileLook look) => look.IsComplete && Icon(look.iconId) && Texture(look.textureId);

        public void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new InvalidOperationException("Profile settings: " + message); }
            Expect(icons.Count > 0 && textures.Count > 0, "there are profile icons and textures");
            var ids = new HashSet<string>();
            foreach (var entry in icons) Expect(entry != null && entry.sprite && !string.IsNullOrEmpty(entry.id) && ids.Add("icon:" + entry.id), "icons need unique ids and sprites");
            foreach (var entry in textures) Expect(entry != null && entry.texture && !string.IsNullOrEmpty(entry.id) && ids.Add("texture:" + entry.id), "textures need unique ids and images");
            // Runtime art stays within 256 px.
            foreach (var entry in icons) Expect(Mathf.Max(entry.sprite.texture.width, entry.sprite.texture.height) <= 256, entry.id + " exceeds 256 px");
            foreach (var entry in textures) Expect(Mathf.Max(entry.texture.width, entry.texture.height) <= 256, entry.id + " exceeds 256 px");
        }
    }
}
