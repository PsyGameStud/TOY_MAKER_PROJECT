#if UNITY_EDITOR

using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEditor;

namespace CustomAttributes
{
    public static class Paths
    {
        public const string PACKAGE_DATA_PATH = "Packages/com.artdock.attributes/Data";

        private const string ASSETS_PREFIX = "Assets/";
        private const string PACKAGES_PREFIX = "Packages/";
        private const string DATA_FOLDER_NAME = "Data";

        private static string _dataDirectory;

        public static string DataDirectory => _dataDirectory ??= ResolveDataDirectory();

        public static bool IsDataDirectoryWritable => DataDirectory.StartsWith(ASSETS_PREFIX, StringComparison.Ordinal);

        public static string DICE_ICON_PATH => SkinnedIcon("Dice Icon");
        public static string TWO_DICES_ICON_PATH => SkinnedIcon("TwoDices Icon");
        public static string FILE_ICON_PATH => SkinnedIcon("File Icon");
        public static string FOLDER_ICON_PATH => SkinnedIcon("Folder Icon");

        public static string FADED_BACKGROUND_NONE => $"{DataDirectory}/FadedBackground None.png";
        public static string FADED_BACKGROUND_LEFT => $"{DataDirectory}/FadedBackground Left.png";
        public static string FADED_BACKGROUND_RIGHT => $"{DataDirectory}/FadedBackground Right.png";
        public static string FADED_BACKGROUND_BOTH => $"{DataDirectory}/FadedBackground Both.png";

        public static string HEADER_BACKGROUND_PALETTE => $"{DataDirectory}/Header Background Palette.asset";
        public static string HEADER_TEXT_PALETTE => $"{DataDirectory}/Header Text Palette.asset";
        public static string LINE_PALETTE => $"{DataDirectory}/Line Palette.asset";
        public static string CURVE_PALETTE => $"{DataDirectory}/Curve Palette.asset";

        private static string SkinnedIcon(string name)
        {
            string prefix = EditorGUIUtility.isProSkin ? "d_" : string.Empty;
            return $"{DataDirectory}/{prefix}{name}.png";
        }

        private static string ResolveDataDirectory()
        {
            string fromSource = ResolveFromSourceFile();

            if (!string.IsNullOrEmpty(fromSource) && AssetDatabase.IsValidFolder(fromSource))
                return fromSource;

            return PACKAGE_DATA_PATH;
        }

        private static string ResolveFromSourceFile([CallerFilePath] string sourcePath = "")
        {
            if (string.IsNullOrEmpty(sourcePath))
                return null;

            string directory = Path.GetDirectoryName(sourcePath);
            directory = Path.GetDirectoryName(directory);
            directory = Path.GetDirectoryName(directory);

            if (string.IsNullOrEmpty(directory))
                return null;

            string root = ToProjectRelative(directory);

            return string.IsNullOrEmpty(root) ? null : $"{root}/{DATA_FOLDER_NAME}";
        }

        private static string ToProjectRelative(string absolutePath)
        {
            string normalized = absolutePath.Replace('\\', '/').TrimEnd('/');

            if (normalized.StartsWith(ASSETS_PREFIX, StringComparison.Ordinal)
                || normalized.StartsWith(PACKAGES_PREFIX, StringComparison.Ordinal))
                return normalized;

            int index = normalized.IndexOf("/" + ASSETS_PREFIX, StringComparison.Ordinal);

            if (index < 0)
                index = normalized.IndexOf("/" + PACKAGES_PREFIX, StringComparison.Ordinal);

            return index < 0 ? null : normalized.Substring(index + 1);
        }
    }
}

#endif
