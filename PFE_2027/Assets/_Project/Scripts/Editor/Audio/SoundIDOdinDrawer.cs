using Ami.BroAudio;
using Ami.BroAudio.Data;
using Ami.BroAudio.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditorInternal;
using UnityEngine;

namespace PFE.Editor.Audio
{
    // Odin drawer for BroAudio's SoundID.
    // BroAudio's PropertyDrawer writes the selected entity from a deferred dropdown callback. When the SoundID
    // lives inside a [SerializeReference] struct drawn by Odin (e.g. SfxLauncher), that write is lost.
    // Here the selection is kept pending, then applied through Odin's value entry on the next draw.
    [DrawerPriority(0, 0, 2)] // Above Odin's default value priority, so it wins over the wrapped Unity drawer
    public sealed class SoundIDOdinDrawer : OdinValueDrawer<SoundID>
    {
        private const string NONE_LABEL = "None";

        private AudioEntity pendingEntity;
        private bool hasPendingSelection;

        protected override void DrawPropertyLayout(GUIContent label)
        {
            // Apply the dropdown selection inside a draw, where Odin records and saves the change
            if (hasPendingSelection)
            {
                hasPendingSelection = false;
                ValueEntry.SmartValue = new SoundID(pendingEntity);
                pendingEntity = null;
            }

            Rect rect = EditorGUILayout.GetControlRect();
            if (label != null)
                rect = EditorGUI.PrefixLabel(rect, label);

            SoundID current = ValueEntry.SmartValue;
            string entityName = current.IsValid() ? current.ToString() : NONE_LABEL;

            if (EditorGUI.DropdownButton(rect, new GUIContent(entityName), FocusType.Keyboard))
            {
                var dropdown = new SoundIDAdvancedDropdown(new AdvancedDropdownState(), OnSelect);
                dropdown.Show(rect);
            }
        }

        // Called by the dropdown after the draw is over: only store the choice here
        private void OnSelect(AudioEntity entity)
        {
            pendingEntity = entity;
            hasPendingSelection = true;
            InternalEditorUtility.RepaintAllViews();
        }
    }
}
