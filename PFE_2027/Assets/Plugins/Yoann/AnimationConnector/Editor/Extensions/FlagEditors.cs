using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // The FlagEditor of each type of flag, found once per domain reload
    public static class FlagEditors
    {
        // Colors of the flags without one of their own, always the same for a given type
        private static readonly Color[] DEFAULT_COLORS =
        {
            new(0.75f, 0.55f, 0.35f),
            new(0.4f, 0.8f, 0.45f),
            new(0.95f, 0.85f, 0.3f),
            new(0.35f, 0.6f, 1f),
            new(0.95f, 0.65f, 0.2f),
            new(0.6f, 0.6f, 0.65f),
        };

        private static readonly Dictionary<Type, FlagEditor> editors = FindEditors();

        public static FlagEditor Get(Type flagType)
        {
            if (editors.TryGetValue(flagType, out FlagEditor editor))
                return editor;

            editor = new DefaultFlagEditor(flagType);
            editors.Add(flagType, editor);
            return editor;
        }

        public static Color GetDefaultColor(Type flagType)
        {
            // string.GetHashCode isn't guaranteed to be stable across sessions
            int hash = 0;
            foreach (char character in flagType.Name)
                hash = hash * 31 + character;

            return DEFAULT_COLORS[(hash & int.MaxValue) % DEFAULT_COLORS.Length];
        }

        private static Dictionary<Type, FlagEditor> FindEditors()
        {
            Dictionary<Type, FlagEditor> found = new();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<FlagEditor>())
            {
                if (type.IsAbstract || type == typeof(DefaultFlagEditor))
                    continue;

                FlagEditor editor = (FlagEditor)Activator.CreateInstance(type);
                if (!found.TryAdd(editor.FlagType, editor))
                    Debug.LogError($"[AnimationConnector] '{type.Name}' and '{found[editor.FlagType].GetType().Name}' both edit '{editor.FlagType.Name}': only the second one is used.");
            }

            return found;
        }

        // Flag without an editor of its own
        private sealed class DefaultFlagEditor : FlagEditor
        {
            public override Type FlagType { get; }

            public DefaultFlagEditor(Type flagType) => FlagType = flagType;
        }
    }
}
