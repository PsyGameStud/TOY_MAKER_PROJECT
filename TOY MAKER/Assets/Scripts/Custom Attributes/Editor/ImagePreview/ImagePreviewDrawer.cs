using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(ImagePreviewAttribute))]
    public partial class ImagePreviewDrawer : PropertyDrawer
    {
        private const float PROPERTY_HEIGHT = 64f;
        
        private static readonly HashSet<Type> ALLOWED_TYPES = new()
        {
            typeof(Texture), typeof(Texture2D), typeof(Texture3D), typeof(Cubemap), typeof(Texture2DArray),
            typeof(CubemapArray), typeof(RenderTexture), typeof(Sprite)
        };
        
        private bool _initialized;
        private Type _propertyType;
        private bool _typeIsInvalid;
        private float _propertyHeight;
        
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(ImagePreviewAttribute)} is only compatible with the types derived from Texture and Sprite.";

        private void Initialize()
        {
            if (_initialized)
                return;
            
            _propertyType = fieldInfo.GetSerializedFieldType();

            if (ALLOWED_TYPES.Contains(_propertyType))
            {
                _propertyHeight = PROPERTY_HEIGHT;
            }
            else
            {
                _propertyHeight = EditorGUIUtility.singleLineHeight;
                _typeIsInvalid = true;
            }
            
            _initialized = true;
        }
    }
}