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

        public bool HasSaveFile() => File.Exists(SaveFilePath);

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
                File.WriteAllText(SaveFilePath, json);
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
            data = null;
            if (!HasSaveFile()) return false;

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                data = JsonUtility.FromJson<SaveData>(json);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Afterfall] Failed to load save: {ex.Message}");
                return false;
            }
        }

        public void DeleteSave()
        {
            if (HasSaveFile()) File.Delete(SaveFilePath);
        }
    }
}
