using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(PathAttribute))]
    public partial class PathDrawer : PropertyDrawer
    {
        private const float FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO = 1.1f;
        private const float FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO = 0.88f;
        
        private static readonly GUIContent INVALID_TYPE_MESSAGE =
            new($"{nameof(PathAttribute)} is only compatible with string type");
        
        private static Texture2D _fileIcon;
        private static Texture2D _folderIcon;
        
        private PathAttribute _atr;
        private GUIContent _buttonContent;
        private float _buttonWidth;
        private bool _isInitialized;

        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (PathAttribute)attribute;
            
            GUIUtils.GetEditorIcon(ref _fileIcon, "File Icon");
            GUIUtils.GetEditorIcon(ref _folderIcon, "Folder Icon");

            _buttonWidth = GetButtonWidth();
            _buttonContent = GetButtonContent();
            
            _isInitialized = true;
        }
        
        private float GetButtonWidth()
        {
            float widthToHeightRatio = _atr.PathType switch
            {
                PathType.OpenAssetFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.OpenAssetFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.OpenSystemFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.OpenSystemFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SaveAssetFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SaveAssetFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SaveSystemFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SaveSystemFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.AssetFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.AssetFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SystemFile => FILE_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                PathType.SystemFolder => FOLDER_BUTTON_WIDTH_TO_HEIGHT_RATIO,
                _ => 1f
            };
            
            return MathUtils.RoundToEven(widthToHeightRatio * EditorGUIUtility.singleLineHeight);
        }
        
        private GUIContent GetButtonContent()
        {
            Texture2D icon = _atr.PathType switch
            {
                PathType.OpenAssetFile => _fileIcon,
                PathType.OpenAssetFolder => _folderIcon,
                PathType.OpenSystemFile => _fileIcon,
                PathType.OpenSystemFolder => _folderIcon,
                PathType.SaveAssetFile => _fileIcon,
                PathType.SaveAssetFolder => _folderIcon,
                PathType.SaveSystemFile => _fileIcon,
                PathType.SaveSystemFolder => _folderIcon,
                PathType.AssetFile => _fileIcon,
                PathType.AssetFolder => _folderIcon,
                PathType.SystemFile => _fileIcon,
                PathType.SystemFolder => _folderIcon,
                _ => Texture2D.whiteTexture
            };
            
            return new GUIContent(icon, _atr.ButtonTooltip);
        }
    }
}