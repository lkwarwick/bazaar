using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Bazaar;
using Object = UnityEngine.Object;

namespace Bazaar.Editor
{
    internal static class ProjectGlobalsSetup
    {
        private const string Folder = "Assets/Settings";

        [InitializeOnLoadMethod]
        private static void Init() => EditorApplication.delayCall += CreateAndRegister;

        private static void CreateAndRegister()
        {
            var changed = false;

            foreach (var type in TypeCache.GetTypesDerivedFrom<ProjectGlobalsBase>())
            {
                if (type.IsAbstract || type.IsGenericType) continue;
                changed |= Register(FindOrCreate(type));
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
                SettingsService.NotifySettingsProviderChanged();
            }
        }

        private static Object FindOrCreate(Type type)
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var found = AssetDatabase.LoadAssetAtPath(path, type);
                if (found != null && found.GetType() == type) return found;
            }

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var asset = ScriptableObject.CreateInstance(type);
            var newPath = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{type.Name}.asset");
            AssetDatabase.CreateAsset(asset, newPath);
            return asset;
        }

        private static bool Register(Object asset)
        {
            var preloaded = PlayerSettings.GetPreloadedAssets();
            if (preloaded.Contains(asset)) return false;

            PlayerSettings.SetPreloadedAssets(preloaded.Append(asset).ToArray());
            return true;
        }

        [SettingsProviderGroup]
        private static SettingsProvider[] CreateProviders() =>
            PlayerSettings.GetPreloadedAssets()
                .OfType<ProjectGlobalsBase>()
                .Select(asset => (SettingsProvider)AssetSettingsProvider.CreateProviderFromObject(
                    $"Project/Globals/{asset.GetType().Name}", asset))
                .ToArray();
    }
}