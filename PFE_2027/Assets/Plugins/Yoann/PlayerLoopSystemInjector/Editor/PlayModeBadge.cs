using UnityEditor;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    internal sealed class PlayModeBadge : Label
    {
        public PlayModeBadge()
        {
            AddToClassList("play-badge");
            Refresh();
            schedule.Execute(Refresh).Every(PlayerLoopWindow.RefreshIntervalMS);
        }

        private void Refresh()
        {
            var isPlaying = EditorApplication.isPlaying;
            text = isPlaying ? "Playing" : "Stopped";
            EnableInClassList("play-badge--active", isPlaying);
        }
    }
}