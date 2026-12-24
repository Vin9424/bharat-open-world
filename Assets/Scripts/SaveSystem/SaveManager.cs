using System;
using System.IO;
using UnityEngine;

namespace BharatOpenWorld.SaveSystem
{
    /// <summary>
    /// Persistent versioned JSON save manager using atomic temp-file writes and backup recovery
    /// so Android app kills never corrupt player progress.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "bharat_openworld_save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => SavePath + ".tmp";
        private static string BackupPath => SavePath + ".bak";

        public static bool HasSaveFile() => File.Exists(SavePath);

        public static bool Save(GameSaveData data)
        {
            if (data == null) return false;
            try
            {
                data.schemaVersion = GameSaveData.CurrentSchemaVersion;
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                GameSaveData.SanitizeAndMigrate(data);

                string json = JsonUtility.ToJson(data, true);
                string dir = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath))
                    File.Copy(SavePath, BackupPath, true);
                if (File.Exists(SavePath))
                    File.Delete(SavePath);
                File.Move(TempPath, SavePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {ex.Message}");
                return false;
            }
        }

        public static GameSaveData LoadOrCreate()
        {
            GameSaveData loaded = TryRead(SavePath) ?? TryRead(BackupPath);
            if (loaded != null)
                return GameSaveData.SanitizeAndMigrate(loaded);
            return GameSaveData.CreateDefault();
        }

        private static GameSaveData TryRead(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<GameSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Could not read {path}: {ex.Message}");
                return null;
            }
        }
    }
}
