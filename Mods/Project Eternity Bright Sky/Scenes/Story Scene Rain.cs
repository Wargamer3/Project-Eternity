using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opacity keys of a scene that bring Dark Cloud 2's own rain: "Rain" at 100 makes it fall and at 0 stops it, "Rain Max" lets it splash on Max's hat as well.
    /// </summary>
    public class StorySceneRain
    {
        private const string RainName = "Rain";
        private const int NoFrame = -1;

        private readonly IStorySceneWorld World;
        private readonly List<SceneOpacity> ListRainCue;
        private int ReachedFrame;
        private bool IsFalling;

        public StorySceneRain(IStorySceneWorld World)
        {
            this.World = World;
            ListRainCue = new List<SceneOpacity>();
            ReachedFrame = NoFrame;
            IsFalling = false;
        }

        public void Restart()
        {
            ReachedFrame = NoFrame;
            IsFalling = false;
        }

        public void ReadCues(CinematicScene PlayedRoute)
        {
            ListRainCue.Clear();
            foreach (SceneOpacity ActiveCue in PlayedRoute.ListOpacity)
            {
                if (ActiveCue.ObjectName == RainName || ActiveCue.ObjectName.StartsWith(RainName + " ", StringComparison.Ordinal))
                {
                    ListRainCue.Add(ActiveCue);
                }
            }
        }

        /// <summary>
        /// One tick of the rain. DicObjectByModelName: everybody of the scene by their names there.
        /// </summary>
        public void StepTo(int Frame, Dictionary<string, StoryEventObject> DicObjectByModelName)
        {
            foreach (SceneOpacity ActiveCue in ListRainCue)
            {
                if (ActiveCue.Frame <= ReachedFrame || ActiveCue.Frame > Frame)
                {
                    continue;
                }

                StoryEventObject RainedObject = null;
                if (ActiveCue.ObjectName.Length > RainName.Length)
                {
                    DicObjectByModelName.TryGetValue(ActiveCue.ObjectName.Substring(RainName.Length + 1), out RainedObject);
                }

                IsFalling = ActiveCue.Percent > 0;
                World.SetSceneRain(IsFalling, RainedObject);
            }

            ReachedFrame = Math.Max(ReachedFrame, Frame);
            if (IsFalling)
            {
                World.StepSceneRain();
            }
        }
    }
}
