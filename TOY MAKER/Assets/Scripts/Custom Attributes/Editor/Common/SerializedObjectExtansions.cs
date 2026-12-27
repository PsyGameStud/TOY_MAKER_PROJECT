using UnityEditor;

namespace CustomAttributes
{
    public static class SerializedObjectExtensions
    {
        /// <summary>
        /// A stupid workaround to trigger SerializedObject.hasModifiedProperties
        /// </summary>
        /// <param name="serializedObject"></param>
        /// <returns></returns>
        public static void TriggerHasModifiedProperties(this SerializedObject serializedObject)
        {
            SerializedProperty nameProp = serializedObject.FindProperty("m_Name");
            
            if (nameProp == null)
                return;
            
            string name = nameProp.stringValue;
            nameProp.stringValue = " ";
            nameProp.stringValue = name;
        }
    }
}