using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine.LowLevel;
using UnityEngine.UIElements;
using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;

namespace PFE.Editor.Tools
{
    /// <summary>
    /// Systems tab: where the ECS systems run.
    /// Player Loop: the hooks really inserted in Unity's PlayerLoop (a phase without hook never ticks its group).
    /// Play mode: every live WorldRunner, its systems in execution order with their timings and errors.
    /// Edit mode: the [UpdateIn] systems of the project, in the order the WorldRunner will run them.
    /// </summary>
    public sealed class SystemsTool : IEditorTool
    {
        private const string STYLE_PATH = "Assets/_Project/Scripts/Editor/Tools/Systems/SystemsTool.uss";
        private const long REFRESH_INTERVAL_MS = 250;

        private static readonly LoopType[] LOOP_TYPES = { LoopType.FixedUpdate, LoopType.Update, LoopType.LateUpdate };

        public string DisplayName => "Systems";
        public string Icon => "⚙";
        public int Order => 60;

        private readonly VisualElement root = new();
        private readonly ScrollView content = new();
        private IVisualElementScheduledItem refresh;

        public VisualElement BuildUI()
        {
            root.AddToClassList("systems-tool");
            StyleSheetLoader.Load(root, STYLE_PATH);
            content.AddToClassList("systems-content");
            root.Add(content);

            // Only listened to and refreshed while the tab is displayed
            root.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                refresh ??= root.schedule.Execute(RefreshWhilePlaying).Every(REFRESH_INTERVAL_MS);
                refresh.Resume();
                Refresh();
            });
            root.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                refresh?.Pause();
            });

            return root;
        }

        public void OnActivated() => Refresh();
        public void OnDeactivated() { }

        private void OnPlayModeChanged(PlayModeStateChange _) => Refresh();

        // Timings change every frame in Play mode; the declared systems only change on recompilation
        private void RefreshWhilePlaying()
        {
            if (EditorApplication.isPlaying)
                Refresh();
        }

        private void Refresh()
        {
            content.Clear();
            content.Add(BuildPlayerLoopSection());

            if (EditorApplication.isPlaying)
                BuildLiveSections();
            else
                content.Add(BuildDeclaredSection());
        }

        // ------------------------------ PLAYER LOOP ------------------------------

        private static VisualElement BuildPlayerLoopSection()
        {
            bool isPlaying = EditorApplication.isPlaying;
            var section = CreateSection("Player Loop", isPlaying
                ? "Systems inserted in Unity's PlayerLoop. A phase without hook never ticks its group."
                : "Hooks are only inserted in Play mode.");

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            foreach (var loopType in LOOP_TYPES)
            {
                var row = CreateRow();
                row.Add(CreateCell(loopType.ToString(), "systems-cell--phase"));

                var hooks = FindCustomSystems(loop, PlayerLoopHook.GetPhase(loopType), out int phaseLength);
                if (hooks.Count == 0)
                {
                    row.Add(CreateCell("No hook", "systems-cell--name", isPlaying ? "systems-error" : "systems-muted"));
                }
                else
                {
                    var names = new List<string>(hooks.Count);
                    foreach (var (type, index) in hooks)
                        names.Add($"{type.Name} ({index + 1}/{phaseLength})");
                    row.Add(CreateCell(string.Join(", ", names), "systems-cell--name", "systems-ok"));
                }

                section.Add(row);
            }

            return section;
        }

        // Everything in the phase that isn't one of Unity's own systems
        private static List<(Type type, int index)> FindCustomSystems(PlayerLoopSystem loop, Type phase, out int phaseLength)
        {
            var result = new List<(Type, int)>();
            phaseLength = 0;
            if (loop.subSystemList == null)
                return result;

            foreach (var phaseSystem in loop.subSystemList)
            {
                if (phaseSystem.type != phase || phaseSystem.subSystemList == null)
                    continue;

                phaseLength = phaseSystem.subSystemList.Length;
                for (int i = 0; i < phaseLength; i++)
                {
                    var type = phaseSystem.subSystemList[i].type;
                    if (type != null && type.Namespace?.StartsWith("UnityEngine", StringComparison.Ordinal) != true)
                        result.Add((type, i));
                }
            }

            return result;
        }

        // ------------------------------ PLAY MODE ------------------------------

        private void BuildLiveSections()
        {
            var runners = SystemRunner.Live;
            if (runners.Count == 0)
            {
                content.Add(CreateSection("Systems", "No WorldRunner alive yet (created by the game mode)."));
                return;
            }

            var orders = new Dictionary<Type, int>();
            foreach (var entry in SystemRegistry.Entries)
                orders[entry.type] = entry.order;

            for (int r = 0; r < runners.Count; r++)
            {
                var runner = runners[r];
                var section = CreateSection($"WorldRunner #{r + 1}",
                    $"{runner.World.Entities.Length} entities · times in ms (average / last frame)");

                foreach (var loopType in LOOP_TYPES)
                    BuildLiveGroup(section, loopType, runner.GetGroup(loopType), orders);

                content.Add(section);
            }
        }

        private static void BuildLiveGroup(VisualElement section, LoopType loopType, SystemGroup group, Dictionary<Type, int> orders)
        {
            var systems = group.Systems;
            var stats = group.Stats;
            section.Add(CreateGroupTitle(loopType, systems.Count));

            for (int i = 0; i < systems.Count; i++)
            {
                var type = systems[i].GetType();
                var stat = i < stats.Count ? stats[i] : default;

                var row = CreateRow();
                row.Add(CreateCell(orders.TryGetValue(type, out int order) ? order.ToString() : "-", "systems-cell--order"));
                row.Add(CreateNameCell(type));
                row.Add(CreateCell($"{stat.averageMilliseconds:0.000} / {stat.lastMilliseconds:0.000}", "systems-cell--metric"));
                row.Add(CreateCell(stat.errorCount == 0 ? string.Empty : $"{stat.errorCount} errors", "systems-cell--status", "systems-error"));
                section.Add(row);
            }
        }

        // ------------------------------ EDIT MODE ------------------------------

        private static VisualElement BuildDeclaredSection()
        {
            var section = CreateSection("Systems",
                "Declared with [UpdateIn], in the order the WorldRunner will run them. Timings appear in Play mode.");

            var declared = new List<(Type type, UpdateInAttribute attribute)>();
            foreach (var type in TypeCache.GetTypesWithAttribute<UpdateInAttribute>())
                declared.Add((type, type.GetCustomAttribute<UpdateInAttribute>()));

            // Same sort as WorldRunner: order, then full name
            declared.Sort(static (a, b) => a.attribute.order != b.attribute.order
                ? a.attribute.order.CompareTo(b.attribute.order)
                : string.CompareOrdinal(a.type.FullName, b.type.FullName));

            foreach (var loopType in LOOP_TYPES)
            {
                int count = 0;
                foreach (var (_, attribute) in declared)
                    if (attribute.updateType == loopType)
                        count++;

                section.Add(CreateGroupTitle(loopType, count));

                foreach (var (type, attribute) in declared)
                {
                    if (attribute.updateType != loopType)
                        continue;

                    var row = CreateRow();
                    row.Add(CreateCell(attribute.order.ToString(), "systems-cell--order"));
                    row.Add(CreateNameCell(type));
                    row.Add(CreateCell(GetProblem(type) ?? string.Empty, "systems-cell--status", "systems-error"));
                    section.Add(row);
                }
            }

            return section;
        }

        // Same rules as the generator (PFE101 / PFE102): such a system is never created
        private static string GetProblem(Type type)
        {
            if (!typeof(ISystem).IsAssignableFrom(type))
                return "not an ISystem";
            if (type.IsAbstract || type.IsGenericTypeDefinition)
                return "abstract or generic";
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) == null)
                return "no parameterless constructor";
            return null;
        }

        // ------------------------------ UI HELPERS ------------------------------

        private static VisualElement CreateSection(string title, string hint)
        {
            var section = new VisualElement();
            section.AddToClassList("systems-section");

            var titleLabel = new Label(title);
            titleLabel.AddToClassList("systems-section__title");
            section.Add(titleLabel);

            if (!string.IsNullOrEmpty(hint))
            {
                var hintLabel = new Label(hint);
                hintLabel.AddToClassList("systems-section__hint");
                section.Add(hintLabel);
            }

            return section;
        }

        private static Label CreateGroupTitle(LoopType loopType, int count)
        {
            var label = new Label($"{loopType} ({count})");
            label.AddToClassList("systems-group__title");
            return label;
        }

        private static VisualElement CreateRow()
        {
            var row = new VisualElement();
            row.AddToClassList("systems-row");
            return row;
        }

        private static Label CreateCell(string text, string cellClass, string stateClass = null)
        {
            var label = new Label(text);
            label.AddToClassList("systems-cell");
            label.AddToClassList(cellClass);
            if (stateClass != null)
                label.AddToClassList(stateClass);
            return label;
        }

        // Short name, full name in the tooltip
        private static Label CreateNameCell(Type type)
        {
            var label = CreateCell(type.Name, "systems-cell--name");
            label.tooltip = type.FullName;
            return label;
        }
    }
}
