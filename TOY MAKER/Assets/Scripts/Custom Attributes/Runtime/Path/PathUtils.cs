using System;
using System.IO;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace CustomAttributes
{
    public static class PathUtils
    {
        /// <summary>
        /// Converts a relative to the current project's Assets folder path to an absolute system path
        /// </summary>
        /// <exception cref="ArgumentException">provided path does not lead to the current project's Assets folder</exception>
        public static string AssetToSystemPath(string assetPath)
        {
            if (assetPath.StartsWith("Assets"))
            {
                string dataPath = Application.dataPath;
                return (dataPath[..^6] + assetPath).Replace('/', Path.DirectorySeparatorChar);
            }
            else
            {
                throw new ArgumentException("Provided path should start from the current project's \"Assets\" folder",
                    nameof(assetPath));
            }
        }
        
        /// <summary>
        /// Converts an absolute path to a path relative to the current project's Assets folder
        /// </summary>
        /// <exception cref="ArgumentException">provided path does not lead to the current project's Assets folder</exception>
        public static string SystemToAssetPath(string systemPath)
        {
            systemPath = systemPath.Replace('\\', '/');
            string dataPath = Application.dataPath;
            if (systemPath.StartsWith(dataPath))
            {
                return systemPath[(Application.dataPath.Length - 6)..].Replace(Path.DirectorySeparatorChar, '/');
            }
            else
            {
                throw new ArgumentException("Provided path does not lead to the current project's \"Assets\" folder",
                    nameof(systemPath));
            }
        }

        #if UNITY_EDITOR

        public static string OpenFilePanel(string title, string fileExtension, string fileSystemPath,
            Environment.SpecialFolder defaultFileDirectory = Environment.SpecialFolder.Desktop)
        {
            // EditorUtility.OpenFilePanel ignores the provided file name and always shows up with no files selected.
            // So only default directory matters
            string fileDirectory;

            if (string.IsNullOrEmpty(fileSystemPath))
            {
                fileDirectory = Environment.GetFolderPath(defaultFileDirectory);
            }
            else
            {
                // Ensuring absolute paths have system (non-Unity) separators
                fileSystemPath = fileSystemPath.Replace('/', Path.DirectorySeparatorChar);
                fileDirectory = Path.GetDirectoryName(fileSystemPath);
            }

            string newFileSystemPath = EditorUtility.OpenFilePanel(title, fileDirectory, fileExtension);

            return string.IsNullOrEmpty(newFileSystemPath)
                ? fileSystemPath
                : newFileSystemPath.Replace('/', Path.DirectorySeparatorChar);
        }

        public static string OpenFolderPanel(string title, string folderSystemPath,
            string defaultFolderName = "",
            Environment.SpecialFolder defaultFolderDirectory = Environment.SpecialFolder.Desktop)
        {
            // Unlike EditorUtility.OpenFilePanel, EditorUtility.OpenFolderPanel can show up with a default selected folder.
            // So folder name matters again.
            // God, why are these jerks from Unity Technologies are so inconsistent?
            string folderDirectory;
            string folderName;

            if (string.IsNullOrEmpty(folderSystemPath))
            {
                folderDirectory = Environment.GetFolderPath(defaultFolderDirectory);
                folderName = defaultFolderName;
            }
            else
            {
                // Ensuring absolute paths have system (non-Unity) separators
                folderSystemPath = folderSystemPath.Replace('/', Path.DirectorySeparatorChar);
                folderDirectory = Path.GetDirectoryName(folderSystemPath);
                folderName = Path.GetFileName(folderSystemPath);
            }

            string newFolderSystemPath = EditorUtility.OpenFolderPanel(title, folderDirectory, folderName);

            return string.IsNullOrEmpty(newFolderSystemPath)
                ? folderSystemPath
                : newFolderSystemPath.Replace('/', Path.DirectorySeparatorChar);
        }

        public static string OpenFilePanelInProject(string title, string fileExtension, string fileAssetPath,
            string defaultFileAssetPath = "Assets/")
        {
            string path = fileAssetPath.StartsWith("Assets") ? fileAssetPath : defaultFileAssetPath;
            string fileDirectory = Path.GetDirectoryName(path);

            while (true)
            {
                string newFileSystemPath = EditorUtility.OpenFilePanel(title, fileDirectory, fileExtension);

                // User clicked cancel. Return initial path.
                if (string.IsNullOrEmpty(newFileSystemPath))
                    return fileAssetPath;

                // User chose a valid file. Return it relative to assets path.
                if (newFileSystemPath.StartsWith(Application.dataPath))
                    return SystemToAssetPath(newFileSystemPath);

                // User chose invalid folder. If they clicked OK, continue loop, else return the original path.
                if (!EditorUtility.DisplayDialog("Message", "You must choose a file within the \"Assets\".", "OK",
                        "Cancel"))
                    return fileAssetPath;
            }
        }

        public static string OpenFolderPanelInProject(string title, string folderAssetPath,
            string defaultFolderAssetPath = "Assets/")
        {
            string path = folderAssetPath.StartsWith("Assets") ? folderAssetPath : defaultFolderAssetPath;

            string folderDirectory = Path.GetDirectoryName(path);
            string folderName = Path.GetFileName(path);

            while (true)
            {
                string newFolderSystemPath = EditorUtility.OpenFolderPanel(title, folderDirectory, folderName);

                // User clicked cancel. Return initial path.
                if (string.IsNullOrEmpty(newFolderSystemPath))
                    return folderAssetPath;

                // User chose a valid folder. Return it relative to assets path.
                if (newFolderSystemPath.StartsWith(Application.dataPath))
                    return SystemToAssetPath(newFolderSystemPath);

                // User chose invalid folder. If they clicked OK, continue loop, else return the original path.
                if (!EditorUtility.DisplayDialog("Message", "You must choose a folder within the \"Assets\".", "OK",
                        "Cancel"))
                    return folderAssetPath;
            }
        }
        
        public static string SaveFilePanel(string title, string fileExtension, string fileSystemPath,
            string defaultFileName = "New File",
            Environment.SpecialFolder defaultFileDirectory = Environment.SpecialFolder.Desktop)
        {
            string fileDirectory;
            string fileName;
            
            if (string.IsNullOrEmpty(fileSystemPath))
            {
                fileDirectory = Environment.GetFolderPath(defaultFileDirectory);
                fileName = defaultFileName;
            }
            else
            {
                fileSystemPath = fileSystemPath.Replace('/', Path.DirectorySeparatorChar);
                fileDirectory = Path.GetDirectoryName(fileSystemPath);
                fileName = Path.GetFileNameWithoutExtension(fileSystemPath);
            }
            
            string newFileSystemPath =
                EditorUtility.SaveFilePanel(title, fileDirectory, fileName, fileExtension);

            return string.IsNullOrEmpty(newFileSystemPath)
                ? fileSystemPath
                : newFileSystemPath.Replace('/', Path.DirectorySeparatorChar);
        }
        
        public static string SaveFolderPanel(string title, string folderSystemPath,
            string defaultFolderName = "New Folder",
            Environment.SpecialFolder defaultFolderDirectory = Environment.SpecialFolder.Desktop)
        {
            Debug.Log(nameof(SaveFolderPanel));
            
            string folderDirectory;
            string folderName;
            
            if (string.IsNullOrEmpty(folderSystemPath))
            {
                folderSystemPath = folderSystemPath.Replace('/', Path.DirectorySeparatorChar);
                folderDirectory = Environment.GetFolderPath(defaultFolderDirectory);
                folderName = defaultFolderName;
            }
            else
            {
                folderDirectory = Path.GetDirectoryName(folderSystemPath);
                folderName = Path.GetFileNameWithoutExtension(folderSystemPath);
            }
            
            string newFolderSystemPath =
                EditorUtility.SaveFolderPanel(title, folderDirectory, folderName);

            return string.IsNullOrEmpty(newFolderSystemPath)
                ? folderSystemPath
                : newFolderSystemPath.Replace('/', Path.DirectorySeparatorChar);
        }
        
        public static string SaveFilePanelInProject(string title, string fileExtension, string fileAssetPath,
            string defaultFileAssetPath = "Assets/New File")
        {
            string path = fileAssetPath.StartsWith("Assets") ? fileAssetPath : defaultFileAssetPath;
            
            string fileDirectory = Path.GetDirectoryName(path);
            string fileName = Path.GetFileNameWithoutExtension(path);

            string newFileAssetPath =
                EditorUtility.SaveFilePanelInProject(title, fileName, fileExtension, "message", fileDirectory);

            return string.IsNullOrEmpty(newFileAssetPath) ? fileAssetPath : newFileAssetPath;
        }
        
        public static string SaveFolderPanelInProject(string title, string folderAssetPath,
            string defaultFolderAssetPath = "Assets/New Folder")
        {
            string path = folderAssetPath.StartsWith("Assets") ? folderAssetPath : defaultFolderAssetPath;
            
            string folderDirectory = Path.GetDirectoryName(path);
            string folderName = Path.GetFileName(path);
            
            while (true)
            {
                // if folder = string.Empty, opens the project location (right before "Assets")
                // if folder = "Assets", opens the project's "Assets" folder
                // if folder = "Absolute system path", opens that path
                // returns path with \ directory separator char
                string newFolderSystemPath = EditorUtility.SaveFolderPanel(title, folderDirectory, folderName);
                
                // User clicked cancel. Return initial path.
                if (string.IsNullOrEmpty(newFolderSystemPath))
                    return folderAssetPath;
                
                // User chose a valid folder. Return it relative to assets path.
                if (newFolderSystemPath.StartsWith(Application.dataPath))
                    return SystemToAssetPath(newFolderSystemPath);
                
                // User chose invalid folder. If they clicked OK, continue loop, else return the original path.
                if (!EditorUtility.DisplayDialog("Message", "You must choose a folder within the \"Assets\".", "OK", "Cancel"))
                    return folderAssetPath;
            }
        }

        #endif
    }
}