#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomAttributes.Editor
{
    public partial class PathDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                return new Label(INVALID_TYPE_MESSAGE.text);
            }
            
            Initialize();
            
            VisualElement container = new()
            {
                style = { flexDirection = FlexDirection.Row }
            };
            
            TextField field = new(preferredLabel)
            {
                tooltip = property.tooltip,
                bindingPath = property.propertyPath,
                style =
                {
                    flexGrow = 1f,
                    flexShrink = 1f,
                    marginRight = 2f,
                }
            };
            
            field.AddToClassList(TextField.alignedFieldUssClassName);
            
            Button button = new()
            {
                tooltip = _atr.ButtonTooltip,
                style =
                {
                    paddingLeft = 1f,
                    paddingRight = 1f,
                    paddingTop = 1f,
                    paddingBottom = 1f,
                    marginRight = 0f,
                    marginLeft = 0f,
                    width = _buttonWidth,
                }
            };

            Image image = new()
            {
                image = _buttonContent.image,
                scaleMode = ScaleMode.StretchToFill,
                style =
                {
                    height = 14,
                    flexGrow = 0f,
                    flexShrink = 0f
                }
            };
            
            ButtonClickArgs args = new(field, property);
            button.RegisterCallback<ClickEvent, ButtonClickArgs>(OnButtonClicked, args);
            
            button.Add(image);
            container.Add(field);
            container.Add(button);
            
            return container;
        }

        private void OnButtonClicked(ClickEvent evt, ButtonClickArgs args)
        {
            if (_atr.Delayed)
            {
                EditorApplication.delayCall += () => { ShowPathPanelUIToolkit(args.Property.Copy(), args.Field); };
            }
            else
            {
                ShowPathPanelUIToolkit(args.Property, args.Field);
            }
        }
        
        private void ShowPathPanelUIToolkit(SerializedProperty property, TextField field)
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
            
            if (_atr.Delayed)
            {
                property.stringValue = newPath;
                so.ApplyModifiedProperties();
                field.SetValueWithoutNotify(newPath);
            }
            else
            {
                field.value = newPath;
            }
        }

        private class ButtonClickArgs
        {
            public TextField Field;
            public SerializedProperty Property;
            
            public ButtonClickArgs(TextField field, SerializedProperty property)
            {
                Field = field;
                Property = property;
            }
        }
    }
}

#endif