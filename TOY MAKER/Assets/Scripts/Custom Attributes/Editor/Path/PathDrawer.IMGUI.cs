using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class PathDrawer
    {
        private const float PADDING = 2f;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }
            
            Initialize();
            ComputeRects(ref position, out Rect buttonRect);
            
            // Drawing a text field
            
            EditorGUI.BeginProperty(position, label, property);
            
            EditorGUI.BeginChangeCheck();
            string newPath = EditorGUI.TextField(position, label, property.stringValue);
            if (EditorGUI.EndChangeCheck())
            {
                if (_atr.AllowTyping && newPath != property.stringValue)
                {
                    property.stringValue = newPath;
                }
            }
            
            EditorGUI.EndProperty();
            
            // Drawing a button
            
            if (GUI.Button(buttonRect, _buttonContent, GUIUtils.IconButtonStyle))
            {
                if (_atr.Delayed)
                {
                    // we have to copy the property for the delayed call
                    // because when this attribute is used with arrays
                    // the originally provided will continue iterating
                    // and will have reached the array end by the time
                    // we enter the delayed method
                    EditorApplication.delayCall += () => { ShowPathPanelIMGUI(property.Copy()); };
                }
                else
                {
                    ShowPathPanelIMGUI(property);
                }
            }
        }
        
        private void ComputeRects(ref Rect position, out Rect buttonRect)
        {
            position.width -= _buttonWidth + PADDING;
            
            buttonRect = new Rect
            {
                x = position.xMax + PADDING,
                y = position.y,
                width = _buttonWidth,
                height = position.height
            };
        }
        
        private void ShowPathPanelIMGUI(SerializedProperty property)
        {
            SerializedObject so = property?.serializedObject;
            
            if (so == null)
                return;
            
            if (_atr.Delayed)
            {
                so.ApplyModifiedProperties();
                so.Update();
            }
            
            string newPath = string.Empty;
            string oldPath = property.stringValue;

            newPath = _atr.PathType switch
            {
                PathType.OpenAssetFile => PathUtils.OpenFilePanelInProject(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.OpenAssetFolder => PathUtils.OpenFolderPanelInProject(_atr.ButtonTooltip, oldPath),
                PathType.OpenSystemFile => PathUtils.OpenFilePanel(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.OpenSystemFolder => PathUtils.OpenFolderPanel(_atr.ButtonTooltip, oldPath),
                PathType.SaveAssetFile => PathUtils.SaveFilePanelInProject(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.SaveAssetFolder => PathUtils.SaveFolderPanelInProject(_atr.ButtonTooltip, oldPath),
                PathType.SaveSystemFile => PathUtils.SaveFilePanel(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.SaveSystemFolder => PathUtils.SaveFolderPanel(_atr.ButtonTooltip, oldPath),
                PathType.AssetFile => PathUtils.OpenFilePanelInProject(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.AssetFolder => PathUtils.OpenFolderPanelInProject(_atr.ButtonTooltip, oldPath),
                PathType.SystemFile => PathUtils.OpenFilePanel(_atr.ButtonTooltip, _atr.Extension, oldPath),
                PathType.SystemFolder => PathUtils.OpenFolderPanel(_atr.ButtonTooltip, oldPath),
                _ => newPath
            };
            
            if (newPath == oldPath)
                return;
            
            property.stringValue = newPath;
            
            if (_atr.Delayed)
            {
                so.ApplyModifiedProperties();
            }
        }
    }
}