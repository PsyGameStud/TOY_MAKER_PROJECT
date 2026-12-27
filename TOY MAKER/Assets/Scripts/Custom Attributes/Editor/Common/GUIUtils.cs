using System;
using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public static class GUIUtils
    {
        public const string MULTIPLE_VALUES_DASH = "\u2014";

        private static GUIStyle _iconButton;

        public static void GetEditorPalette(ref Palette palette, string name)
        {
            if (palette)
                return;

            string path = $"{Paths.DataDirectory}/{name}.asset";
            palette = AssetDatabase.LoadAssetAtPath<Palette>(path);

            if (palette)
                return;

            palette = ScriptableObject.CreateInstance<Palette>();
            palette.ApplyDefaults();

            if (!Paths.IsDataDirectoryWritable || !AssetDatabase.IsValidFolder(Paths.DataDirectory))
            {
                Debug.LogWarning($"[CustomAttributes] Palette '{name}' is missing at '{path}' and the folder is not writable. Using default colors.");
                return;
            }

            try
            {
                AssetDatabase.CreateAsset(palette, path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[CustomAttributes] Could not create palette '{name}' at '{path}'. Using default colors. {exception.Message}");
            }
        }

        public static void GetEditorIcon(ref Texture2D icon, string name)
        {
            if (icon)
                return;

            string prefix = EditorGUIUtility.isProSkin ? "d_" : string.Empty;
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Paths.DataDirectory}/{prefix}{name}.png");

            if (!icon)
                icon = Texture2D.whiteTexture;
        }

        public static void GetEditorTexture(ref Texture2D texture, string name)
        {
            if (texture)
                return;

            texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Paths.DataDirectory}/{name}.png");

            if (!texture)
                texture = Texture2D.whiteTexture;
        }

        public static GUIStyle IconButtonStyle
        {
            get
            {
                _iconButton ??= new GUIStyle(GUI.skin.button)
                {
                    padding = new RectOffset(1, 1, 1, 1)
                };
                return _iconButton;
            }
        }
    }
}
