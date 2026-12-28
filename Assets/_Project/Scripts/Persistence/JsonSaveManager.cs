using System;
using System.IO;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Persistence
{
    /// <summary>
    /// Local persistent world serializer (JSON under Application.persistentDataPath).
    /// Saves Stage 1+2 state: survival, inventory, permadeath legacy markers, placed buildings, storage crates, and crop plots.
    /// </summary>
    public sealed class JsonSaveManager : MonoBehaviour
    {
        [SerializeField] private string saveFileName = "afterfall_solo_save.json";

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);

        private string BackupPath => SaveFilePath + ".bak";
        private string TempPath => SaveFilePath + ".tmp";

        public bool HasSaveFile() => File.Exists(SaveFilePath) || File.Exists(BackupPath);

        public bool Save(SaveData data)
        {
            if (data == null) return false;
            try
            {
                DateTime nowUtc = DateTime.UtcNow;
                data.SavedAtUtcTicks = nowUtc.Ticks;
                data.SavedAtUtc = nowUtc.ToString("O");

                string json = JsonUtility.ToJson(data, true);
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                // Write to a temporary file first so a crash cannot leave a half-written save.
                File.WriteAllText(TempPath, json);
                if (File.Exists(SaveFilePath))
                {
                    File.Copy(SaveFilePath, BackupPath, true);
                    File.Delete(SaveFilePath);
                }
                File.Move(TempPath, SaveFilePath);
                EventBus.Publish(new GameSavedEvent(SaveFilePath, true));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Afterfall] Failed to save game: {ex.Message}");
                EventBus.Publish(new GameSavedEvent(SaveFilePath, false));
                return false;
            }
        }

        public bool TryLoad(out SaveData data)
        {
            if (TryRead(SaveFilePath, out data)) return true;

            if (File.Exists(SaveFilePath))
            {
                // Keep the unreadable file for recovery and stop it from replacing the good backup.
                try
                {
                    File.Copy(SaveFilePath, SaveFilePath + ".corrupt", true);
                    File.Delete(SaveFilePath);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Afterfall] Failed to set corrupt save aside: {ex.Message}");
                }
            }

            return TryRead(BackupPath, out data);
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;

            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Afterfall] Failed to load save: {ex.Message}");
                return false;
            }
        }

        /// <summary>Sets the current world aside (kept as .old) so that a new game starts clean.</summary>
        public bool ArchiveSave()
        {
            try
            {
                string source = File.Exists(SaveFilePath) ? SaveFilePath : BackupPath;
                if (File.Exists(source)) File.Copy(source, SaveFilePath + ".old", true);
                DeleteSave();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Afterfall] Failed to archive save: {ex.Message}");
                return false;
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
    }
}
