using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace CustomAttributes
{    
    public class SubclassSelectorWindow : ScriptableObject, ISearchWindowProvider
    {
        public Type Type { get; set; }
        
        public event Action<Type> Selected;
        
        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            List<SearchTreeEntry> tree = new()
            {
                new SearchTreeGroupEntry(new GUIContent("Select")),
                new SearchTreeEntry(new GUIContent("   Null"))
                {
                    userData = null,
                    level = 1
                }
            };
            
            foreach (Type type in TypeCache.GetTypesDerivedFrom(Type).Where(t => !t.IsAbstract && !t.IsInterface))
            {
                tree.Add(new SearchTreeEntry(new GUIContent(FormatTypeName(type)))
                {
                    userData = type,
                    level = 1
                });
            }

            return tree;
        }
        
        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            Selected?.Invoke(entry.userData as Type);
            return true;
        }
        
        private string FormatTypeName(Type type)
        {
            SubclassSelectorLabel customLabel =
                Attribute.GetCustomAttribute(type, typeof(SubclassSelectorLabel)) as SubclassSelectorLabel;
            return $"   {(customLabel is null ? ObjectNames.NicifyVariableName(type.Name) : customLabel.Label)}";
        }
    }
}