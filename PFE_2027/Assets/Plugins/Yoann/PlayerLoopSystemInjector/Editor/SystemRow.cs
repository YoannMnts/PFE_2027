using System;
using PlayerLoopSystemInjector.Core;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    internal class SystemRow : VisualElement
    {
        private const double WARNING_MILLISECONDS = 1.0;

        private readonly Type type;
        private readonly Label timeLabel;

        public SystemRow(Type type)
        {
            this.type = type;

            AddToClassList("system-row");
            tooltip = type.FullName;

            Label nameLabel = new(type.Name);
            nameLabel.AddToClassList("system-row__name");
            Add(nameLabel);

            Label assemblyLabel = new(type.Assembly.GetName().Name);
            assemblyLabel.AddToClassList("system-row__assembly");
            Add(assemblyLabel);

            timeLabel = new Label("-");
            timeLabel.AddToClassList("system-row__time");
            Add(timeLabel);

            RegisterCallback<ClickEvent>(_ => ScriptOpener.Open(type));
        }

        public void ShowStats(double averageMilliseconds, int errorCount)
        {
            timeLabel.text = $"{averageMilliseconds:0.000} ms";
            timeLabel.EnableInClassList("system-row__time--warning", averageMilliseconds >= WARNING_MILLISECONDS);
            EnableInClassList("system-row--error", errorCount > 0);
        }

        public void ApplyFilter(string filter)
        {
            bool isMatching = type.Name.Contains(filter, StringComparison.OrdinalIgnoreCase);
            style.display = isMatching ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}