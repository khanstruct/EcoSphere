using System;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // Bakes the outlined notice look (VisualizerStyle: dark outline and drop shadow) into a saved material on the HUD font,
    // so builds include that text shader variant. The natural-element title uses it.
    public static class OutlinedTextTools
    {
        const string MaterialPath = "Assets/EcoSphere/Fonts/Outlined notice.mat";

        public static void Configure()
        {
            var style = Resources.Load<VisualizerStyle>("VisualizerStyle");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontTools.FontAssetPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) { material = new Material(font.material) { name = "Outlined notice" }; AssetDatabase.CreateAsset(material, MaterialPath); }
            material.CopyPropertiesFromMaterial(font.material);
            style.ApplyNoticeLook(material);
            EditorUtility.SetDirty(material);
            style.noticeMaterial = material; EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            var style = Resources.Load<VisualizerStyle>("VisualizerStyle");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontTools.FontAssetPath);
            var material = style.noticeMaterial;
            if (!material || !EditorUtility.IsPersistent(material) || material.mainTexture != font.atlasTexture ||
                !material.IsKeywordEnabled(ShaderUtilities.Keyword_Outline) || !material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay) ||
                !Mathf.Approximately(material.GetFloat(ShaderUtilities.ID_OutlineWidth), style.noticeOutline))
                throw new Exception("Outlined notice material must be a saved HUD-font material with the style's outline and shadow");
            Debug.Log("ECOSPHERE_OUTLINED_TEXT_PASSED: saved outline + shadow material on the HUD font atlas");
        }
    }
}
