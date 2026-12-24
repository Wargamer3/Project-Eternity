using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What is sharp in the picture of a scene. The engine blurs like a lens; the game mixes the sharp picture with a blurred one, so the stage takes the focus
    /// cues of the scene for itself: their blur is made negative, which the engine shows as sharp, and the finish blurs the picture as the game does.
    /// </summary>
    public sealed class StageFocus
    {
        // What a cue of the scene says (distance, depth that stays sharp, blur), then what it stands for in the game.
        private const int CueNumberCount = 10;
        private const int CueSettingCount = 3;
        // The blur of the game goes from the picture to a quarter of it, blurred: this wide at most, in percent of the height of the picture.
        private const float WidestBlur = 2.33f;
        private const float ShortestGrowth = 0.01f;
        private const float NumberMargin = 0.001f;

        private readonly List<SceneCameraFocus> ListCue;
        private CinematicScene ReadRoute;

        // The nearest and the farthest distance where everything is sharp, then over how far the blur grows before the first one and after the second one.
        public Vector4 Range;
        // The most the blur reaches in front of the focus and behind it, from zero to one.
        public Vector2 Strength;
        // False when the engine keeps the focus of the scene.
        public bool IsUsed { get; private set; }

        public StageFocus()
        {
            ListCue = new List<SceneCameraFocus>();
        }

        /// <summary>
        /// Takes the focus of a scene that was just read. What the engine only draws in a picture of its own stays with the engine, blur included.
        /// </summary>
        /// <param name="IsStageAlone">Whether the stage draws everything that is in the scene, and finishes its picture.</param>
        public void TakeCues(CinematicScene Scene, bool IsStageAlone)
        {
            ReadRoute = null;
            IsUsed = IsStageAlone && !NeedsEnginePicture(Scene);
            if (IsUsed)
            {
                foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
                {
                    foreach (SceneCameraFocus FocusCue in SceneTimeline.ListCameraFocus)
                    {
                        FocusCue.Blur = -Math.Abs(FocusCue.Blur);
                    }
                }
            }
        }

        // The colours of a cue are changed in the picture of the engine, what lies over the stage is never blurred, and only the engine knows when a page moves the focus.
        private static bool NeedsEnginePicture(CinematicScene Scene)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                if (SceneTimeline.ListColorGrade.Count > 0 || SceneTimeline.ListOverlay.Count > 0)
                {
                    return true;
                }

                foreach (SceneDialogue Dialogue in SceneTimeline.ListDialogue)
                {
                    foreach (SceneDialoguePage Page in Dialogue.ListPage)
                    {
                        if (Page.Motion != null && Page.Motion.ListCameraFocus.Count > 0)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Finds what is sharp on the frame on screen. Each cue takes over from the focus the cues before it give, as in the engine.
        /// </summary>
        /// <param name="ArrayGameCue">What the cues of the scene stand for in the game, see StagePlace. A cue that is not there is understood as it is.</param>
        public void Read(CinematicPlayback Playback, Matrix View, float[] ArrayGameCue)
        {
            Range = Vector4.Zero;
            Strength = Vector2.Zero;
            if (!IsUsed || Playback.FreeCamera != null)
            {
                return;
            }

            SceneCameraCut CameraCut = Playback.GetCurrentCameraCut();
            if (CameraCut == null)
            {
                return;
            }

            OrderCues(Playback.PlayingRoute);
            foreach (SceneCameraFocus FocusCue in ListCue)
            {
                if (FocusCue.Frame > Playback.Frame)
                {
                    return;
                }

                // A scene played after this one is not read by the stage: the engine blurs it.
                if (FocusCue.CameraName == CameraCut.CameraName && FocusCue.Blur <= 0)
                {
                    ApplyCue(Playback, FocusCue, View, ArrayGameCue);
                }
            }
        }

        private void OrderCues(CinematicScene Route)
        {
            if (Route == ReadRoute && ListCue.Count == Route.ListCameraFocus.Count)
            {
                return;
            }

            ReadRoute = Route;
            ListCue.Clear();
            foreach (SceneCameraFocus FocusCue in Route.ListCameraFocus)
            {
                int CueIndex = ListCue.Count;
                while (CueIndex > 0 && ListCue[CueIndex - 1].Frame > FocusCue.Frame)
                {
                    CueIndex--;
                }

                ListCue.Insert(CueIndex, FocusCue);
            }
        }

        private void ApplyCue(CinematicPlayback Playback, SceneCameraFocus FocusCue, Matrix View, float[] ArrayGameCue)
        {
            GetCueSettings(Playback, FocusCue, View, ArrayGameCue, out Vector4 CueRange, out Vector2 CueStrength);
            float Progress = 1;
            float ElapsedFrames = Playback.Frame - FocusCue.Frame;
            if (ElapsedFrames < FocusCue.BlendFrames)
            {
                Progress = SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, ElapsedFrames / FocusCue.BlendFrames);
            }

            // A blur that appears or disappears stays around the same focus: a sharp picture has none to come from or to go to.
            float RangeProgress = Progress;
            if (Strength == Vector2.Zero)
            {
                RangeProgress = 1;
            }
            else if (CueStrength == Vector2.Zero && Progress < 1)
            {
                RangeProgress = 0;
            }

            Range = Vector4.Lerp(Range, CueRange, RangeProgress);
            Strength = Vector2.Lerp(Strength, CueStrength, Progress);
        }

        private void GetCueSettings(CinematicPlayback Playback, SceneCameraFocus FocusCue, Matrix View, float[] ArrayGameCue, out Vector4 CueRange, out Vector2 CueStrength)
        {
            float Distance = FocusCue.FocusDistance;
            if (FocusCue.ObjectName.Length > 0)
            {
                Playback.GetObjectPlacement(FocusCue.ObjectName, out Vector3 FocusedPoint, out _);
                Distance = -Vector3.Transform(FocusedPoint + CinematicScene.ReadVector(FocusCue.FocusOffset, Vector3.Zero), View).Z;
            }
            else
            {
                int FirstNumber = GetGameCue(FocusCue, ArrayGameCue);
                if (FirstNumber >= 0)
                {
                    float GameDistance = ArrayGameCue[FirstNumber];
                    CueRange = new Vector4(GameDistance - ArrayGameCue[FirstNumber + 1], GameDistance + ArrayGameCue[FirstNumber + 2],
                        Math.Max(ArrayGameCue[FirstNumber + 3], ShortestGrowth), Math.Max(ArrayGameCue[FirstNumber + 4], ShortestGrowth));
                    CueStrength = new Vector2(ArrayGameCue[FirstNumber + 5], ArrayGameCue[FirstNumber + 6]);
                    return;
                }
            }

            // Half of the blur of a lens is reached at half of the nearest sharp distance, and at twice the farthest one.
            float SharpStart = Math.Max(Distance - FocusCue.SharpDepth, 0);
            float SharpEnd = Distance + FocusCue.SharpDepth;
            float CueBlur = Math.Clamp(-FocusCue.Blur / WidestBlur, 0, 1);
            CueRange = new Vector4(SharpStart, SharpEnd, Math.Max(SharpStart / 2, ShortestGrowth), Math.Max(SharpEnd * 2, ShortestGrowth));
            CueStrength = new Vector2(CueBlur, CueBlur);
        }

        /// <summary>
        /// Where the numbers of the game for a cue start; less than zero when it has none, as it is new or was changed in the editor.
        /// </summary>
        private static int GetGameCue(SceneCameraFocus FocusCue, float[] ArrayGameCue)
        {
            for (int N = 0; N < ArrayGameCue.Length; N += CueNumberCount)
            {
                bool IsSameFocus = IsNear(ArrayGameCue[N], FocusCue.FocusDistance) && IsNear(ArrayGameCue[N + 1], FocusCue.SharpDepth);
                if (IsSameFocus && IsNear(ArrayGameCue[N + 2], -FocusCue.Blur))
                {
                    return N + CueSettingCount;
                }
            }

            return -1;
        }

        private static bool IsNear(float FirstNumber, float SecondNumber)
        {
            return Math.Abs(FirstNumber - SecondNumber) < NumberMargin;
        }
    }
}
