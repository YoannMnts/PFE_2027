using System;
using System.Collections.Generic;
using UnityEditor;

namespace AnimationConnector.Editor
{
    // The AnimationDataEditors that apply to each type of data, found once per domain reload
    internal static class AnimationDataEditors
    {
        private static readonly List<AnimationDataEditor> editors = FindEditors();
        private static readonly Dictionary<Type, List<AnimationDataEditor>> editorsByDataType = new();

        public static List<AnimationDataEditor> GetAll(IAnimationData data)
        {
            Type dataType = data.GetType();
            if (editorsByDataType.TryGetValue(dataType, out List<AnimationDataEditor> matching))
                return matching;

            matching = editors.FindAll(editor => editor.DataType.IsAssignableFrom(dataType));
            editorsByDataType.Add(dataType, matching);
            return matching;
        }

        private static List<AnimationDataEditor> FindEditors()
        {
            List<AnimationDataEditor> found = new();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<AnimationDataEditor>())
            {
                if (!type.IsAbstract)
                    found.Add((AnimationDataEditor)Activator.CreateInstance(type));
            }

            return found;
        }
    }
}
