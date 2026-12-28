using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Where the cameras and objects of a scene are at any moment, dialogue page timelines included. A moment is a story frame: the scene
    /// frame plus the length of the page timelines played before it. In a scene without page timelines, story and scene frames are the same.
    /// Each segment starts from the pose the one before it ends on, so a key after a dialogue moves from where its pages left the object.
    /// What an answer of the player shows plays the same way: it holds the scene on its dialogue, then the scene goes on. The boxes of a scene follow one another likewise.
    /// What an answer plays while the scene goes on is a layer: it has a motion of its own, asked first. The scene under it doesn't know about it, so it needs nothing to go on when the layer ends.
    /// </summary>
    public sealed class SceneMotion
    {
        // The scene being played, answers included.
        private readonly CinematicScene Scene;
        // The scene until its first moving dialogue, the page timelines of that dialogue, the scene until the next one, and so on.
        private readonly List<SceneMotionSegment> ListSegment;
        public readonly int StoryLength;
        // Whether this is the motion of a layer: its first movements leave from where the scene has everything when it starts.
        private readonly bool IsLayer;
        // The motions of the layers of the scene, in the same order.
        private readonly List<SceneMotion> ListLayerMotion;

        public SceneMotion(CinematicScene Scene)
            : this(Scene, false)
        {
        }

        private SceneMotion(CinematicScene Scene, bool IsLayer)
        {
            this.Scene = Scene;
            this.IsLayer = IsLayer;
            ListLayerMotion = new List<SceneMotion>();
            foreach (SceneLayer PlayedLayer in Scene.ListLayer)
            {
                ListLayerMotion.Add(new SceneMotion(PlayedLayer.Timeline, true));
            }

            ListSegment = new List<SceneMotionSegment>();
            List<SceneDialogue> ListMovingDialogue = new List<SceneDialogue>();
            if (!IsLayer)
            {
                ListMovingDialogue = GetMovingDialogues(Scene);
            }

            List<SceneRoutePart> ListPart = Scene.GetRouteParts();
            int StoryOffset = 0;
            for (int P = 0; P < ListPart.Count; P++)
            {
                SceneRoutePart ScenePart = ListPart[P];
                int LastFrame = int.MaxValue;
                if (P + 1 < ListPart.Count)
                {
                    LastFrame = ListPart[P + 1].Frame - 1;
                }

                List<SceneDialogue> ListPartDialogue = new List<SceneDialogue>();
                foreach (SceneDialogue MovingDialogue in ListMovingDialogue)
                {
                    if (MovingDialogue.Frame >= ScenePart.Frame && MovingDialogue.Frame <= LastFrame)
                    {
                        ListPartDialogue.Add(MovingDialogue);
                    }
                }

                int LastTimelineFrame = GetLastTimelineFrame(ScenePart, ListPartDialogue, 0, LastFrame);
                if (ScenePart.TimelineFrame == 0)
                {
                    ListSegment.Add(new SceneMotionSegment(ScenePart, ScenePart.Frame + StoryOffset, LastTimelineFrame));
                }
                else
                {
                    ListSegment.Add(new SceneMotionSegment(ScenePart.Timeline, ScenePart.Frame - 1, ScenePart.Frame - 1 + StoryOffset, ScenePart.TimelineFrame - 1, LastTimelineFrame));
                }

                for (int D = 0; D < ListPartDialogue.Count; D++)
                {
                    int DialogueFrame = ListPartDialogue[D].Frame;
                    int StoryEnd = DialogueFrame + StoryOffset;
                    foreach (SceneDialoguePage Page in ListPartDialogue[D].ListPage)
                    {
                        if (Page.HasMotion())
                        {
                            // A page starts one story frame after the previous one, so their cues never share a frame.
                            SceneMotionSegment PageSegment = new SceneMotionSegment(Page, DialogueFrame, StoryEnd + 1);
                            ListSegment.Add(PageSegment);
                            StoryEnd = PageSegment.StoryStart + PageSegment.Length;
                        }
                    }

                    LastTimelineFrame = GetLastTimelineFrame(ScenePart, ListPartDialogue, D + 1, LastFrame);
                    ListSegment.Add(new SceneMotionSegment(ScenePart.Timeline, DialogueFrame, StoryEnd, ScenePart.GetTimelineFrame(DialogueFrame), LastTimelineFrame));
                    StoryOffset = StoryEnd - DialogueFrame;
                }
            }

            StoryLength = Math.Max(0, Scene.FrameCount) + StoryOffset;
        }

        /// <summary>
        /// The frame of its own timeline a part stops on: that of its next moving dialogue, or its last one.
        /// </summary>
        private static int GetLastTimelineFrame(SceneRoutePart ScenePart, List<SceneDialogue> ListPartDialogue, int NextDialogueIndex, int LastFrame)
        {
            if (NextDialogueIndex < ListPartDialogue.Count)
            {
                return ScenePart.GetTimelineFrame(ListPartDialogue[NextDialogueIndex].Frame);
            }

            if (LastFrame == int.MaxValue)
            {
                return int.MaxValue;
            }

            return ScenePart.GetTimelineFrame(LastFrame);
        }

        /// <summary>
        /// The dialogues that hold the scene and have a page timeline, in the order the scene reaches them. Those of a layer hold it without moving it.
        /// </summary>
        private static List<SceneDialogue> GetMovingDialogues(CinematicScene Scene)
        {
            List<SceneDialogue> ListMovingDialogue = new List<SceneDialogue>();
            foreach (SceneDialogue Dialogue in Scene.GetShownDialogues())
            {
                if (Dialogue.WaitForConfirm && Dialogue.LayerIndex == 0 && HasPageMotion(Dialogue))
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
            return SceneEvent.CompareLayers(FirstDialogue, SecondDialogue);
        }

        /// <summary>
        /// The model the scene places under that name; null for anything else.
        /// </summary>
        public SceneModel GetPlacement(string ObjectName)
        {
            foreach (SceneModel Placement in Scene.ListModel)
            {
                if (Placement.Name == ObjectName)
                {
                    return Placement;
                }
            }

            return null;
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
        /// Gives the copy of a cue made for the story frames the layer of the cue, which ends on a story frame too.
        /// </summary>
        private void SetStoryLayer(SceneEvent StoryCue, SceneEvent SceneCue)
        {
            if (SceneCue.LayerIndex > 0)
            {
                StoryCue.SetLayer(SceneCue.LayerIndex, SceneCue.LayerEnd + GetStoryOffset(SceneCue.LayerEnd));
            }
        }

        /// <summary>
        /// The clips of the scene and of its pages at their story frames, in the order they start. Those of a layer come after those under it.
        /// </summary>
        public List<SceneModelClip> GetOrderedClips()
        {
            List<SceneModelClip> ListOrderedClip = new List<SceneModelClip>(Scene.ListModelClip);
            if (ListSegment.Count > 1)
            {
                ListOrderedClip.Clear();
                foreach (SceneModelClip SceneClip in Scene.ListModelClip)
                {
                    int EndFrame = SceneClip.EndFrame;
                    if (EndFrame >= 0)
                    {
                        EndFrame += GetStoryOffset(EndFrame);
                    }

                    SceneModelClip StoryClip = SceneClip.CopyTo(SceneClip.Frame + GetStoryOffset(SceneClip.Frame), EndFrame);
                    SetStoryLayer(StoryClip, SceneClip);
                    ListOrderedClip.Add(StoryClip);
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

                ListOrderedClip.Add(PageClip.CopyTo(PageClip.Frame + PageSegment.StoryStart, EndFrame));
            }
        }

        /// <summary>
        /// The camera follow cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneCameraFollow> GetOrderedFollows()
        {
            List<SceneCameraFollow> ListOrderedFollow = new List<SceneCameraFollow>();
            foreach (SceneCameraFollow SceneFollow in Scene.ListCameraFollow)
            {
                SceneCameraFollow StoryFollow = SceneFollow.CopyTo(SceneFollow.Frame + GetStoryOffset(SceneFollow.Frame));
                SetStoryLayer(StoryFollow, SceneFollow);
                ListOrderedFollow.Add(StoryFollow);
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
            foreach (SceneCameraFocus SceneFocusCue in Scene.ListCameraFocus)
            {
                SceneCameraFocus StoryFocus = SceneFocusCue.CopyTo(SceneFocusCue.Frame + GetStoryOffset(SceneFocusCue.Frame));
                SetStoryLayer(StoryFocus, SceneFocusCue);
                ListOrderedFocus.Add(StoryFocus);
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
            foreach (SceneGesture StageGesture in Scene.ListGesture)
            {
                SceneGesture StoryGesture = StageGesture.CopyTo(StageGesture.Frame + GetStoryOffset(StageGesture.Frame));
                SetStoryLayer(StoryGesture, StageGesture);
                ListOrderedGesture.Add(StoryGesture);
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
        /// The attachments of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneAttachment> GetOrderedAttachments()
        {
            List<SceneAttachment> ListOrderedAttachment = new List<SceneAttachment>();
            foreach (SceneAttachment StageAttachment in Scene.ListAttachment)
            {
                SceneAttachment StoryAttachment = StageAttachment.CopyTo(StageAttachment.Frame + GetStoryOffset(StageAttachment.Frame));
                SetStoryLayer(StoryAttachment, StageAttachment);
                InsertAttachment(ListOrderedAttachment, StoryAttachment);
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneAttachment PageAttachment in Segment.Timeline.ListAttachment)
                    {
                        InsertAttachment(ListOrderedAttachment, PageAttachment.CopyTo(PageAttachment.Frame + Segment.StoryStart));
                    }
                }
            }

            return ListOrderedAttachment;
        }

        /// <summary>
        /// The faces of the scene and of its pages at their story frames, in the order they start. Those on the same frame keep their order.
        /// </summary>
        public List<SceneFace> GetOrderedFaces()
        {
            List<SceneFace> ListOrderedFace = new List<SceneFace>();
            foreach (SceneFace StageFace in Scene.ListFace)
            {
                SceneFace StoryFace = StageFace.CopyTo(StageFace.Frame + GetStoryOffset(StageFace.Frame));
                SetStoryLayer(StoryFace, StageFace);
                InsertFace(ListOrderedFace, StoryFace);
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneFace PageFace in Segment.Timeline.ListFace)
                    {
                        InsertFace(ListOrderedFace, PageFace.CopyTo(PageFace.Frame + Segment.StoryStart));
                    }
                }
            }

            return ListOrderedFace;
        }

        private static void InsertFace(List<SceneFace> ListOrderedFace, SceneFace NextFace)
        {
            int FaceIndex = ListOrderedFace.Count;
            while (FaceIndex > 0 && SceneEvent.CompareLayers(ListOrderedFace[FaceIndex - 1], NextFace) > 0)
            {
                FaceIndex--;
            }

            ListOrderedFace.Insert(FaceIndex, NextFace);
        }

        /// <summary>
        /// The speeches of the scene and of its pages at their story frames, in the order they start. Those on the same frame keep their order.
        /// </summary>
        public List<SceneSpeech> GetOrderedSpeeches()
        {
            List<SceneSpeech> ListOrderedSpeech = new List<SceneSpeech>();
            foreach (SceneSpeech StageSpeech in Scene.ListSpeech)
            {
                SceneSpeech StorySpeech = StageSpeech.CopyTo(StageSpeech.Frame + GetStoryOffset(StageSpeech.Frame));
                SetStoryLayer(StorySpeech, StageSpeech);
                InsertSpeech(ListOrderedSpeech, StorySpeech);
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneSpeech PageSpeech in Segment.Timeline.ListSpeech)
                    {
                        InsertSpeech(ListOrderedSpeech, PageSpeech.CopyTo(PageSpeech.Frame + Segment.StoryStart));
                    }
                }
            }

            return ListOrderedSpeech;
        }

        private static void InsertSpeech(List<SceneSpeech> ListOrderedSpeech, SceneSpeech NextSpeech)
        {
            int SpeechIndex = ListOrderedSpeech.Count;
            while (SpeechIndex > 0 && SceneEvent.CompareLayers(ListOrderedSpeech[SpeechIndex - 1], NextSpeech) > 0)
            {
                SpeechIndex--;
            }

            ListOrderedSpeech.Insert(SpeechIndex, NextSpeech);
        }

        /// <summary>
        /// The attachment in effect for an object at that moment; null when its placement still says who holds it.
        /// </summary>
        public SceneAttachment GetAttachment(string ObjectName, float StoryFrame)
        {
            SceneAttachment ActiveAttachment = null;
            foreach (SceneAttachment StoryAttachment in GetOrderedAttachments())
            {
                if (StoryAttachment.ObjectName == ObjectName && StoryAttachment.IsPlaying(StoryFrame))
                {
                    ActiveAttachment = StoryAttachment;
                }
            }

            return ActiveAttachment;
        }

        // Those on the same frame keep their order: the last one holds the object, as the last key on a frame places it.
        private static void InsertAttachment(List<SceneAttachment> ListOrderedAttachment, SceneAttachment NextAttachment)
        {
            int AttachmentIndex = ListOrderedAttachment.Count;
            while (AttachmentIndex > 0 && SceneEvent.CompareLayers(ListOrderedAttachment[AttachmentIndex - 1], NextAttachment) > 0)
            {
                AttachmentIndex--;
            }

            ListOrderedAttachment.Insert(AttachmentIndex, NextAttachment);
        }

        /// <summary>
        /// The color cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneColorGrade> GetOrderedColorGrades()
        {
            List<SceneColorGrade> ListOrderedGrade = new List<SceneColorGrade>();
            foreach (SceneColorGrade SceneGrade in Scene.ListColorGrade)
            {
                SceneColorGrade StoryGrade = SceneGrade.CopyTo(SceneGrade.Frame + GetStoryOffset(SceneGrade.Frame));
                SetStoryLayer(StoryGrade, SceneGrade);
                ListOrderedGrade.Add(StoryGrade);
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
        /// The film cues of the scene and of its pages at their story frames, in the order they start.
        /// </summary>
        public List<SceneFilmLook> GetOrderedFilmLooks()
        {
            List<SceneFilmLook> ListOrderedLook = new List<SceneFilmLook>();
            foreach (SceneFilmLook SceneLook in Scene.ListFilmLook)
            {
                SceneFilmLook StoryLook = SceneLook.CopyTo(SceneLook.Frame + GetStoryOffset(SceneLook.Frame));
                SetStoryLayer(StoryLook, SceneLook);
                ListOrderedLook.Add(StoryLook);
            }

            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.Page != null)
                {
                    foreach (SceneFilmLook PageLook in Segment.Timeline.ListFilmLook)
                    {
                        ListOrderedLook.Add(PageLook.CopyTo(PageLook.Frame + Segment.StoryStart));
                    }
                }
            }

            ListOrderedLook.Sort(CompareLookFrames);
            return ListOrderedLook;
        }

        /// <summary>
        /// The audio cues of the scene and of its pages at their story frames.
        /// </summary>
        public List<SceneAudio> GetStoryAudio()
        {
            List<SceneAudio> ListSceneAudio = Scene.ListAudio;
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
            List<SceneTexture> ListSceneTexture = Scene.ListTexture;
            if (ListSegment.Count == 1)
            {
                return ListSceneTexture;
            }

            List<SceneTexture> ListStoryTexture = new List<SceneTexture>();
            foreach (SceneTexture SceneCue in ListSceneTexture)
            {
                SceneTexture StoryCue = SceneCue.CopyTo(SceneCue.Frame + GetStoryOffset(SceneCue.Frame));
                SetStoryLayer(StoryCue, SceneCue);
                ListStoryTexture.Add(StoryCue);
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
            return SceneEvent.CompareLayers(FirstFollow, SecondFollow);
        }

        private static int CompareFocusFrames(SceneCameraFocus FirstFocus, SceneCameraFocus SecondFocus)
        {
            return SceneEvent.CompareLayers(FirstFocus, SecondFocus);
        }

        private static int CompareLookFrames(SceneFilmLook FirstLook, SceneFilmLook SecondLook)
        {
            return SceneEvent.CompareLayers(FirstLook, SecondLook);
        }

        private static int CompareGradeFrames(SceneColorGrade FirstGrade, SceneColorGrade SecondGrade)
        {
            return SceneEvent.CompareLayers(FirstGrade, SecondGrade);
        }

        private static int CompareGestureFrames(SceneGesture FirstGesture, SceneGesture SecondGesture)
        {
            return SceneEvent.CompareLayers(FirstGesture, SecondGesture);
        }

        private static int CompareClipFrames(SceneModelClip FirstClip, SceneModelClip SecondClip)
        {
            return SceneEvent.CompareLayers(FirstClip, SecondClip);
        }

        public SceneCameraCut GetCameraCut(float StoryFrame)
        {
            return GetCameraCut(StoryFrame, out int CutStoryFrame);
        }

        /// <summary>
        /// The camera change in effect, and the story frame it came on.
        /// </summary>
        public SceneCameraCut GetCameraCut(float StoryFrame, out int CutStoryFrame)
        {
            CutStoryFrame = 0;
            for (int L = ListLayerMotion.Count - 1; L >= 0; L--)
            {
                SceneLayer PlayedLayer = Scene.ListLayer[L];
                float SceneFrame = GetSceneFrame(StoryFrame);
                if (PlayedLayer.Covers(SceneFrame))
                {
                    int CutLayerFrame;
                    SceneCameraCut LayerCut = ListLayerMotion[L].GetCameraCut(SceneFrame - PlayedLayer.StartFrame, out CutLayerFrame);
                    if (LayerCut != null)
                    {
                        CutStoryFrame = GetLayerStoryStart(PlayedLayer) + CutLayerFrame;
                        return LayerCut;
                    }
                }
            }

            int SegmentIndex = GetSegmentIndex(StoryFrame);
            SceneCameraCut ActiveCut = ListSegment[SegmentIndex].Timeline.GetCameraCut(GetSegmentFrame(SegmentIndex, StoryFrame));
            while (ActiveCut == null && SegmentIndex > 0)
            {
                SegmentIndex--;
                ActiveCut = ListSegment[SegmentIndex].Timeline.GetCameraCut(GetSegmentFrame(SegmentIndex, StoryFrame));
            }

            if (ActiveCut != null)
            {
                CutStoryFrame = ListSegment[SegmentIndex].StoryStart + ActiveCut.Frame - ListSegment[SegmentIndex].TimelineFrame;
            }

            return ActiveCut;
        }

        public Vector3 GetCameraPosition(string CameraName, float StoryFrame)
        {
            return GetVector(SceneKeyIndex.VectorTracks.CameraPosition, CameraName, CinematicScene.DefaultCameraPosition, StoryFrame, ListLayerMotion.Count);
        }

        public Vector3 GetCameraTarget(string CameraName, float StoryFrame)
        {
            return GetVector(SceneKeyIndex.VectorTracks.CameraTarget, CameraName, CinematicScene.DefaultCameraTarget, StoryFrame, ListLayerMotion.Count);
        }

        public float GetCameraFieldOfView(string CameraName, float StoryFrame)
        {
            return GetCameraValue(SceneKeyIndex.CameraValues.FieldOfView, CameraName, CinematicScene.DefaultFieldOfView, StoryFrame, ListLayerMotion.Count);
        }

        public float GetCameraRoll(string CameraName, float StoryFrame)
        {
            return GetCameraValue(SceneKeyIndex.CameraValues.Roll, CameraName, 0, StoryFrame, ListLayerMotion.Count);
        }

        public Vector3 GetObjectPosition(string ObjectName, Vector3 InitialPosition, float StoryFrame)
        {
            return GetVector(SceneKeyIndex.VectorTracks.Position, ObjectName, InitialPosition, StoryFrame, ListLayerMotion.Count);
        }

        public Vector3 GetObjectScale(string ObjectName, Vector3 InitialScale, float StoryFrame)
        {
            return GetVector(SceneKeyIndex.VectorTracks.Scale, ObjectName, InitialScale, StoryFrame, ListLayerMotion.Count);
        }

        public Quaternion GetObjectRotation(string ObjectName, Quaternion InitialRotation, float StoryFrame)
        {
            return GetRotation(ObjectName, InitialRotation, StoryFrame, ListLayerMotion.Count);
        }

        /// <summary>
        /// The frame of the scene under way at that moment. A page holds the scene on the frame of its dialogue, and the layers with it.
        /// </summary>
        private float GetSceneFrame(float StoryFrame)
        {
            SceneMotionSegment Segment = ListSegment[GetSegmentIndex(StoryFrame)];
            if (Segment.Page != null)
            {
                return Segment.SceneFrame;
            }

            return Segment.SceneFrame + StoryFrame - Segment.StoryStart;
        }

        private int GetLayerStoryStart(SceneLayer PlayedLayer)
        {
            return PlayedLayer.StartFrame + GetStoryOffset(PlayedLayer.StartFrame);
        }

        /// <summary>
        /// Where the scene has an object or a camera at that moment, with the first layers over it. What a layer moves leaves from where it was just before the layer.
        /// </summary>
        private Vector3 GetVector(SceneKeyIndex.VectorTracks Track, string ObjectName, Vector3 InitialCoordinates, float StoryFrame, int LayerCount)
        {
            Vector3 Coordinates = SampleVector(GetSegmentIndex(StoryFrame), Track, ObjectName, InitialCoordinates, StoryFrame);
            for (int L = 0; L < LayerCount; L++)
            {
                SceneLayer PlayedLayer = Scene.ListLayer[L];
                float SceneFrame = GetSceneFrame(StoryFrame);
                if (PlayedLayer.Covers(SceneFrame) && ListLayerMotion[L].MovesVector(Track, ObjectName))
                {
                    Vector3 StartCoordinates = GetVector(Track, ObjectName, InitialCoordinates, GetLayerStoryStart(PlayedLayer) - 1, L);
                    Vector3 LayerCoordinates = ListLayerMotion[L].GetVector(Track, ObjectName, StartCoordinates, SceneFrame - PlayedLayer.StartFrame, 0);
                    Coordinates = Vector3.Lerp(Coordinates, LayerCoordinates, PlayedLayer.GetWeight(SceneFrame));
                }
            }

            return Coordinates;
        }

        private Quaternion GetRotation(string ObjectName, Quaternion InitialRotation, float StoryFrame, int LayerCount)
        {
            Quaternion Rotation = SampleRotation(GetSegmentIndex(StoryFrame), ObjectName, InitialRotation, StoryFrame);
            for (int L = 0; L < LayerCount; L++)
            {
                SceneLayer PlayedLayer = Scene.ListLayer[L];
                float SceneFrame = GetSceneFrame(StoryFrame);
                if (PlayedLayer.Covers(SceneFrame) && ListLayerMotion[L].MovesRotation(ObjectName))
                {
                    Quaternion StartRotation = GetRotation(ObjectName, InitialRotation, GetLayerStoryStart(PlayedLayer) - 1, L);
                    Quaternion LayerRotation = ListLayerMotion[L].GetRotation(ObjectName, StartRotation, SceneFrame - PlayedLayer.StartFrame, 0);
                    Rotation = Quaternion.Slerp(Rotation, LayerRotation, PlayedLayer.GetWeight(SceneFrame));
                }
            }

            return Rotation;
        }

        private float GetCameraValue(SceneKeyIndex.CameraValues Value, string CameraName, float InitialValue, float StoryFrame, int LayerCount)
        {
            float CameraValue = SampleCameraValue(GetSegmentIndex(StoryFrame), Value, CameraName, InitialValue, StoryFrame);
            for (int L = 0; L < LayerCount; L++)
            {
                SceneLayer PlayedLayer = Scene.ListLayer[L];
                float SceneFrame = GetSceneFrame(StoryFrame);
                if (PlayedLayer.Covers(SceneFrame) && ListLayerMotion[L].MovesCameraValue(Value, CameraName))
                {
                    float StartValue = GetCameraValue(Value, CameraName, InitialValue, GetLayerStoryStart(PlayedLayer) - 1, L);
                    float LayerValue = ListLayerMotion[L].GetCameraValue(Value, CameraName, StartValue, SceneFrame - PlayedLayer.StartFrame, 0);
                    CameraValue = MathHelper.Lerp(CameraValue, LayerValue, PlayedLayer.GetWeight(SceneFrame));
                }
            }

            return CameraValue;
        }

        private bool MovesVector(SceneKeyIndex.VectorTracks Track, string ObjectName)
        {
            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.KeyIndex.GetVectorTrack(Track, ObjectName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool MovesRotation(string ObjectName)
        {
            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.KeyIndex.GetRotationTrack(ObjectName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool MovesCameraValue(SceneKeyIndex.CameraValues Value, string CameraName)
        {
            foreach (SceneMotionSegment Segment in ListSegment)
            {
                if (Segment.KeyIndex.GetCameraValueTrack(Value, CameraName) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private int GetSegmentIndex(float StoryFrame)
        {
            int SegmentIndex = ListSegment.Count - 1;
            while (SegmentIndex > 0)
            {
                SceneMotionSegment Segment = ListSegment[SegmentIndex];
                if (Segment.Page != null)
                {
                    if (Segment.StoryStart <= StoryFrame)
                    {
                        return SegmentIndex;
                    }
                }
                else if (GetFrameBefore(Segment) < StoryFrame)
                {
                    return SegmentIndex;
                }

                SegmentIndex--;
            }

            return 0;
        }

        /// <summary>
        /// The last story frame of what plays before a segment, which starts on the first moment after it: a box or an answer starts on a frame of its own,
        /// while a timeline that goes on after a dialogue leaves the frame it goes on from to what played before.
        /// </summary>
        private static int GetFrameBefore(SceneMotionSegment Segment)
        {
            if (Segment.StartsTimeline)
            {
                return Segment.StoryStart - 1;
            }

            return Segment.StoryStart;
        }

        /// <summary>
        /// The frame a segment's timeline is on at that moment. An object no later segment moves still follows the clock of its timeline, which stops during the pages and answers.
        /// </summary>
        private float GetSegmentFrame(int SegmentIndex, float StoryFrame)
        {
            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            if (Segment.Page != null)
            {
                return Math.Min(StoryFrame - Segment.StoryStart, Segment.Length);
            }

            int ClockIndex = GetSegmentIndex(StoryFrame);
            while (ListSegment[ClockIndex].Clock != Segment.Clock)
            {
                ClockIndex--;
            }

            SceneMotionSegment ClockSegment = ListSegment[ClockIndex];
            return Math.Min(ClockSegment.TimelineFrame + (StoryFrame - ClockSegment.StoryStart), ClockSegment.LastTimelineFrame);
        }

        private Vector3 SampleVector(int SegmentIndex, SceneKeyIndex.VectorTracks Track, string ObjectName, Vector3 InitialCoordinates, float StoryFrame)
        {
            Vector3 StartCoordinates = InitialCoordinates;
            if (SegmentIndex > 0)
            {
                SceneMotionStart ObjectStart = GetVectorStart(SegmentIndex, Track, ObjectName, InitialCoordinates);
                SegmentIndex = ObjectStart.SegmentIndex;
                StartCoordinates = new Vector3(ObjectStart.StartPose.X, ObjectStart.StartPose.Y, ObjectStart.StartPose.Z);
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneVectorTrack ObjectTrack = Segment.KeyIndex.GetVectorTrack(Track, ObjectName);
            if (ObjectTrack == null)
            {
                return StartCoordinates;
            }

            float SegmentFrame = GetSegmentFrame(SegmentIndex, StoryFrame);
            if (SegmentIndex == 0 && !IsLayer)
            {
                return ObjectTrack.Sample(InitialCoordinates, SegmentFrame);
            }

            if (Segment.Page != null)
            {
                return ObjectTrack.SampleFrom(StartCoordinates, 0, StartCoordinates, SegmentFrame);
            }

            int StartFrame = GetStartFrame(Segment, ObjectTrack.FirstFrame);
            return ObjectTrack.SampleFrom(StartCoordinates, StartFrame, InitialCoordinates, Math.Max(StartFrame, SegmentFrame));
        }

        private Quaternion SampleRotation(int SegmentIndex, string ObjectName, Quaternion InitialRotation, float StoryFrame)
        {
            Quaternion StartRotation = InitialRotation;
            if (SegmentIndex > 0)
            {
                SceneMotionStart ObjectStart = GetRotationStart(SegmentIndex, ObjectName, InitialRotation);
                SegmentIndex = ObjectStart.SegmentIndex;
                StartRotation = new Quaternion(ObjectStart.StartPose);
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneRotationTrack ObjectTrack = Segment.KeyIndex.GetRotationTrack(ObjectName);
            if (ObjectTrack == null)
            {
                return StartRotation;
            }

            float SegmentFrame = GetSegmentFrame(SegmentIndex, StoryFrame);
            if (SegmentIndex == 0 && !IsLayer)
            {
                return ObjectTrack.Sample(InitialRotation, SegmentFrame);
            }

            int StartFrame = GetStartFrame(Segment, ObjectTrack.FirstFrame);
            return ObjectTrack.SampleFrom(StartRotation, StartFrame, Math.Max(StartFrame, SegmentFrame));
        }

        private float SampleCameraValue(int SegmentIndex, SceneKeyIndex.CameraValues Value, string CameraName, float InitialValue, float StoryFrame)
        {
            float StartValue = InitialValue;
            if (SegmentIndex > 0)
            {
                SceneMotionStart CameraStart = GetCameraValueStart(SegmentIndex, Value, CameraName, InitialValue);
                SegmentIndex = CameraStart.SegmentIndex;
                StartValue = CameraStart.StartPose.X;
            }

            SceneMotionSegment Segment = ListSegment[SegmentIndex];
            SceneCameraValueTrack CameraTrack = Segment.KeyIndex.GetCameraValueTrack(Value, CameraName);
            if (CameraTrack == null)
            {
                return StartValue;
            }

            float SegmentFrame = GetSegmentFrame(SegmentIndex, StoryFrame);
            if (SegmentIndex == 0 && !IsLayer)
            {
                return CameraTrack.Sample(InitialValue, SegmentFrame);
            }

            int StartFrame = GetStartFrame(Segment, CameraTrack.FirstFrame);
            return CameraTrack.SampleFrom(StartValue, StartFrame, Math.Max(StartFrame, SegmentFrame));
        }

        /// <summary>
        /// The frame of a segment its first movement leaves from. An answer shows where everything was left on its first frame: a key on that very frame is reached
        /// during the frame that leads to it.
        /// </summary>
        private static int GetStartFrame(SceneMotionSegment Segment, int FirstKeyFrame)
        {
            if (Segment.Page != null)
            {
                return 0;
            }

            return Math.Min(Segment.StartFrame, FirstKeyFrame - 1);
        }

        private SceneMotionStart GetVectorStart(int SegmentIndex, SceneKeyIndex.VectorTracks Track, string ObjectName, Vector3 InitialCoordinates)
        {
            Dictionary<string, SceneMotionStart> DicObjectStart = ListSegment[SegmentIndex].GetVectorStarts(Track);
            Vector4 InitialPose = new Vector4(InitialCoordinates, 0);
            SceneMotionStart ObjectStart;
            if (DicObjectStart.TryGetValue(ObjectName, out ObjectStart) && ObjectStart.InitialPose == InitialPose)
            {
                return ObjectStart;
            }

            int MovingIndex = SegmentIndex;
            while (MovingIndex > 0 && !SegmentMovesVector(MovingIndex, Track, ObjectName))
            {
                MovingIndex--;
            }

            Vector3 StartCoordinates = InitialCoordinates;
            if (MovingIndex > 0)
            {
                StartCoordinates = SampleVector(MovingIndex - 1, Track, ObjectName, InitialCoordinates, ListSegment[MovingIndex].StoryStart);
            }

            ObjectStart = new SceneMotionStart(MovingIndex, InitialPose, new Vector4(StartCoordinates, 0));
            DicObjectStart[ObjectName] = ObjectStart;
            return ObjectStart;
        }

        private SceneMotionStart GetRotationStart(int SegmentIndex, string ObjectName, Quaternion InitialRotation)
        {
            Dictionary<string, SceneMotionStart> DicObjectStart = ListSegment[SegmentIndex].DicRotationStart;
            Vector4 InitialPose = InitialRotation.ToVector4();
            SceneMotionStart ObjectStart;
            if (DicObjectStart.TryGetValue(ObjectName, out ObjectStart) && ObjectStart.InitialPose == InitialPose)
            {
                return ObjectStart;
            }

            int MovingIndex = SegmentIndex;
            while (MovingIndex > 0 && !SegmentMovesRotation(MovingIndex, ObjectName))
            {
                MovingIndex--;
            }

            Quaternion StartRotation = InitialRotation;
            if (MovingIndex > 0)
            {
                StartRotation = SampleRotation(MovingIndex - 1, ObjectName, InitialRotation, ListSegment[MovingIndex].StoryStart);
            }

            ObjectStart = new SceneMotionStart(MovingIndex, InitialPose, StartRotation.ToVector4());
            DicObjectStart[ObjectName] = ObjectStart;
            return ObjectStart;
        }

        private SceneMotionStart GetCameraValueStart(int SegmentIndex, SceneKeyIndex.CameraValues Value, string CameraName, float InitialValue)
        {
            Dictionary<string, SceneMotionStart> DicCameraStart = ListSegment[SegmentIndex].GetCameraValueStarts(Value);
            Vector4 InitialPose = new Vector4(InitialValue, 0, 0, 0);
            SceneMotionStart CameraStart;
            if (DicCameraStart.TryGetValue(CameraName, out CameraStart) && CameraStart.InitialPose == InitialPose)
            {
                return CameraStart;
            }

            int MovingIndex = SegmentIndex;
            while (MovingIndex > 0 && !SegmentMovesCameraValue(MovingIndex, Value, CameraName))
            {
                MovingIndex--;
            }

            float StartValue = InitialValue;
            if (MovingIndex > 0)
            {
                StartValue = SampleCameraValue(MovingIndex - 1, Value, CameraName, InitialValue, ListSegment[MovingIndex].StoryStart);
            }

            CameraStart = new SceneMotionStart(MovingIndex, InitialPose, new Vector4(StartValue, 0, 0, 0));
            DicCameraStart[CameraName] = CameraStart;
            return CameraStart;
        }

        // The scene after a dialogue moves on from its pages, and from the answer given, only for what those moved; the rest keeps the motion it already had.
        private bool SegmentMovesVector(int SegmentIndex, SceneKeyIndex.VectorTracks Track, string ObjectName)
        {
            if (ListSegment[SegmentIndex].StartsTimeline)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetVectorTrack(Track, ObjectName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Clock != ListSegment[SegmentIndex].Clock; S--)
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
            if (ListSegment[SegmentIndex].StartsTimeline)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetRotationTrack(ObjectName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Clock != ListSegment[SegmentIndex].Clock; S--)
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
            if (ListSegment[SegmentIndex].StartsTimeline)
            {
                return ListSegment[SegmentIndex].KeyIndex.GetCameraValueTrack(Value, CameraName) != null;
            }

            for (int S = SegmentIndex - 1; ListSegment[S].Clock != ListSegment[SegmentIndex].Clock; S--)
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
