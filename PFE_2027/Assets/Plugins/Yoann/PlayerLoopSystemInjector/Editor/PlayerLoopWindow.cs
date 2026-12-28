using System;
using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    public sealed class PlayerLoopWindow : EditorWindow
    {
        public static int RefreshIntervalMS => 500;
        
        [MenuItem("Tools/Player Loop System Injector")]
        public static void Open() => GetWindow<PlayerLoopWindow>(title: "Player Loop");

        [SerializeField]
        private StyleSheet styleSheet;

        private void CreateGUI()
        {
            rootVisualElement.styleSheets.Add(styleSheet);
            rootVisualElement.AddToClassList("player-loop");
            rootVisualElement.Add(CreateHeader());
            rootVisualElement.Add(CreateSearchField());

            foreach (LoopType loopType in Enum.GetValues(typeof(LoopType)))
                rootVisualElement.Add(new PhaseFoldout(loopType));
        }
        
        private static VisualElement CreateHeader()
        {
            VisualElement header = new();
            header.AddToClassList("player-loop__header");

            Label title = new("Player Loop System Injector");
            title.AddToClassList("player-loop__title");
            header.Add(title);
            
            header.Add(new PlayModeBadge());
            return header;
        }
        
        private VisualElement CreateSearchField()
        {
            ToolbarSearchField search = new();
            search.AddToClassList("player-loop__search");

            search.RegisterValueChangedCallback(evt =>
                rootVisualElement.Query<PhaseFoldout>().ForEach(phase => phase.SetFilter(evt.newValue)));
            return search;
        }
    }
}