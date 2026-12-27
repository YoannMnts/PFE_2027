using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // Preview scene used to edit any IAnimationData on its animation, with a character of the project
    public sealed class AnimationConnectorStage : PreviewSceneStage
    {
        // Unity can't serialize an interface: the asset is kept, Data reads it as an IAnimationData
        [SerializeField] private ScriptableObject asset;
        [SerializeField] private GameObject characterPrefab;
        [SerializeField] private GameObject characterInstance;
        [SerializeField] private float currentSeconds;
        [SerializeField] private int selectedFlag = -1;

        // A single SerializedObject shared by the panel and the scene handles (recreated after a recompile)
        [NonSerialized] private SerializedObject serializedData;

        public static event Action<AnimationConnectorStage> OnOpened;
        public static event Action OnClosed;
        public static event Action<int> OnSelectionChanged;

        public static AnimationConnectorStage Current => StageUtility.GetCurrentStage() as AnimationConnectorStage;

        // Null once the asset is deleted
        public IAnimationData Data => asset != null ? (IAnimationData)asset : null;
        public ScriptableObject Asset => asset;
        public GameObject Character => characterInstance;
        public float CurrentSeconds => currentSeconds;
        public SerializedObject SerializedData => serializedData ??= new SerializedObject(asset);

        // Something can be shown: neither the asset nor its clip was removed since the stage opened
        public bool IsValid => Data != null && Data.AnimationClip != null;

        // Playhead on the clip [0, 1]
        public float NormalizedTime => IsValid ? currentSeconds / Data.AnimationClip.length : 0f;

        // Index in Flags of the flag edited with its scene handles (-1 = none)
        public int SelectedFlag
        {
            get => selectedFlag;
            set
            {
                if (selectedFlag == value)
                    return;

                selectedFlag = value;
                OnSelectionChanged?.Invoke(value);
                SceneView.RepaintAll();
            }
        }

        public static void Open(IAnimationData data, GameObject characterPrefab)
        {
            if (data is not ScriptableObject asset || asset == null)
            {
                Debug.LogWarning("[AnimationConnectorStage] Only an IAnimationData that is a ScriptableObject can be edited.");
                return;
            }

            if (data.AnimationClip == null)
            {
                Debug.LogWarning($"[AnimationConnectorStage] '{asset.name}' has no animation clip.", asset);
                return;
            }

            if (characterPrefab == null)
            {
                Debug.LogWarning($"[AnimationConnectorStage] No preview character given for '{asset.name}'.", asset);
                return;
            }

            AnimationConnectorStage stage = CreateInstance<AnimationConnectorStage>();
            stage.asset = asset;
            stage.characterPrefab = characterPrefab;
            StageUtility.GoToStage(stage, true);
        }

        protected override bool OnOpenStage()
        {
            if (!base.OnOpenStage())
                return false;

            characterInstance = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, scene);
            characterInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            AnimationMode.StartAnimationMode();
            Sample(0f);
            OnOpened?.Invoke(this);
            return true;
        }

        protected override void OnCloseStage()
        {
            if (AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();

            OnClosed?.Invoke();

            // Global editor setting: give Unity its transform handles back
            UnityEditor.Tools.hidden = false;

            serializedData?.Dispose();
            serializedData = null;

            base.OnCloseStage();
        }

        protected override GUIContent CreateHeaderContent()
            => new(asset != null ? $"Animation: {asset.name}" : "Animation",
                EditorGUIUtility.IconContent("AnimationClip Icon").image);

        // Puts the character in the pose of the clip at this time
        public void Sample(float seconds)
        {
            if (!IsValid || characterInstance == null)
                return;

            if (!AnimationMode.InAnimationMode())
                AnimationMode.StartAnimationMode();

            AnimationClip clip = Data.AnimationClip;
            currentSeconds = Mathf.Clamp(seconds, 0f, clip.length);

            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(characterInstance, clip, currentSeconds);
            AnimationMode.EndSampling();

            // Like in game, some flags move the character (preview: it starts at the origin, facing +Z)
            characterInstance.transform.position = GetRootOffset(NormalizedTime);

            SceneView.RepaintAll();
        }

        // Where the flags have moved the character at a normalized time of the clip
        public Vector3 GetRootOffset(float normalizedTime)
        {
            Vector3 offset = Vector3.zero;

            ReadOnlySpan<IConnectorFlag> flags = Data.Flags;
            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                if (flag != null)
                    offset += FlagEditors.Get(flag.GetType()).GetFlagOffset(flag, normalizedTime);
            }

            return offset;
        }
    }
}
