using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Where the cameras and objects of a scene are at any moment, dialogue page timelines included. A moment is a story frame: the scene
    /// frame plus the length of the page timelines played before it. In a scene without page timelines, story and scene frames are the same.
    /// Each segment starts from the pose the one before it ends on, so a key after a dialogue moves from where its pages left the object.
    /// </summary>
    public sealed class SceneMotion
    {
        // The scene until its first moving dialogue, the page timelines of that dialogue, the scene until the next one, and so on.
        private readonly List<SceneMotionSegment> ListSegment;
        public readonly int StoryLength;

        public SceneMotion(CinematicScene Scene)
        {
            ListSegment = new List<SceneMotionSegment>();
            ListSegment.Add(new SceneMotionSegment(Scene, null, 0, 0, 0));
            int StoryOffset = 0;
            foreach (SceneDialogue MovingDialogue in GetMovingDialogues(Scene))
            {
                int StoryEnd = MovingDialogue.Frame + StoryOffset;
                foreach (SceneDialoguePage Page in MovingDialogue.ListPage)
                {
                    if (Page.HasMotion())
                    {
                        // A page starts one story frame after the previous one, so their cues never share a frame.
                        SceneMotionSegment PageSegment = new SceneMotionSegment(Page.Motion, Page, MovingDialogue.Frame, StoryEnd + 1, Page.Motion.GetMotionLength());
                        ListSegment.Add(PageSegment);
                        StoryEnd = PageSegment.StoryStart + PageSegment.Length;
                    }
                }

                ListSegment.Add(new SceneMotionSegment(Scene.CreateMotionAfter(MovingDialogue.Frame), null, MovingDialogue.Frame, StoryEnd, 0));
                StoryOffset = StoryEnd - MovingDialogue.Frame;
            }

            StoryLength = Math.Max(0, Scene.FrameCount) + StoryOffset;
        }

        /// <summary>
        /// The dialogues that hold the scene and have a page timeline, in the order the scene reaches them.
        /// </summary>
        private static List<SceneDialogue> GetMovingDialogues(CinematicScene Scene)
        {
            List<SceneDialogue> ListMovingDialogue = new List<SceneDialogue>();
            HashSet<int> SetDialogueFrame = new HashSet<int>();
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                // Only the first dialogue of a frame is shown.
                bool Shown = Dialogue.Frame >= 0 && Dialogue.Frame < Scene.FrameCount && Dialogue.ListPage.Count > 0 && SetDialogueFrame.Add(Dialogue.Frame);
                if (Shown && Dialogue.WaitForConfirm && HasPageMotion(Dialogue))
                {
                    ListMovingDialogue.Add(Dialogue);
                }
            }

            ListMovingDialogue.Sort(CompareDialogueFrames);
            return ListMovingDialogue;
        }

        private static bool HasPageMotion(SceneDialogue Dialogue)
        {
            foreach (SceneDialoguePage Page in Dialogue.ListPage)
            {
                if (Page.HasMotion())
                {
                    return true;
                }
            }

            return false;
        }

        private static int CompareDialogueFrames(SceneDialogue FirstDialogue, SceneDialogue SecondDialogue)
        {
            return FirstDialogue.Frame.CompareTo(SecondDialogue.Frame);
        }

        /// <summary>
        /// The segment of a page; null when the page has no timeline.
        /// </summary>
        public SceneMotionSegment GetPageSegment(SceneDialoguePage Page)
        {
            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null && Segment.Page == Page)
                {
                    return Segment;
                }
            }

            return null;
        }

        /// <summary>
        /// Length of the page timelines played before the scene reaches that frame.
        /// </summary>
        public int GetStoryOffset(int SceneFrame)
        {
            int StoryOffset = 0;
            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page == null && Segment.SceneFrame < SceneFrame)
                {
                    StoryOffset = Segment.StoryStart - Segment.SceneFrame;
                }
            }

            return StoryOffset;
        }

        /// <summary>
        /// The story frame reached at that frame of a page's timeline. A page that doesn't move anything stays where the pages before it end.
        /// </summary>
        public int GetPageStoryFrame(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            int StoryFrame = Dialogue.Frame + GetStoryOffset(Dialogue.Frame);
            for (int P = 0; P <= PageIndex; P++)
            {
                SceneMotionSegment PageSegment = GetPageSegment(Dialogue.ListPage[P]);
                if (PageSegment != null)
                {
                    StoryFrame = PageSegment.StoryStart + PageSegment.Length;
                    if (P == PageIndex)
                    {
                        StoryFrame = PageSegment.StoryStart + Math.Min(PageFrame, PageSegment.Length);
                    }
                }
            }

            return StoryFrame;
        }

        /// <summary>
        /// The clips of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneModelClip> GetOrderedClips()
        {
            List<SceneModelClip> ListOrderedClip = new List<SceneModelClip>(ListSegment[0].Timeline.ListModelClip);
            if (ListSegment.Count > 1)
            {
                ListOrderedClip.Clear();
                foreach (SceneModelClip SceneClip in ListSegment[0].Timeline.ListModelClip)
                {
                    int EndFrame = SceneClip.EndFrame;
                    if (EndFrame >= 0)
                    {
                        EndFrame += GetStoryOffset(EndFrame);
                    }

                    ListOrderedClip.Add(CreateStoryClip(SceneClip, SceneClip.Frame + GetStoryOffset(SceneClip.Frame), EndFrame));
                }

                foreach (SceneMotionSegment Segment in ListSegment)
                {
                    if (Segment.Page != null)
                    {
                        AddPageClips(ListOrderedClip, Segment);
                    }
                }
            }

            ListOrderedClip.Sort(CompareClipFrames);
            return ListOrderedClip;
        }

        private static void AddPageClips(List<SceneModelClip> ListOrderedClip, SceneMotionSegment PageSegment)
        {
            foreach (SceneModelClip PageClip in PageSegment.Timeline.ListModelClip)
            {
                int EndFrame = PageClip.EndFrame;
                if (EndFrame >= 0)
                {
                    EndFrame += PageSegment.StoryStart;
                }

                ListOrderedClip.Add(CreateStoryClip(PageClip, PageClip.Frame + PageSegment.StoryStart, EndFrame));
            }
        }

        /// <summary>
        /// The camera follow cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneCameraFollow> GetOrderedFollows()
        {
            List<SceneCameraFollow> ListOrderedFollow = new List<SceneCameraFollow>();
            foreach (SceneCameraFollow SceneFollow in ListSegment[0].Timeline.ListCameraFollow)
            {
                ListOrderedFollow.Add(SceneFollow.CopyTo(SceneFollow.Frame + GetStoryOffset(SceneFollow.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneCameraFollow PageFollow in Segment.Timeline.ListCameraFollow)
                    {
                        ListOrderedFollow.Add(PageFollow.CopyTo(PageFollow.Frame + Segment.StoryStart));
                    }
                }
            }

            ListOrderedFollow.Sort(CompareFollowFrames);
            return ListOrderedFollow;
        }

        /// <summary>
        /// The camera focus cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneCameraFocus> GetOrderedFocuses()
        {
            List<SceneCameraFocus> ListOrderedFocus = new List<SceneCameraFocus>();
            foreach (SceneCameraFocus SceneFocusCue in ListSegment[0].Timeline.ListCameraFocus)
            {
                ListOrderedFocus.Add(SceneFocusCue.CopyTo(SceneFocusCue.Frame + GetStoryOffset(SceneFocusCue.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneCameraFocus PageFocusCue in Segment.Timeline.ListCameraFocus)
                    {
                        ListOrderedFocus.Add(PageFocusCue.CopyTo(PageFocusCue.Frame + Segment.StoryStart));
                    }
                }
            }

            ListOrderedFocus.Sort(CompareFocusFrames);
            return ListOrderedFocus;
        }

        /// <summary>
        /// The gestures of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneGesture> GetOrderedGestures()
        {
            List<SceneGesture> ListOrderedGesture = new List<SceneGesture>();
            foreach (SceneGesture StageGesture in ListSegment[0].Timeline.ListGesture)
            {
                ListOrderedGesture.Add(StageGesture.CopyTo(StageGesture.Frame + GetStoryOffset(StageGesture.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneGesture PageGesture in Segment.Timeline.ListGesture)
                    {
                        ListOrderedGesture.Add(PageGesture.CopyTo(PageGesture.Frame + Segment.StoryStart));
                    }
                }
            }

            ListOrderedGesture.Sort(CompareGestureFrames);
            return ListOrderedGesture;
        }

        /// <summary>
        /// The color cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneColorGrade> GetOrderedColorGrades()
        {
            List<SceneColorGrade> ListOrderedGrade = new List<SceneColorGrade>();
            foreach (SceneColorGrade SceneGrade in ListSegment[0].Timeline.ListColorGrade)
            {
                ListOrderedGrade.Add(SceneGrade.CopyTo(SceneGrade.Frame + GetStoryOffset(SceneGrade.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneColorGrade PageGrade in Segment.Timeline.ListColorGrade)
                    {
                        ListOrderedGrade.Add(PageGrade.CopyTo(PageGrade.Frame + Segment.StoryStart));
                    }
                }
            }

            ListOrderedGrade.Sort(CompareGradeFrames);
            return ListOrderedGrade;
        }

        /// <summary>
        /// The audio cues of the scene and of its pages at their story frames.
        /// </summary>
        public List<SceneAudio> GetStoryAudio()
        {
            List<SceneAudio> ListSceneAudio = ListSegment[0].Timeline.ListAudio;
            if (ListSegment.Count == 1)
            {
                return ListSceneAudio;
            }

            List<SceneAudio> ListStoryAudio = new List<SceneAudio>();
            foreach (SceneAudio SceneCue in ListSceneAudio)
            {
                ListStoryAudio.Add(SceneCue.CopyTo(SceneCue.Frame + GetStoryOffset(SceneCue.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneAudio PageCue in Segment.Timeline.ListAudio)
                    {
                        ListStoryAudio.Add(PageCue.CopyTo(PageCue.Frame + Segment.StoryStart));
                    }
                }
            }

            return ListStoryAudio;
        }

        /// <summary>
        /// The texture cues of the scene and of its pages at their story frames.
        /// </summary>
        public List<SceneTexture> GetStoryTextures()
        {
            List<SceneTexture> ListSceneTexture = ListSegment[0].Timeline.ListTexture;
            if (ListSegment.Count == 1)
            {
                return ListSceneTexture;
            }

            List<SceneTexture> ListStoryTexture = new List<SceneTexture>();
            foreach (SceneTexture SceneCue in ListSceneTexture)
            {
                ListStoryTexture.Add(SceneCue.CopyTo(SceneCue.Frame + GetStoryOffset(SceneCue.Frame)));
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneTexture PageCue in Segment.Timeline.ListTexture)
                    {
                        ListStoryTexture.Add(PageCue.CopyTo(PageCue.Frame + Segment.StoryStart));
                    }
                }
            }

            return ListStoryTexture;
        }

        private static int CompareFollowFrames(SceneCameraFollow FirstFollow, SceneCameraFollow SecondFollow)
        {
            return FirstFollow.Frame.CompareTo(SecondFollow.Frame);
        }

        private static int CompareFocusFrames(SceneCameraFocus FirstFocus, SceneCameraFocus SecondFocus)
        {
            return FirstFocus.Frame.CompareTo(SecondFocus.Frame);
        }

        private static int CompareGradeFrames(SceneColorGrade FirstGrade, SceneColorGrade SecondGrade)
        {
            return FirstGrade.Frame.CompareTo(SecondGrade.Frame);
        }

        private static int CompareGestureFrames(SceneGesture FirstGesture, SceneGesture SecondGesture)
        {
            return FirstGesture.Frame.CompareTo(SecondGesture.Frame);
        }

        private static SceneModelClip CreateStoryClip(SceneModelClip Clip, int StoryFrame, int StoryEndFrame)
        {
            SceneModelClip StoryClip = new SceneModelClip();
            StoryClip.Frame = StoryFrame;
            StoryClip.EndFrame = StoryEndFrame;
            StoryClip.ModelName = Clip.ModelName;
            StoryClip.Clip = Clip.Clip;
            StoryClip.BlendFrames = Clip.BlendFrames;
            StoryClip.Loop = Clip.Loop;
            StoryClip.Speed = Clip.Speed;
            StoryClip.ClipStartFrame = Clip.ClipStartFrame;
            StoryClip.HoldDuringBlend = Clip.HoldDuringBlend;
            return StoryClip;
        }

        private static int CompareClipFrames(SceneModelClip FirstClip, SceneModelClip SecondClip)
        {
            return FirstClip.Frame.CompareTo(SecondClip.Frame);
        }

        public SceneCameraCut GetCameraCut(float StoryFrame)
        {
            int SegmentIndex = GetSegmentIndex(StoryFrame);
            SceneCameraCut ActiveCut = ListSegment[SegmentIndex].Timeline.GetCameraCut(GetSegmentFrame(SegmentIndex, StoryFrame));
            while (ActiveCut == null && SegmentIndex > 0)
            {
                SegmentIndex--;
                ActiveCut = ListSegment[SegmentIndex].Timeline.GetCameraCut(GetSegmentFrame(SegmentIndex, StoryFrame));
            }

            return ActiveCut;
        }

        public Vector3 GetCameraPosition(string CameraName, float StoryFrame)
        {
            return SampleVector(GetSegmentIndex(StoryFrame), SceneKeyIndex.VectorTracks.CameraPosition, CameraName, CinematicScene.DefaultCameraPosition, StoryFrame);
        }

        public Vector3 GetCameraTarget(string CameraName, float StoryFrame)
        {
            return SampleVector(GetSegmentIndex(StoryFrame), SceneKeyIndex.VectorTracks.CameraTarget, CameraName, CinematicScene.DefaultCameraTarget, StoryFrame);
        }

        public float GetCameraFieldOfView(string CameraName, float StoryFrame)
        {
            return SampleCameraValue(GetSegmentIndex(StoryFrame), SceneKeyIndex.CameraValues.FieldOfView, CameraName, CinematicScene.DefaultFieldOfView, StoryFrame);
        }

        public float GetCameraRoll(string CameraName, float StoryFrame)
        {
            return SampleCameraValue(GetSegmentIndex(StoryFrame), SceneKeyIndex.CameraValues.Roll, CameraName, 0, StoryFrame);
        }

        public Vector3 GetObjectPosition(string ObjectName, Vector3 InitialPosition, float StoryFrame)
        {
            return SampleVector(GetSegmentIndex(StoryFrame), SceneKeyIndex.VectorTracks.Position, ObjectName, InitialPosition, StoryFrame);
        }

        public Vector3 GetObjectScale(string ObjectName, Vector3 InitialScale, float StoryFrame)
        {
            return SampleVector(GetSegmentIndex(StoryFrame), SceneKeyIndex.VectorTracks.Scale, ObjectName, InitialScale, StoryFrame);
        }

        public Quaternion GetObjectRotation(string ObjectName, Quaternion InitialRotation, float StoryFrame)
        {
            return SampleRotation(GetSegmentIndex(StoryFrame), ObjectName, InitialRotation, StoryFrame);
        }

        private int GetSegmentIndex(float StoryFrame)
        {
            int SegmentIndex = ListSegment.Count - 1;
            while (SegmentIndex > 0)
            {
                SceneMotionSegment Segment = ListSegment[SegmentIndex];
                // The scene leaves the last page on the first moment after it; the page's own last frame still belongs to the page.
                if (Segment.StoryStart < StoryFrame || (Segment.Page != null && Segment.StoryStart == StoryFrame))
                {
                    return SegmentIndex;
                }

                SegmentIndex--;
            }

            return 0;
        }

        /// <summary>
        /// The frame a segment's timeline is on at that moment. An object no later segment moves still follows the scene's clock.
        /// </summary>
        private float GetSegmentFrame(int SegmentIndex, float StoryFrame)
        {
            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            if (Segment.Page != null)
            {
                return Math.Min(StoryFrame - Segment.StoryStart, Segment.Length);
            }

            SceneMotionSegment CurrentSegment = ListSegment[GetSegmentIndex(StoryFrame)];
            if (CurrentSegment.Page != null)
            {
                return CurrentSegment.SceneFrame;
            }

            return CurrentSegment.SceneFrame + (StoryFrame - CurrentSegment.StoryStart);
        }

        private Vector3 SampleVector(int SegmentIndex, SceneKeyIndex.VectorTracks Track, string ObjectName, Vector3 InitialCoordinates, float StoryFrame)
        {
            while (SegmentIndex > 0 && !SegmentMovesVector(SegmentIndex, Track, ObjectName))
            {
                SegmentIndex--;
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneVectorTrack ObjectTrack = Segment.KeyIndex.GetVectorTrack(Track, ObjectName);
            if (SegmentIndex == 0)
            {
                if (ObjectTrack == null)
                {
                    return InitialCoordinates;
                }

                return ObjectTrack.Sample(InitialCoordinates, GetSegmentFrame(0, StoryFrame));
            }

            Vector3 StartCoordinates = SampleVector(SegmentIndex - 1, Track, ObjectName, InitialCoordinates, Segment.StoryStart);
            if (ObjectTrack == null)
            {
                return StartCoordinates;
            }

            float SegmentFrame = GetSegmentFrame(SegmentIndex, StoryFrame);
            if (Segment.Page != null)
            {
                return ObjectTrack.SampleFrom(StartCoordinates, 0, StartCoordinates, SegmentFrame);
            }

            return ObjectTrack.SampleFrom(StartCoordinates, Segment.SceneFrame, InitialCoordinates, SegmentFrame);
        }

        private Quaternion SampleRotation(int SegmentIndex, string ObjectName, Quaternion InitialRotation, float StoryFrame)
        {
            while (SegmentIndex > 0 && !SegmentMovesRotation(SegmentIndex, ObjectName))
            {
                SegmentIndex--;
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneRotationTrack ObjectTrack = Segment.KeyIndex.GetRotationTrack(ObjectName);
            if (SegmentIndex == 0)
            {
                if (ObjectTrack == null)
                {
                    return InitialRotation;
                }

                return ObjectTrack.Sample(InitialRotation, GetSegmentFrame(0, StoryFrame));
            }

            Quaternion StartRotation = SampleRotation(SegmentIndex - 1, ObjectName, InitialRotation, Segment.StoryStart);
            if (ObjectTrack == null)
            {
                return StartRotation;
            }

            return ObjectTrack.SampleFrom(StartRotation, GetStartFrame(Segment), GetSegmentFrame(SegmentIndex, StoryFrame));
        }

        private float SampleCameraValue(int SegmentIndex, SceneKeyIndex.CameraValues Value, string CameraName, float InitialValue, float StoryFrame)
        {
            while (SegmentIndex > 0 && !SegmentMovesCameraValue(SegmentIndex, Value, CameraName))
            {
                SegmentIndex--;
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneCameraValueTrack CameraTrack = Segment.KeyIndex.GetCameraValueTrack(Value, CameraName);
            if (SegmentIndex == 0)
            {
                if (CameraTrack == null)
                {
                    return InitialValue;
                }

                return CameraTrack.Sample(InitialValue, GetSegmentFrame(0, StoryFrame));
            }

            float StartValue = SampleCameraValue(SegmentIndex - 1, Value, CameraName, InitialValue, Segment.StoryStart);
            if (CameraTrack == null)
            {
                return StartValue;
            }

            return CameraTrack.SampleFrom(StartValue, GetStartFrame(Segment), GetSegmentFrame(SegmentIndex, StoryFrame));
        }

        private static int GetStartFrame(SceneMotionSegment Segment)
        {
            if (Segment.Page != null)
            {
                return 0;
            }

            return Segment.SceneFrame;
        }

        // The scene after a dialogue moves on from its pages only for what those pages moved; the rest keeps the motion it already had.
        private bool SegmentMovesVector(int SegmentIndex, SceneKeyIndex.VectorTracks Track, string ObjectName)
        {
            if (ListSegment[SegmentIndex].Page != null)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetVectorTrack(Track, ObjectName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Page != null; S--)
            {
                if (ListSegment[S].KeyIndex.GetVectorTrack(Track, ObjectName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool SegmentMovesRotation(int SegmentIndex, string ObjectName)
        {
            if (ListSegment[SegmentIndex].Page != null)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetRotationTrack(ObjectName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Page != null; S--)
            {
                if (ListSegment[S].KeyIndex.GetRotationTrack(ObjectName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool SegmentMovesCameraValue(int SegmentIndex, SceneKeyIndex.CameraValues Value, string CameraName)
        {
            if (ListSegment[SegmentIndex].Page != null)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetCameraValueTrack(Value, CameraName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Page != null; S--)
            {
                if (ListSegment[S].KeyIndex.GetCameraValueTrack(Value, CameraName) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
