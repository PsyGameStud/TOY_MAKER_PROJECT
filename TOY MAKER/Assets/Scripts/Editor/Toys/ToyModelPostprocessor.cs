using UnityEditor;

namespace Core.Editor.Toys
{
    /// <summary>Модели выкроек читаются кодом (край, отверстия, развёртка) — настройки импорта ставятся сами.</summary>
    public class ToyModelPostprocessor : AssetPostprocessor
    {
        public const string FOLDER = "Assets/Data/Toys/Models/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(FOLDER))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
        }
    }
}
