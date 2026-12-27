using System;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    internal class SystemRow : VisualElement
    {
        public SystemRow(Type system)
        {
            AddToClassList("system-row");
            tooltip = system.FullName;

            Label nameLabel = new(system.Name);
            nameLabel.AddToClassList("system-row__name");
            Add(nameLabel);

            Label assemblyLabel = new(system.Assembly.GetName().Name);
            assemblyLabel.AddToClassList("system-row__assembly");
            Add(assemblyLabel);
        }
    }
}