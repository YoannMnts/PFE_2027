using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PlayerLoopSystemInjector.Editor
{
    internal static class ScriptOpener
    {
        public static void Open(Type type)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{type.Name} t:{nameof(MonoScript)}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (Path.GetFileNameWithoutExtension(path) != type.Name)
                    continue;

                AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>(path));
                return;
            }

            Debug.LogWarning($"[PlayerLoopWindow] No script named '{type.Name}' found.");
        }
    }
}