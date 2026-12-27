using System;
using System.IO;
using Core.DI.Dependency;
using UnityEngine;

namespace Core.Services.Saves
{
    /// <summary>
    /// Сохранения в JSON, по файлу на слот. Запись сначала идёт во временный файл, прежняя версия остаётся запасной:
    /// выключение посреди записи не портит сохранение.
    /// </summary>
    public sealed class SaveService : IDependency
    {
        private const string BACKUP = ".bak";

        /// <summary>Папка внутри persistentDataPath; автотесты пишут в свою, чтобы не задеть сохранение игрока.</summary>
        public static string FolderName { get; set; } = "Saves";

        private static string PathOf(string slot) => Path.Combine(Application.persistentDataPath, FolderName, slot + ".json");

        public bool Exists(string slot) => File.Exists(PathOf(slot)) || File.Exists(PathOf(slot) + BACKUP);

        public void Save<T>(string slot, T data)
        {
            string path = PathOf(slot), temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(temporary, JsonUtility.ToJson(data));
                if (File.Exists(path))
                    File.Replace(temporary, path, path + BACKUP);
                else
                    File.Move(temporary, path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveService] '{slot}' was not saved: {exception.Message}");
            }
        }

        /// <summary>false — сохранения нет или обе копии не читаются.</summary>
        public bool TryLoad<T>(string slot, out T data) where T : class
        {
            string path = PathOf(slot);
            data = Read<T>(path) ?? Read<T>(path + BACKUP);
            return data != null;
        }

        public void Delete(string slot)
        {
            File.Delete(PathOf(slot));
            File.Delete(PathOf(slot) + BACKUP);
        }

        private static T Read<T>(string path) where T : class
        {
            if (!File.Exists(path))
                return null;

            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SaveService] '{path}' is damaged: {exception.Message}");
                return null;
            }
        }
    }
}
