using System;
using UnityEngine;

namespace BD2CutsceneViewer
{
    internal class GameCutsceneBridge
    {
        internal static CutsceneViewerUI FindActiveViewer()
        {
            var viewers = Resources.FindObjectsOfTypeAll<CutsceneViewerUI>();
            foreach (var viewer in viewers)
            {
                if (viewer != null && viewer.gameObject.activeInHierarchy)
                    return viewer;
            }
            return null;
        }

        internal static void WithViewer(Action<CutsceneViewerUI> onReady)
        {
            CutsceneViewerUI viewer = FindActiveViewer();
            if (viewer)
                onReady(viewer);
            else
            {
                ὡὮὯὫὯὪὦὠὯὭὢ.ὭὤὠὫὧὭὬὠὡὪὣ<CutsceneViewerUI>(onReady);
            }
        }

        internal static void Show(CutsceneViewerUI viewer, int costumeId)
        {
            ὩὢὡὦὠὪὤὯὢὩὭ payload = new ὩὢὡὦὠὪὤὯὢὩὭ
            {
                ὮὧὨὨὬὮὫὪὨὥὭ = 0,
                ὩὧὦὥὡὨὥὪὦὮὫ = new ὫὢὪὬὩὩὦὨὤὢὨ
                {
                    ὯὬὣὯὥὯὢὮὥὨὭ = ὯὦὢὭὢὠὢὢὨὡὦ.Costume,
                    ὪὮὨὥὨὥὦὦὮὣὧ = ὨὩὤὮὮὩὢὢὩὣὫ.Movie,
                    ὮὢὩὦὬὦὫὤὠὩὢ = costumeId
                }
            };
            GameCompatibility.ShowMethod.Invoke(viewer, new object[] { payload, false });
        }
    }
}
