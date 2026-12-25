using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opacity keys of a scene that bend the picture in waves, line by line (_SCR_EFF_START_RASTER): "Waves 60 0.39 0.157" is how far the lines slide, how fast
    /// the wave runs in a tick and its turn from a line to the next, in radians. The waves go in a straight line from a key to the next, and there are none at 0.
    /// </summary>
    public class StorySceneWaves
    {
        private const string WavesName = "Waves ";

        private readonly IStorySceneWorld World;
        private readonly List<int> ListFrame;
        private readonly List<Vector3> ListWave;
        private bool IsShown;

        public StorySceneWaves(IStorySceneWorld World)
        {
            this.World = World;
            ListFrame = new List<int>();
            ListWave = new List<Vector3>();
            IsShown = false;
        }

        public void ReadCues(CinematicScene PlayedRoute)
        {
            ListFrame.Clear();
            ListWave.Clear();
            foreach (SceneOpacity ActiveCue in PlayedRoute.ListOpacity)
            {
                Vector3 Wave;
                if (!ActiveCue.ObjectName.StartsWith(WavesName, StringComparison.Ordinal) || !ReadNumbers(ActiveCue.ObjectName.Substring(WavesName.Length), out Wave))
                {
                    continue;
                }

                int K = 0;
                while (K < ListFrame.Count && ListFrame[K] <= ActiveCue.Frame)
                {
                    ++K;
                }

                ListFrame.Insert(K, ActiveCue.Frame);
                ListWave.Insert(K, Wave);
            }
        }

        /// <summary>
        /// Reads three numbers. False for any other text.
        /// </summary>
        public static bool ReadNumbers(string NumberText, out Vector3 ReadNumber)
        {
            ReadNumber = Vector3.Zero;
            string[] ArrayNumber = NumberText.Split(' ');
            return ArrayNumber.Length == 3 && float.TryParse(ArrayNumber[0], NumberStyles.Float, CultureInfo.InvariantCulture, out ReadNumber.X)
                && float.TryParse(ArrayNumber[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ReadNumber.Y)
                && float.TryParse(ArrayNumber[2], NumberStyles.Float, CultureInfo.InvariantCulture, out ReadNumber.Z);
        }

        /// <summary>
        /// One tick of the waves of a frame.
        /// </summary>
        public void StepTo(int Frame)
        {
            int LastKey = -1;
            for (int K = 0; K < ListFrame.Count; ++K)
            {
                if (ListFrame[K] <= Frame)
                {
                    LastKey = K;
                }
            }

            Vector3 Wave = Vector3.Zero;
            if (LastKey >= 0)
            {
                Wave = ListWave[LastKey];
                if (LastKey + 1 < ListFrame.Count)
                {
                    Wave = Vector3.Lerp(Wave, ListWave[LastKey + 1], (Frame - ListFrame[LastKey]) / (float)(ListFrame[LastKey + 1] - ListFrame[LastKey]));
                }
            }

            if (Wave.X > 0f || IsShown)
            {
                World.ShowWaves(Wave);
            }

            IsShown = Wave.X > 0f;
        }

        /// <summary>
        /// The scene is over, and its waves with it.
        /// </summary>
        public void End()
        {
            if (IsShown)
            {
                World.ShowWaves(Vector3.Zero);
                IsShown = false;
            }
        }
    }
}
