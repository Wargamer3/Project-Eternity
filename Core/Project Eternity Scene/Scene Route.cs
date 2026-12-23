using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Builds the scene that plays from the boxes of a scene and the answers of the player. The boxes follow one another. What an answer shows comes right after
    /// its dialogue and pushes the rest of the scene later. The scene built plays like any other: it shows the same stage, pages and answers as the one it comes from,
    /// and only the cues it moves are copies.
    /// </summary>
    public static class SceneRoute
    {
        /// <summary>
        /// The scene with its boxes one after the other, or the scene itself when it is written on a single timeline.
        /// A cue that ends after its box goes on in the next ones.
        /// </summary>
        public static CinematicScene CreateJoinedScene(CinematicScene Scene)
        {
            if (Scene.ListBox.Count == 0)
            {
                return Scene;
            }

            CinematicScene Route = CreateRoute(Scene);
            Route.NextScene = Scene.NextScene;
            Route.FrameCount = 0;
            int StartFrame = 0;
            foreach (SceneBox PlayedBox in Scene.ListBox)
            {
                AddMovedCues(Route, PlayedBox.Timeline, 0, Route.FrameCount);
                Route.ListRoutePart.Add(new SceneRoutePart(PlayedBox.Timeline, 0, StartFrame, Route.FrameCount));
                Route.FrameCount += PlayedBox.Timeline.FrameCount;
                // The next box moves on from the last frame of this one.
                StartFrame = -1;
            }

            return Route;
        }

        /// <summary>
        /// A scene on the same stage, to be filled.
        /// </summary>
        public static CinematicScene CreateRoute(CinematicScene Scene)
        {
            CinematicScene Route = new CinematicScene();
            Route.Fog = Scene.Fog;
            Route.ListModel.AddRange(Scene.ListModel);
            Route.ListWorldModel.AddRange(Scene.ListWorldModel);
            Route.ListMouthTexture.AddRange(Scene.ListMouthTexture);
            return Route;
        }

        /// <summary>
        /// The scene played through the answers that lead to one of its timelines, and no other. Its boxes are joined.
        /// </summary>
        public static CinematicScene CreateRouteTo(CinematicScene Scene, CinematicScene Timeline)
        {
            Dictionary<CinematicScene, CinematicScene> DicHolderByTimeline = new Dictionary<CinematicScene, CinematicScene>();
            Dictionary<CinematicScene, SceneAnswer> DicAnswerByTimeline = new Dictionary<CinematicScene, SceneAnswer>();
            Dictionary<SceneAnswer, SceneDialogue> DicDialogueByAnswer = new Dictionary<SceneAnswer, SceneDialogue>();
            foreach (CinematicScene HoldingTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneBox HeldBox in HoldingTimeline.ListBox)
                {
                    DicHolderByTimeline.Add(HeldBox.Timeline, HoldingTimeline);
                }

                foreach (SceneDialogue AskingDialogue in HoldingTimeline.ListDialogue)
                {
                    foreach (SceneAnswer DialogueAnswer in AskingDialogue.ListAnswer)
                    {
                        DicHolderByTimeline.Add(DialogueAnswer.Timeline, HoldingTimeline);
                        DicAnswerByTimeline.Add(DialogueAnswer.Timeline, DialogueAnswer);
                        DicDialogueByAnswer.Add(DialogueAnswer, AskingDialogue);
                    }
                }
            }

            List<SceneAnswer> ListAnswer = new List<SceneAnswer>();
            CinematicScene ReachedTimeline = Timeline;
            while (ReachedTimeline != Scene)
            {
                SceneAnswer ReachedAnswer;
                if (DicAnswerByTimeline.TryGetValue(ReachedTimeline, out ReachedAnswer))
                {
                    ListAnswer.Insert(0, ReachedAnswer);
                }

                ReachedTimeline = DicHolderByTimeline[ReachedTimeline];
            }

            CinematicScene Route = CreateJoinedScene(Scene);
            foreach (SceneAnswer GivenAnswer in ListAnswer)
            {
                SceneDialogue AskingDialogue = DicDialogueByAnswer[GivenAnswer];
                int ChoiceFrame = Route.GetRouteFrame(DicHolderByTimeline[GivenAnswer.Timeline], AskingDialogue.Frame);
                Route = CreateAnsweredScene(Route, AskingDialogue.CopyTo(ChoiceFrame), GivenAnswer, GivenAnswer);
            }

            return Route;
        }

        /// <summary>
        /// The scene played through the shown answers of the dialogues before that frame, and through those it takes by itself. It fills the first list with them;
        /// the second one holds the names of the answers remembered from the scenes played before.
        /// A dialogue without either goes on with the scene.
        /// </summary>
        public static CinematicScene CreateShownScene(CinematicScene Scene, HashSet<SceneAnswer> SetShownAnswer, SceneAnswer OpenAnswer, int LastFrame,
            List<SceneGivenAnswer> ListGivenAnswer, List<string> ListRememberedAnswer)
        {
            ListGivenAnswer.Clear();
            CinematicScene Route = Scene;
            SceneDialogue AskingDialogue = Route.GetNextChoice(0);
            while (AskingDialogue != null && AskingDialogue.Frame < LastFrame)
            {
                SceneAnswer ShownAnswer = GetShownAnswer(AskingDialogue, SetShownAnswer, ListGivenAnswer, ListRememberedAnswer);
                if (ShownAnswer != null)
                {
                    ListGivenAnswer.Add(new SceneGivenAnswer(ShownAnswer, AskingDialogue.Frame));
                    Route = CreateAnsweredScene(Route, AskingDialogue, ShownAnswer, OpenAnswer);
                }

                AskingDialogue = Route.GetNextChoice(AskingDialogue.Frame + 1);
            }

            return Route;
        }

        /// <summary>
        /// The answer a dialogue is shown through, even one the player couldn't give there; without one, the answer the scene takes by itself, or null.
        /// </summary>
        private static SceneAnswer GetShownAnswer(SceneDialogue AskingDialogue, HashSet<SceneAnswer> SetShownAnswer, List<SceneGivenAnswer> ListGivenAnswer,
            List<string> ListRememberedAnswer)
        {
            foreach (SceneAnswer DialogueAnswer in AskingDialogue.ListAnswer)
            {
                if (SetShownAnswer.Contains(DialogueAnswer))
                {
                    return DialogueAnswer;
                }
            }

            List<SceneAnswer> ListOfferedAnswer = AskingDialogue.GetOfferedAnswers(ListGivenAnswer, ListRememberedAnswer);
            if (ListOfferedAnswer.Count > 0 && ListOfferedAnswer[0].Automatic)
            {
                return ListOfferedAnswer[0];
            }

            return null;
        }

        /// <summary>
        /// The scene once that answer is chosen. An answer that shows nothing and goes on with the scene leaves it as it is, unless it is the one an editor has open:
        /// that one takes its whole length, to be filled. A game has none open. The boxes of the scene are already joined; those of the answer are joined here.
        /// </summary>
        public static CinematicScene CreateAnsweredScene(CinematicScene Scene, SceneDialogue AskingDialogue, SceneAnswer Answer, SceneAnswer OpenAnswer)
        {
            int AnswerLength = Answer.GetLength();
            if (Answer == OpenAnswer)
            {
                AnswerLength = Answer.Timeline.GetLength();
            }

            bool SceneContinues = Answer.Destination == SceneAnswer.Destinations.ContinueScene;
            if (AnswerLength == 0 && SceneContinues)
            {
                return Scene;
            }

            int ChoiceFrame = AskingDialogue.Frame;
            CinematicScene AnswerScene = CreateJoinedScene(Answer.Timeline);
            CinematicScene Route = CreateRoute(Scene);
            Route.FrameCount = ChoiceFrame + 1 + AnswerLength;
            if (SceneContinues)
            {
                Route.FrameCount = Scene.FrameCount + AnswerLength;
                Route.NextScene = Scene.NextScene;
            }
            else if (Answer.Destination == SceneAnswer.Destinations.AnotherScene)
            {
                Route.NextScene.ScenePath = Answer.NextScenePath;
            }

            AddPlayedCues(Route, Scene, ChoiceFrame, AnswerLength, SceneContinues);
            AddMovedCues(Route, AnswerScene, 0, ChoiceFrame + 1);
            if (SceneContinues)
            {
                AddMovedCues(Route, Scene, ChoiceFrame + 1, AnswerLength);
            }

            HoldOpacities(Route, Scene, ChoiceFrame, ChoiceFrame + AnswerLength);
            HoldMaterialUvs(Route, Scene, ChoiceFrame, ChoiceFrame + AnswerLength);
            AddParts(Route, Scene, AnswerScene, ChoiceFrame, AnswerLength, SceneContinues);
            return Route;
        }

        /// <summary>
        /// Adds the cues the scene already played when the player answers. One that is still playing ends later, or never when the answer leaves the scene.
        /// </summary>
        private static void AddPlayedCues(CinematicScene Route, CinematicScene Scene, int ChoiceFrame, int AnswerLength, bool SceneContinues)
        {
            foreach (SceneModelClip PlayedClip in Scene.ListModelClip)
            {
                if (PlayedClip.Frame > ChoiceFrame)
                {
                    continue;
                }

                SceneModelClip KeptClip = PlayedClip;
                if (PlayedClip.EndFrame > ChoiceFrame)
                {
                    KeptClip = PlayedClip.CopyTo(PlayedClip.Frame, GetEndFrame(PlayedClip.EndFrame, AnswerLength, SceneContinues));
                }

                Route.ListModelClip.Add(KeptClip);
            }

            foreach (SceneAnimation PlayedAnimation in Scene.ListAnimation)
            {
                if (PlayedAnimation.Frame > ChoiceFrame)
                {
                    continue;
                }

                SceneAnimation KeptAnimation = PlayedAnimation;
                if (PlayedAnimation.StopFrame > ChoiceFrame)
                {
                    KeptAnimation = PlayedAnimation.CopyTo(PlayedAnimation.Frame, GetEndFrame(PlayedAnimation.StopFrame, AnswerLength, SceneContinues));
                }

                Route.ListAnimation.Add(KeptAnimation);
            }

            foreach (SceneDialogue PlayedDialogue in Scene.ListDialogue)
            {
                if (PlayedDialogue.Frame <= ChoiceFrame)
                {
                    Route.ListDialogue.Add(PlayedDialogue);
                }
            }

            foreach (SceneEvent PlayedCue in Scene.GetSimpleCues())
            {
                if (PlayedCue.Frame <= ChoiceFrame)
                {
                    PlayedCue.AddToScene(Route);
                }
            }
        }

        private static int GetEndFrame(int EndFrame, int AnswerLength, bool SceneContinues)
        {
            if (SceneContinues)
            {
                return EndFrame + AnswerLength;
            }

            return -1;
        }

        /// <summary>
        /// Adds copies of the cues a timeline has from that frame on, some frames later.
        /// </summary>
        public static void AddMovedCues(CinematicScene Route, CinematicScene Timeline, int FirstFrame, int FrameOffset)
        {
            foreach (SceneModelClip TimelineClip in Timeline.ListModelClip)
            {
                if (TimelineClip.Frame >= FirstFrame)
                {
                    Route.ListModelClip.Add(TimelineClip.CopyTo(TimelineClip.Frame + FrameOffset, MoveEndFrame(TimelineClip.EndFrame, FrameOffset)));
                }
            }

            foreach (SceneAnimation TimelineAnimation in Timeline.ListAnimation)
            {
                if (TimelineAnimation.Frame >= FirstFrame)
                {
                    Route.ListAnimation.Add(TimelineAnimation.CopyTo(TimelineAnimation.Frame + FrameOffset, MoveEndFrame(TimelineAnimation.StopFrame, FrameOffset)));
                }
            }

            foreach (SceneDialogue TimelineDialogue in Timeline.ListDialogue)
            {
                if (TimelineDialogue.Frame >= FirstFrame)
                {
                    Route.ListDialogue.Add(TimelineDialogue.CopyTo(TimelineDialogue.Frame + FrameOffset));
                }
            }

            using MemoryStream CueStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(CueStream);
            using BinaryReader BR = new BinaryReader(CueStream);
            foreach (SceneEvent TimelineCue in Timeline.GetSimpleCues())
            {
                if (TimelineCue.Frame >= FirstFrame)
                {
                    CueStream.Position = 0;
                    TimelineCue.Save(BW);
                    CueStream.Position = 0;
                    SceneEvent MovedCue = TimelineCue.Copy();
                    MovedCue.Frame = TimelineCue.Frame + FrameOffset;
                    MovedCue.Load(BR);
                    MovedCue.AddToScene(Route);
                }
            }
        }

        private static int MoveEndFrame(int EndFrame, int FrameOffset)
        {
            if (EndFrame < 0)
            {
                return EndFrame;
            }

            return EndFrame + FrameOffset;
        }

        /// <summary>
        /// Keeps a fade between two opacity keys of the scene where it is while the answer plays, and starts the answer's own fades from there.
        /// </summary>
        private static void HoldOpacities(CinematicScene Route, CinematicScene Scene, int ChoiceFrame, int LastAnswerFrame)
        {
            List<SceneOpacity> ListRouteKey = new List<SceneOpacity>(Route.ListOpacity);
            HashSet<string> SetHeldObject = new HashSet<string>();
            foreach (SceneOpacity LaterKey in ListRouteKey)
            {
                if (LaterKey.Frame <= ChoiceFrame || !SetHeldObject.Add(LaterKey.ObjectName + "\n" + LaterKey.Material))
                {
                    continue;
                }

                bool HasPlayedKey = false;
                bool SceneMovesOn = false;
                SceneOpacity LastAnswerKey = null;
                foreach (SceneOpacity ObjectKey in ListRouteKey)
                {
                    if (ObjectKey.ObjectName != LaterKey.ObjectName || ObjectKey.Material != LaterKey.Material)
                    {
                        continue;
                    }

                    if (ObjectKey.Frame <= ChoiceFrame)
                    {
                        HasPlayedKey = true;
                    }
                    else if (ObjectKey.Frame > LastAnswerFrame)
                    {
                        SceneMovesOn = true;
                    }
                    else if (LastAnswerKey == null || ObjectKey.Frame >= LastAnswerKey.Frame)
                    {
                        LastAnswerKey = ObjectKey;
                    }
                }

                if (!HasPlayedKey && ChoiceFrame > 0)
                {
                    // Frames before the first key follow the line of the first two: the answer must not change them.
                    Route.ListOpacity.Add(CreateHeldOpacity(Scene, LaterKey, 0, 0));
                }

                SceneOpacity HeldKey = CreateHeldOpacity(Scene, LaterKey, ChoiceFrame, ChoiceFrame);
                Route.ListOpacity.Add(HeldKey);
                if (SceneMovesOn)
                {
                    SceneOpacity ResumedKey = CreateHeldOpacity(Scene, LaterKey, ChoiceFrame, LastAnswerFrame);
                    if (LastAnswerKey != null)
                    {
                        ResumedKey.Percent = LastAnswerKey.Percent;
                    }

                    Route.ListOpacity.Add(ResumedKey);
                }
            }
        }

        private static SceneOpacity CreateHeldOpacity(CinematicScene Scene, SceneOpacity ObjectKey, int SampledFrame, int Frame)
        {
            float Opacity;
            Scene.SampleOpacity(ObjectKey.ObjectName, SampledFrame, out Opacity, ObjectKey.Material, ObjectKey.Material);
            SceneOpacity HeldKey = new SceneOpacity();
            HeldKey.Frame = Frame;
            HeldKey.ObjectName = ObjectKey.ObjectName;
            HeldKey.Material = ObjectKey.Material;
            HeldKey.Percent = Convert.ToInt32(Opacity * 100);
            return HeldKey;
        }

        /// <summary>
        /// Keeps the sliding textures of the scene where they are while the answer plays, and starts the answer's own from there.
        /// </summary>
        private static void HoldMaterialUvs(CinematicScene Route, CinematicScene Scene, int ChoiceFrame, int LastAnswerFrame)
        {
            List<SceneMaterialUvKey> ListRouteKey = new List<SceneMaterialUvKey>(Route.ListMaterialUv);
            HashSet<string> SetHeldMaterial = new HashSet<string>();
            foreach (SceneMaterialUvKey LaterKey in ListRouteKey)
            {
                if (LaterKey.Frame <= ChoiceFrame || !SetHeldMaterial.Add(LaterKey.ModelName + "\n" + LaterKey.Material))
                {
                    continue;
                }

                bool HasPlayedKey = false;
                bool SceneMovesOn = false;
                SceneMaterialUvKey LastAnswerKey = null;
                foreach (SceneMaterialUvKey MaterialKey in ListRouteKey)
                {
                    if (MaterialKey.ModelName != LaterKey.ModelName || MaterialKey.Material != LaterKey.Material)
                    {
                        continue;
                    }

                    if (MaterialKey.Frame <= ChoiceFrame)
                    {
                        HasPlayedKey = true;
                    }
                    else if (MaterialKey.Frame > LastAnswerFrame)
                    {
                        SceneMovesOn = true;
                    }
                    else if (LastAnswerKey == null || MaterialKey.Frame >= LastAnswerKey.Frame)
                    {
                        LastAnswerKey = MaterialKey;
                    }
                }

                if (!HasPlayedKey && ChoiceFrame > 0)
                {
                    Route.ListMaterialUv.Add(CreateHeldMaterialUv(Scene, LaterKey, 0, 0));
                }

                Route.ListMaterialUv.Add(CreateHeldMaterialUv(Scene, LaterKey, ChoiceFrame, ChoiceFrame));
                if (SceneMovesOn)
                {
                    SceneMaterialUvKey ResumedKey = CreateHeldMaterialUv(Scene, LaterKey, ChoiceFrame, LastAnswerFrame);
                    if (LastAnswerKey != null)
                    {
                        ResumedKey.UOffset = LastAnswerKey.UOffset;
                        ResumedKey.VOffset = LastAnswerKey.VOffset;
                    }

                    Route.ListMaterialUv.Add(ResumedKey);
                }
            }
        }

        private static SceneMaterialUvKey CreateHeldMaterialUv(CinematicScene Scene, SceneMaterialUvKey MaterialKey, int SampledFrame, int Frame)
        {
            Vector2 Offset;
            Scene.SampleMaterialUv(MaterialKey.ModelName, MaterialKey.Material, MaterialKey.Material, SampledFrame, out Offset);
            SceneMaterialUvKey HeldKey = new SceneMaterialUvKey();
            HeldKey.Frame = Frame;
            HeldKey.ModelName = MaterialKey.ModelName;
            HeldKey.Material = MaterialKey.Material;
            HeldKey.UOffset = Offset.X;
            HeldKey.VOffset = Offset.Y;
            return HeldKey;
        }

        /// <summary>
        /// Tells which timeline each frame of the answered scene follows.
        /// </summary>
        private static void AddParts(CinematicScene Route, CinematicScene Scene, CinematicScene AnswerScene, int ChoiceFrame, int AnswerLength, bool SceneContinues)
        {
            List<SceneRoutePart> ListLaterPart = new List<SceneRoutePart>();
            SceneRoutePart AskingPart = null;
            foreach (SceneRoutePart ScenePart in Scene.GetRouteParts())
            {
                if (ScenePart.Frame <= ChoiceFrame)
                {
                    AskingPart = ScenePart;
                    Route.ListRoutePart.Add(ScenePart);
                }
                else
                {
                    ListLaterPart.Add(new SceneRoutePart(ScenePart.Timeline, ScenePart.TimelineFrame, ScenePart.StartFrame, ScenePart.Frame + AnswerLength));
                }
            }

            if (AnswerLength > 0)
            {
                foreach (SceneRoutePart AnswerPart in AnswerScene.GetRouteParts())
                {
                    Route.ListRoutePart.Add(new SceneRoutePart(AnswerPart.Timeline, AnswerPart.TimelineFrame, AnswerPart.StartFrame, ChoiceFrame + 1 + AnswerPart.Frame));
                }
            }

            int ResumedFrame = ChoiceFrame + 1 + AnswerLength;
            bool AskedOnLastFrame = ResumedFrame >= Route.FrameCount || (ListLaterPart.Count > 0 && ListLaterPart[0].Frame == ResumedFrame);
            if (SceneContinues && !AskedOnLastFrame)
            {
                int DialogueFrame = AskingPart.GetTimelineFrame(ChoiceFrame);
                Route.ListRoutePart.Add(new SceneRoutePart(AskingPart.Timeline, DialogueFrame + 1, DialogueFrame, ResumedFrame));
            }

            if (SceneContinues)
            {
                Route.ListRoutePart.AddRange(ListLaterPart);
            }
        }
    }
}
