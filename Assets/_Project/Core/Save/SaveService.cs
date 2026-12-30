using System;
using System.IO;
using UnityEngine;

namespace KitchenEmpire.Core.Save
{
    public interface ISaveService
    {
        bool HasSave();
        SaveData Load();
        SaveData CreateNew();
        void Save(SaveData data);
        void DeleteSave();
        string GetSavePath();
    }

    /// <summary>
    /// Single-slot JSON save. New Game overwrites by deleting and creating a new save.
    /// </summary>
    public sealed class SaveService : ISaveService
    {
        private const string FileName = "kitchenempire_save.json";

        public bool HasSave()
        {
            return File.Exists(GetSavePath());
        }

        public SaveData Load()
        {
            var path = GetSavePath();
            if (!File.Exists(path))
                throw new FileNotFoundException("No save file exists.", path);

            var json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<SaveData>(json);
            if (data == null)
                throw new InvalidOperationException("Failed to deserialize SaveData.");

            return data;
        }

        public SaveData CreateNew()
        {
            // Start with a clean default save.
            var data = new SaveData
            {
                SaveVersion = 1,
                CurrentDayIndex = 1,
                CashDollars = 0,
                ActiveRestaurantInstanceId = "",
                NextDayRestaurantInstanceId = "",
                Restaurants = new System.Collections.Generic.List<RestaurantRuntimeState>()
            };

            return data;
        }

        public void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var path = GetSavePath();
            var json = JsonUtility.ToJson(data, prettyPrint: true);

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(path, json);
        }

        public void DeleteSave()
        {
            var path = GetSavePath();
            if (File.Exists(path))
                File.Delete(path);
        }

        public string GetSavePath()
        {
            return Path.Combine(Application.persistentDataPath, FileName);
        }
    }
}
