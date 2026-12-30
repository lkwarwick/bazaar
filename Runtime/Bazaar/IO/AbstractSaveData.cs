using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Provides Newtonsoft.Json persistence and in-memory dummy data for one save-data type.
    /// </summary>
    /// <typeparam name="T">The concrete save-data type.</typeparam>
    public abstract class AbstractSaveData<T> where T : AbstractSaveData<T>, new()
    {
        private static readonly T Definition = new();
        private static readonly JsonSerializerSettings Settings = new()
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            TypeNameHandling = TypeNameHandling.Auto
        };

        /// <summary>
        /// The currently active save data, whether loaded from disk or created as dummy data.
        /// </summary>
        public static T Current { get; private set; }

        /// <summary>
        /// Creates and persists a new save using the derived type's default data.
        /// </summary>
        public static void NewSave()
        {
            T saveData = Definition.DefaultSaveData();
            if (saveData == null)
                throw new InvalidDataException("The default save data factory returned no data.");

            WriteSaveData(saveData);
            Current = saveData;
        }

        /// <summary>
        /// Persists the current save data. Throws if no data is loaded.
        /// </summary>
        public static void Save()
        {
            if (Current == null)
                throw new InvalidOperationException("Cannot save before save data has been loaded or created.");

            WriteSaveData(Current);
        }

        /// <summary>
        /// Loads and validates the save data from disk.
        /// </summary>
        public static void Load()
        {
            string path = SaveDataPath();
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException($"Save file '{path}' is empty.");

            T saveData = ValidateSaveData(JsonConvert.DeserializeObject<T>(json, Settings), "loaded");
            Current = saveData;
        }

        /// <summary>
        /// Returns the derived type's hardcoded dummy data without changing the current save or accessing a file.
        /// </summary>
        public static T GetDummy()
        {
            return Definition.DummySaveData();
        }

        /// <summary>
        /// Returns whether a save file exists.
        /// </summary>
        public static bool Exists()
        {
            return File.Exists(SaveDataPath());
        }

        /// <summary>
        /// Returns whether save data is currently active.
        /// </summary>
        public static bool IsLoaded()
        {
            return Current != null;
        }

        /// <summary>
        /// Creates the default data for a new persistent save.
        /// </summary>
        protected abstract T DefaultSaveData();

        /// <summary>
        /// Creates hardcoded data for previewing game content without accessing a save file.
        /// </summary>
        protected abstract T DummySaveData();

        /// <summary>
        /// Returns the save file name, including its extension.
        /// </summary>
        protected abstract string FileName();

        /// <summary>
        /// Validates or normalizes data after it is created or deserialized.
        /// </summary>
        protected virtual void SanityCheck()
        {
        }

        private static T ValidateSaveData(T saveData, string source)
        {
            if (saveData == null)
                throw new InvalidDataException($"The {source} save data factory returned no data.");

            saveData.SanityCheck();
            return saveData;
        }

        private static string SaveDataPath()
        {
            string fileName = Definition.FileName();
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName == "." ||
                fileName == ".." ||
                fileName.IndexOf('/') >= 0 ||
                fileName.IndexOf('\\') >= 0 ||
                fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new InvalidOperationException(
                    $"'{fileName}' is not a valid save file name for {typeof(T).Name}.");
            }

            return Path.Combine(Application.persistentDataPath, fileName);
        }

        private static void WriteSaveData(T saveData)
        {
            string path = SaveDataPath();
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(path, JsonConvert.SerializeObject(saveData, Formatting.Indented, Settings));
        }
    }
}
