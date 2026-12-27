using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace CustomAttributes
{
    public class AssetSelectorWindow : ScriptableObject, ISearchWindowProvider
    {
        private string _searchFilter;
        public event System.Action<Object> Selected;

        public void Initialize(string searchFilter)
        {
            _searchFilter = searchFilter;
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            List<Object> assets = AssetDatabase.FindAssets(_searchFilter)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(path => AssetDatabase.LoadAssetAtPath(path, typeof(Object)))
                .Select(obj => obj)
                .OrderBy(a => a.name)
                .ToList();

            List<SearchTreeEntry> tree = new();

            tree.Add(new SearchTreeGroupEntry(new GUIContent("Select")));

            foreach (Object asset in assets)
            {
                tree.Add(new SearchTreeEntry(new GUIContent(asset.name))
                {
                    userData = asset,
                    level = 1
                });
            }

            return tree;
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            Selected?.Invoke(entry.userData as Object);
            return true;
        }
    }
}