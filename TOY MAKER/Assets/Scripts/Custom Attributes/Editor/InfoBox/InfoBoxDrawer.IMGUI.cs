using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class InfoBoxDrawer
    {
        private const float HEIGHT_ADD = 6f;
        
        public override void OnGUI(Rect position)
        {
            InfoBoxAttribute atr = (InfoBoxAttribute)attribute;
            
            position = EditorGUI.IndentedRect(position);
            
            position.height -= EditorGUIUtility.standardVerticalSpacing;
            position.height -= atr.TopIndent + atr.BottomIndent;
            position.y += atr.TopIndent;
            
            EditorGUI.HelpBox(position, atr.Message, (MessageType)atr.Type);
        }

        public override float GetHeight()
        {
            InfoBoxAttribute atr = (InfoBoxAttribute)attribute;
            
            GUIContent stupidContent = EditorGUIUtility.IconContent("d_console.warnicon");
            stupidContent.text = atr.Message;
            
            float height = EditorStyles.helpBox.CalcHeight(new GUIContent(atr.Message), 1f);
            height = atr.TopIndent + atr.BottomIndent +
                     Mathf.Max(height + HEIGHT_ADD, EditorGUIUtility.singleLineHeight);
            
            return height;
        }
    }
}