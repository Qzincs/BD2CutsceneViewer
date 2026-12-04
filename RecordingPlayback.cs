using System;
using System.Reflection;
using BepInEx.Logging;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace BD2CutsceneViewer
{
    internal sealed class RecordingPlayback : IDisposable
    {
        private readonly Component viewer;
        private readonly Component controller;
        private readonly Button back;
        private readonly ManualLogSource log;
        private readonly System.Collections.Generic.List<PlayableDirector> directors =
            new System.Collections.Generic.List<PlayableDirector>();
        private readonly System.Collections.Generic.List<SkeletonGraphic> graphics =
            new System.Collections.Generic.List<SkeletonGraphic>();
        private bool closed;
        private PlayableDirector loop;
        private double previousTime;
        private Spine.TrackEntry loopTrack;

        internal RecordingPlayback(Component viewer, ManualLogSource log)
        {
            this.viewer = viewer;
            this.log = log;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = viewer.GetType();
            controller = type.GetField("_spineAnimationCostumeCutSceneController", flags)?.GetValue(viewer) as Component;
            back = type.GetField("_btnBackButton", flags)?.GetValue(viewer) as Button;
            if (back) back.onClick.AddListener(OnBack);
        }

        private void OnBack() => closed = true;

        internal string EndReason()
        {
            if (closed || !viewer || !viewer.gameObject.activeInHierarchy ||
                (viewer is Behaviour behaviour && !behaviour.enabled))
                return "viewer closed";

            // The game marks the final prefab's director Loop. Earlier segments can each end normally.
            var root = controller ? controller : viewer;
            root.GetComponentsInChildren(false, directors);
            foreach (var director in directors)
            {
                if (!director.isActiveAndEnabled || !director.playableAsset ||
                    director.extrapolationMode != DirectorWrapMode.Loop || director.duration <= 0 ||
                    director.state != PlayState.Playing)
                    continue;
                double now = director.time;
                if (loop != director)
                {
                    loop = director;
                    log.LogInfo($"Recording final timeline {director.playableAsset.name} ({director.duration:F3} s).");
                }
                else if (now + 0.001 < previousTime || now >= director.duration - 0.001)
                    return "one timeline loop completed";
                previousTime = now;
                return null;
            }

            // Some final prefabs only have a Spine track. Ignore looping overlays in the intro.
            root.GetComponentsInChildren(false, graphics);
            foreach (var graphic in graphics)
            {
                var entry = graphic.AnimationState?.GetCurrent(0);
                if (entry?.Animation == null || !entry.Loop) continue;
                bool isFinal = entry.Animation.Name.IndexOf("loop", StringComparison.OrdinalIgnoreCase) >= 0;
                for (var node = graphic.transform; !isFinal && node && node != root.transform; node = node.parent)
                    isFinal = node.name.IndexOf("loop", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isFinal) continue;
                if (entry != loopTrack)
                {
                    loopTrack = entry;
                    log.LogInfo($"Recording final Spine track {entry.Animation.Name} on {graphic.name}.");
                }
                if (entry.AnimationEnd > entry.AnimationStart && entry.IsComplete)
                    return "one Spine loop completed";
            }
            return null;
        }

        public void Dispose()
        {
            if (back) back.onClick.RemoveListener(OnBack);
        }
    }
}
