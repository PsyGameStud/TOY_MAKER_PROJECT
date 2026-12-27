using System;
using System.Collections.Generic;
using System.Linq;
using Toys.Geometry;
using Toys.Model;
using UnityEditor;
using UnityEngine;

namespace Core.Editor.Toys
{
    /// <summary>
    /// Собирает части выкройки из модели Blender. В модели: пустышка «Часть» (парные — «Часть_R» и «Часть_L»),
    /// под ней «…_Front» и «…_Back»; место шва — пустышка «Часть_JointTo_Основа», её верх смотрит от основы к части.
    /// </summary>
    public static class ToyBlueprintImporter
    {
        private const string MENU = "Core Engine/Toys/Import Blueprint From Model";
        private const string JOINT = "_JointTo_";

        [MenuItem(MENU)]
        private static void ImportSelected()
        {
            var model = (GameObject)Selection.activeObject;
            string path = $"Assets/Data/Toys/Toy_{model.name}.asset";
            var blueprint = AssetDatabase.LoadAssetAtPath<ToyBlueprint>(path);
            if (blueprint == null)
            {
                blueprint = ScriptableObject.CreateInstance<ToyBlueprint>();
                AssetDatabase.CreateAsset(blueprint, path);
            }

            Import(model, blueprint);
            AssetDatabase.SaveAssets();
            Selection.activeObject = blueprint;
        }

        [MenuItem(MENU, true)]
        private static bool CanImport() =>
            Selection.activeObject is GameObject model && AssetDatabase.GetAssetPath(model).StartsWith(ToyModelPostprocessor.FOLDER);

        public static void Import(GameObject model, ToyBlueprint blueprint)
        {
            var parts = new List<ToyPart>();
            float lowest = float.MaxValue;
            Transform[] all = model.GetComponentsInChildren<Transform>();

            foreach (Transform root in all)
            {
                MeshFilter front = Half(root, "_Front"), back = Half(root, "_Back");
                if (front == null || back == null)
                    continue;

                var part = new ToyPart
                {
                    Id = root.name,
                    Pattern = root.name.EndsWith("_R") || root.name.EndsWith("_L") ? root.name[..^2] : root.name,
                    Front = front.sharedMesh,
                    Back = back.sharedMesh,
                    Position = root.localPosition,
                    Rotation = root.localEulerAngles,
                };

                Transform joint = all.FirstOrDefault(item => item.name.StartsWith(root.name + JOINT));
                if (joint != null)
                {
                    part.Parent = joint.name[(root.name + JOINT).Length..];
                    part.JointPosition = joint.localPosition;
                    part.JointAxis = joint.localRotation * Vector3.up;
                }

                // Сразу проверяем, что из половин получается шов: ошибка с названием детали понятнее, чем пустая часть в игре.
                PartGeometry.FromMeshes(part.Front, part.Back, 0.16f, 0.07f);
                foreach (Vector3 vertex in part.Front.vertices.Concat(part.Back.vertices))
                    lowest = Mathf.Min(lowest, (root.localPosition + root.localRotation * vertex).y);
                parts.Add(part);
            }

            if (parts.Count(part => string.IsNullOrEmpty(part.Parent)) != 1)
                throw new InvalidOperationException($"[ToyBlueprintImporter] '{model.name}': exactly one part must have no joint — the base of the figure.");
            foreach (ToyPart part in parts)
            {
                if (!string.IsNullOrEmpty(part.Parent) && parts.All(other => other.Id != part.Parent))
                    throw new InvalidOperationException($"[ToyBlueprintImporter] '{part.Id}' is sewn to an unknown part '{part.Parent}'.");
            }

            blueprint.SetParts(parts, -lowest);
            EditorUtility.SetDirty(blueprint);
            Debug.Log($"[ToyBlueprintImporter] {model.name}: {parts.Count} parts, {blueprint.GetPatterns().Count} patterns.");
        }

        private static MeshFilter Half(Transform root, string suffix)
        {
            Transform child = root.Find(root.name + suffix);
            return child != null ? child.GetComponent<MeshFilter>() : null;
        }
    }
}
