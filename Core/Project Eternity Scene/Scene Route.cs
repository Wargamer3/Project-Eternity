using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Builds the scene that plays from the boxes of a scene and the answers of the player. The boxes follow one another. What an answer shows comes right after
    /// its dialogue and pushes the rest of the scene later, or plays in a layer over the scene, which then stays as it is. The scene built plays like any other:
    /// it shows the same stage, pages and answers as the one it comes from, and only the cues it moves are copies.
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
            Dictionary<SceneAnswer, SceneButtonPrompt> DicPromptByAnswer = new Dictionary<SceneAnswer, SceneButtonPrompt>();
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

                foreach (SceneButtonPrompt Prompt in HoldingTimeline.ListButtonPrompt)
                {
                    foreach (SceneAnswer PromptAnswer in Prompt.ListAnswer)
                    {
                        DicHolderByTimeline.Add(PromptAnswer.Timeline, HoldingTimeline);
                        DicAnswerByTimeline.Add(PromptAnswer.Timeline, PromptAnswer);
                        DicPromptByAnswer.Add(PromptAnswer, Prompt);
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
                CinematicScene HoldingTimeline = DicHolderByTimeline[GivenAnswer.Timeline];
                SceneChoice RouteChoice;
                SceneButtonPrompt AskingPrompt;
                if (DicPromptByAnswer.TryGetValue(GivenAnswer, out AskingPrompt))
                {
                    RouteChoice = Route.GetPromptChoice(AskingPrompt.CopyTo(Route.GetRouteFrame(HoldingTimeline, AskingPrompt.Frame), AskingPrompt.Duration));
                }
                else
                {
                    SceneDialogue AskingDialogue = DicDialogueByAnswer[GivenAnswer];
                    RouteChoice = new SceneChoice(AskingDialogue.CopyTo(Route.GetRouteFrame(HoldingTimeline, AskingDialogue.Frame)));
                }

                Route = CreateAnsweredScene(Route, RouteChoice, RouteChoice.Frame, GivenAnswer, GivenAnswer);
            }

            return Route;
        }

        /// <summary>
        /// The scene played through the shown answers of the choices before that frame, and through those it takes by itself. It fills the first list with them;
        /// the second one holds the names of the answers remembered from the scenes played before.
        /// A choice without either goes on with the scene.
        /// </summary>
        public static CinematicScene CreateShownScene(CinematicScene Scene, HashSet<SceneAnswer> SetShownAnswer, SceneAnswer OpenAnswer, int LastFrame,
            List<SceneGivenAnswer> ListGivenAnswer, List<string> ListRememberedAnswer)
        {
            ListGivenAnswer.Clear();
            CinematicScene Route = Scene;
            SceneChoice ShownChoice = Route.GetNextChoice(0);
            while (ShownChoice != null && ShownChoice.Frame < LastFrame)
            {
                SceneAnswer ShownAnswer = GetShownAnswer(ShownChoice, SetShownAnswer, ListGivenAnswer, ListRememberedAnswer);
                if (ShownAnswer != null)
                {
                    ListGivenAnswer.Add(new SceneGivenAnswer(ShownAnswer, ShownChoice.Frame));
                    Route = CreateAnsweredScene(Route, ShownChoice, ShownChoice.Frame, ShownAnswer, OpenAnswer);
                }

                ShownChoice = Route.GetChoiceAfter(ShownChoice);
            }

            return Route;
        }

        /// <summary>
        /// The answer a choice is shown through, even one the player couldn't give there; without one, the answer the scene takes by itself, or null.
        /// </summary>
        private static SceneAnswer GetShownAnswer(SceneChoice ShownChoice, HashSet<SceneAnswer> SetShownAnswer, List<SceneGivenAnswer> ListGivenAnswer,
            List<string> ListRememberedAnswer)
        {
            foreach (SceneAnswer ChoiceAnswer in ShownChoice.ListAnswer)
            {
                if (SetShownAnswer.Contains(ChoiceAnswer))
                {
                    return ChoiceAnswer;
                }
            }

            return ShownChoice.GetAutomaticAnswer(ListGivenAnswer, ListRememberedAnswer);
        }

        /// <summary>
        /// The scene once that answer is chosen. An answer that shows nothing and goes on with the scene leaves it as it is, unless it is the one an editor has open:
        /// that one takes its whole length, to be filled. A game has none open. The boxes of the scene are already joined; those of the answer are joined here.
        /// What earlier answers play over the scene stops when this one takes its place.
        /// </summary>
        /// <param name="ChoiceFrame">Frame the answer is given on: that of the choice, or a sooner one. What the timeline of the scene had between the two isn't played then.</param>
        public static CinematicScene CreateAnsweredScene(CinematicScene Scene, SceneChoice AnsweredChoice, int ChoiceFrame, SceneAnswer Answer, SceneAnswer OpenAnswer)
        {
            int AnswerLength = Answer.GetLength();
            if (Answer == OpenAnswer)
            {
                AnswerLength = Answer.Timeline.GetLength();
            }

            bool SceneContinues = Answer.Destination == SceneAnswer.Destinations.ContinueScene;
            if (AnswerLength == 0 && SceneContinues && ChoiceFrame == AnsweredChoice.Frame)
            {
                return Scene;
            }

            if (Answer.PlaysWithScene())
            {
                return CreateLayeredScene(Scene, AnsweredChoice, ChoiceFrame, Answer, AnswerLength);
            }

            // The frame the scene goes on from, and how much later than in the scene itself.
            int LastLeftFrame = GetLastLeftFrame(Scene, ChoiceFrame, AnsweredChoice.Frame);
            int ResumedFrame = ChoiceFrame + 1 + AnswerLength;
            int FrameOffset = ResumedFrame - (LastLeftFrame + 1);
            CinematicScene AnswerScene = CreateJoinedScene(Answer.Timeline);
            CinematicScene Route = CreateRoute(Scene);
            Route.FrameCount = ResumedFrame;
            if (SceneContinues)
            {
                Route.FrameCount = Scene.FrameCount + FrameOffset;
                Route.NextScene = Scene.NextScene;
            }
            else if (Answer.Destination == SceneAnswer.Destinations.AnotherScene)
            {
                Route.NextScene.ScenePath = Answer.NextScenePath;
            }

            foreach (SceneLayer PlayedLayer in Scene.ListLayer)
            {
                Route.ListLayer.Add(PlayedLayer.CreateStoppedLayer(ChoiceFrame + 1));
            }

            AddPlayedCues(Route, Scene, ChoiceFrame, FrameOffset, ResumedFrame, SceneContinues);
            AddPlayedPrompts(Route, Scene, AnsweredChoice, ChoiceFrame);
            AddMovedCues(Route, AnswerScene, 0, ChoiceFrame + 1);
            if (SceneContinues)
            {
                AddMovedCues(Route, Scene, LastLeftFrame + 1, FrameOffset);
            }

            HoldOpacities(Route, Scene, ChoiceFrame, ChoiceFrame + AnswerLength);
            HoldMaterialUvs(Route, Scene, ChoiceFrame, ChoiceFrame + AnswerLength);
            AddParts(Route, Scene, AnswerScene, ChoiceFrame, LastLeftFrame, AnswerLength, SceneContinues);
            return Route;
        }

        /// <summary>
        /// The scene as it was, with what the answer shows in a layer over it. Nothing of the scene moves, so an answer given sooner than the end of its time leaves nothing out.
        /// </summary>
        private static CinematicScene CreateLayeredScene(CinematicScene Scene, SceneChoice AnsweredChoice, int ChoiceFrame, SceneAnswer Answer, int AnswerLength)
        {
            CinematicScene AnswerScene = CreateJoinedScene(Answer.Timeline);
            CinematicScene Route = CreateRoute(Scene);
            Route.FrameCount = Scene.FrameCount;
            Route.NextScene = Scene.NextScene;
            Route.ListRoutePart.AddRange(Scene.GetRouteParts());
            Route.ListLayer.AddRange(Scene.ListLayer);
            int StartFrame = ChoiceFrame + 1;
            int EndFrame = Math.Min(StartFrame + AnswerLength, Scene.FrameCount);
            Route.ListLayer.Add(new SceneLayer(Answer, AnswerScene, StartFrame, EndFrame, Answer.ReturnFrames));
            Route.ListModelClip.AddRange(Scene.ListModelClip);
            Route.ListAnimation.AddRange(Scene.ListAnimation);
            Route.ListDialogue.AddRange(Scene.ListDialogue);
            foreach (SceneEvent SceneCue in Scene.GetSimpleCues())
            {
                SceneCue.AddToScene(Route);
            }

            foreach (SceneButtonPrompt ScenePrompt in Scene.ListButtonPrompt)
            {
                if (ScenePrompt.ListAnswer == AnsweredChoice.ListAnswer)
                {
                    Route.ListButtonPrompt.Add(ScenePrompt.CopyTo(ScenePrompt.Frame, ChoiceFrame - ScenePrompt.Frame + 1));
                }
                else
                {
                    Route.ListButtonPrompt.Add(ScenePrompt);
                }
            }

            CinematicScene LayerScene = CreateRoute(Scene);
            AddMovedCues(LayerScene, AnswerScene, 0, StartFrame);
            AddLayerStarts(LayerScene, Scene, ChoiceFrame);
            AddLayerCues(Route, LayerScene, EndFrame);
            return Route;
        }

        /// <summary>
        /// Starts the fades and the sliding textures of a layer from where the scene has them.
        /// </summary>
        private static void AddLayerStarts(CinematicScene LayerScene, CinematicScene Scene, int ChoiceFrame)
        {
            HashSet<string> SetFadedObject = new HashSet<string>();
            foreach (SceneOpacity LayerKey in new List<SceneOpacity>(LayerScene.ListOpacity))
            {
                if (SetFadedObject.Add(LayerKey.ObjectName + "\n" + LayerKey.Material))
                {
                    float ShownOpacity;
                    Scene.SampleOpacity(LayerKey.ObjectName, ChoiceFrame, out ShownOpacity, LayerKey.Material, LayerKey.Material);
                    LayerScene.ListOpacity.Add(CreateHeldOpacity(LayerKey, ShownOpacity, ChoiceFrame));
                }
            }

            HashSet<string> SetSlidingMaterial = new HashSet<string>();
            foreach (SceneMaterialUvKey LayerKey in new List<SceneMaterialUvKey>(LayerScene.ListMaterialUv))
            {
                if (SetSlidingMaterial.Add(LayerKey.ModelName + "\n" + LayerKey.Material))
                {
                    Vector2 ShownOffset;
                    Scene.SampleMaterialUv(LayerKey.ModelName, LayerKey.Material, LayerKey.Material, ChoiceFrame, out ShownOffset);
                    LayerScene.ListMaterialUv.Add(CreateHeldMaterialUv(LayerKey, ShownOffset, ChoiceFrame));
                }
            }
        }

        /// <summary>
        /// Adds the cues of the last layer of a route, which end with it.
        /// </summary>
        private static void AddLayerCues(CinematicScene Route, CinematicScene LayerScene, int EndFrame)
        {
            int LayerIndex = Route.ListLayer.Count;
            foreach (SceneModelClip LayerClip in LayerScene.ListModelClip)
            {
                LayerClip.SetLayer(LayerIndex, EndFrame);
                Route.ListModelClip.Add(LayerClip);
            }

            foreach (SceneAnimation LayerAnimation in LayerScene.ListAnimation)
            {
                if (LayerAnimation.StopFrame < 0 || LayerAnimation.StopFrame > EndFrame)
                {
                    LayerAnimation.StopFrame = EndFrame;
                }

                LayerAnimation.SetLayer(LayerIndex, EndFrame);
                Route.ListAnimation.Add(LayerAnimation);
            }

            foreach (SceneDialogue LayerDialogue in LayerScene.ListDialogue)
            {
                LayerDialogue.SetLayer(LayerIndex, EndFrame);
                Route.ListDialogue.Add(LayerDialogue);
            }

            foreach (SceneButtonPrompt LayerPrompt in LayerScene.ListButtonPrompt)
            {
                LayerPrompt.SetLayer(LayerIndex, EndFrame);
                Route.ListButtonPrompt.Add(LayerPrompt);
            }

            foreach (SceneEvent LayerCue in LayerScene.GetSimpleCues())
            {
                LayerCue.SetLayer(LayerIndex, EndFrame);
                LayerCue.AddToScene(Route);
            }
        }

        /// <summary>
        /// The last frame of the scene before it goes on after an answer given sooner than the end of its time. The timeline that follows is played from its start.
        /// </summary>
        private static int GetLastLeftFrame(CinematicScene Scene, int ChoiceFrame, int EndFrame)
        {
            foreach (SceneRoutePart ScenePart in Scene.GetRouteParts())
            {
                if (ScenePart.Frame > ChoiceFrame)
                {
                    return Math.Min(EndFrame, ScenePart.Frame - 1);
                }
            }

            return EndFrame;
        }

        /// <summary>
        /// Adds the cues the scene already played when the player answers. One that is still playing ends later, or never when the answer leaves the scene.
        /// </summary>
        private static void AddPlayedCues(CinematicScene Route, CinematicScene Scene, int ChoiceFrame, int FrameOffset, int ResumedFrame, bool SceneContinues)
        {
            foreach (SceneModelClip PlayedClip in Scene.ListModelClip)
            {
                if (PlayedClip.Frame > ChoiceFrame)
                {
                    continue;
                }

                SceneModelClip KeptClip = PlayedClip;
                if (PlayedClip.LayerIndex > 0)
                {
                    KeptClip = PlayedClip.CopyTo(PlayedClip.Frame, PlayedClip.EndFrame);
                    KeptClip.SetLayer(PlayedClip.LayerIndex, Math.Min(PlayedClip.LayerEnd, ChoiceFrame + 1));
                }
                else if (PlayedClip.EndFrame > ChoiceFrame)
                {
                    KeptClip = PlayedClip.CopyTo(PlayedClip.Frame, GetEndFrame(PlayedClip.EndFrame, FrameOffset, ResumedFrame, SceneContinues));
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
                if (PlayedAnimation.LayerIndex > 0)
                {
                    KeptAnimation = PlayedAnimation.CopyTo(PlayedAnimation.Frame, Math.Min(PlayedAnimation.StopFrame, ChoiceFrame + 1));
                    KeptAnimation.SetLayer(PlayedAnimation.LayerIndex, Math.Min(PlayedAnimation.LayerEnd, ChoiceFrame + 1));
                }
                else if (PlayedAnimation.StopFrame > ChoiceFrame)
                {
                    KeptAnimation = PlayedAnimation.CopyTo(PlayedAnimation.Frame, GetEndFrame(PlayedAnimation.StopFrame, FrameOffset, ResumedFrame, SceneContinues));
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
                if (PlayedCue.Frame > ChoiceFrame)
                {
                    continue;
                }

                SceneEvent KeptCue = PlayedCue;
                if (PlayedCue.LayerIndex > 0)
                {
                    KeptCue = CopyCue(PlayedCue, PlayedCue.Frame);
                    KeptCue.SetLayer(PlayedCue.LayerIndex, Math.Min(PlayedCue.LayerEnd, ChoiceFrame + 1));
                }

                KeptCue.AddToScene(Route);
            }
        }

        private static SceneEvent CopyCue(SceneEvent WrittenCue, int Frame)
        {
            using MemoryStream CueStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(CueStream);
            using BinaryReader BR = new BinaryReader(CueStream);
            WrittenCue.Save(BW);
            CueStream.Position = 0;
            SceneEvent CopiedCue = WrittenCue.Copy();
            CopiedCue.Frame = Frame;
            CopiedCue.Load(BR);
            return CopiedCue;
        }

        // What would have ended in the part of the scene left out ends when the scene goes on.
        private static int GetEndFrame(int EndFrame, int FrameOffset, int ResumedFrame, bool SceneContinues)
        {
            if (SceneContinues)
            {
                return Math.Max(EndFrame + FrameOffset, ResumedFrame);
            }

            return -1;
        }

        /// <summary>
        /// Adds the buttons asked for until the player answers. The one that gives the answer ends with it; another one the answer interrupts isn't asked for anymore.
        /// </summary>
        private static void AddPlayedPrompts(CinematicScene Route, CinematicScene Scene, SceneChoice AnsweredChoice, int ChoiceFrame)
        {
            foreach (SceneButtonPrompt PlayedPrompt in Scene.ListButtonPrompt)
            {
                if (PlayedPrompt.Frame > ChoiceFrame)
                {
                    continue;
                }

                if (PlayedPrompt.ListAnswer == AnsweredChoice.ListAnswer)
                {
                    Route.ListButtonPrompt.Add(PlayedPrompt.CopyTo(PlayedPrompt.Frame, ChoiceFrame - PlayedPrompt.Frame + 1));
                }
                else if (Scene.GetPromptChoice(PlayedPrompt).Frame < ChoiceFrame)
                {
                    Route.ListButtonPrompt.Add(PlayedPrompt);
                }
            }
        }

        /// <summary>
        /// Adds copies of the cues a timeline has from that frame on, some frames later. Those of a layer stop with it.
        /// </summary>
        public static void AddMovedCues(CinematicScene Route, CinematicScene Timeline, int FirstFrame, int FrameOffset)
        {
            foreach (SceneModelClip TimelineClip in Timeline.ListModelClip)
            {
                if (TimelineClip.Frame >= FirstFrame && TimelineClip.LayerIndex == 0)
                {
                    Route.ListModelClip.Add(TimelineClip.CopyTo(TimelineClip.Frame + FrameOffset, MoveEndFrame(TimelineClip.EndFrame, FrameOffset)));
                }
            }

            foreach (SceneAnimation TimelineAnimation in Timeline.ListAnimation)
            {
                if (TimelineAnimation.Frame >= FirstFrame && TimelineAnimation.LayerIndex == 0)
                {
                    Route.ListAnimation.Add(TimelineAnimation.CopyTo(TimelineAnimation.Frame + FrameOffset, MoveEndFrame(TimelineAnimation.StopFrame, FrameOffset)));
                }
            }

            foreach (SceneDialogue TimelineDialogue in Timeline.ListDialogue)
            {
                if (TimelineDialogue.Frame >= FirstFrame && TimelineDialogue.LayerIndex == 0)
                {
                    Route.ListDialogue.Add(TimelineDialogue.CopyTo(TimelineDialogue.Frame + FrameOffset));
                }
            }

            foreach (SceneButtonPrompt TimelinePrompt in Timeline.ListButtonPrompt)
            {
                if (TimelinePrompt.Frame >= FirstFrame && TimelinePrompt.LayerIndex == 0)
                {
                    Route.ListButtonPrompt.Add(TimelinePrompt.CopyTo(TimelinePrompt.Frame + FrameOffset, TimelinePrompt.Duration));
                }
            }

            foreach (SceneEvent TimelineCue in Timeline.GetSimpleCues())
            {
                if (TimelineCue.Frame >= FirstFrame && TimelineCue.LayerIndex == 0)
                {
                    CopyCue(TimelineCue, TimelineCue.Frame + FrameOffset).AddToScene(Route);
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
                if (LaterKey.Frame <= ChoiceFrame || LaterKey.LayerIndex > 0 || !SetHeldObject.Add(LaterKey.ObjectName + "\n" + LaterKey.Material))
                {
                    continue;
                }

                bool HasPlayedKey = false;
                bool SceneMovesOn = false;
                SceneOpacity LastAnswerKey = null;
                foreach (SceneOpacity ObjectKey in ListRouteKey)
                {
                    if (ObjectKey.LayerIndex > 0 || ObjectKey.ObjectName != LaterKey.ObjectName || ObjectKey.Material != LaterKey.Material)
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
                    float FirstOpacity;
                    Scene.SampleLayerOpacity(0, LaterKey.ObjectName, 0, out FirstOpacity, LaterKey.Material, LaterKey.Material);
                    Route.ListOpacity.Add(CreateHeldOpacity(LaterKey, FirstOpacity, 0));
                }

                float LeftOpacity;
                Scene.SampleLayerOpacity(0, LaterKey.ObjectName, ChoiceFrame, out LeftOpacity, LaterKey.Material, LaterKey.Material);
                SceneOpacity HeldKey = CreateHeldOpacity(LaterKey, LeftOpacity, ChoiceFrame);
                Route.ListOpacity.Add(HeldKey);
                if (SceneMovesOn)
                {
                    SceneOpacity ResumedKey = CreateHeldOpacity(LaterKey, LeftOpacity, LastAnswerFrame);
                    if (LastAnswerKey != null)
                    {
                        ResumedKey.Percent = LastAnswerKey.Percent;
                    }

                    Route.ListOpacity.Add(ResumedKey);
                }
            }
        }

        private static SceneOpacity CreateHeldOpacity(SceneOpacity ObjectKey, float Opacity, int Frame)
        {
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
                if (LaterKey.Frame <= ChoiceFrame || LaterKey.LayerIndex > 0 || !SetHeldMaterial.Add(LaterKey.ModelName + "\n" + LaterKey.Material))
                {
                    continue;
                }

                bool HasPlayedKey = false;
                bool SceneMovesOn = false;
                SceneMaterialUvKey LastAnswerKey = null;
                foreach (SceneMaterialUvKey MaterialKey in ListRouteKey)
                {
                    if (MaterialKey.LayerIndex > 0 || MaterialKey.ModelName != LaterKey.ModelName || MaterialKey.Material != LaterKey.Material)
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
                    Vector2 FirstOffset;
                    Scene.SampleLayerMaterialUv(0, LaterKey.ModelName, LaterKey.Material, LaterKey.Material, 0, out FirstOffset);
                    Route.ListMaterialUv.Add(CreateHeldMaterialUv(LaterKey, FirstOffset, 0));
                }

                Vector2 LeftOffset;
                Scene.SampleLayerMaterialUv(0, LaterKey.ModelName, LaterKey.Material, LaterKey.Material, ChoiceFrame, out LeftOffset);
                Route.ListMaterialUv.Add(CreateHeldMaterialUv(LaterKey, LeftOffset, ChoiceFrame));
                if (SceneMovesOn)
                {
                    SceneMaterialUvKey ResumedKey = CreateHeldMaterialUv(LaterKey, LeftOffset, LastAnswerFrame);
                    if (LastAnswerKey != null)
                    {
                        ResumedKey.UOffset = LastAnswerKey.UOffset;
                        ResumedKey.VOffset = LastAnswerKey.VOffset;
                    }

                    Route.ListMaterialUv.Add(ResumedKey);
                }
            }
        }

        private static SceneMaterialUvKey CreateHeldMaterialUv(SceneMaterialUvKey MaterialKey, Vector2 Offset, int Frame)
        {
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
        /// <param name="LastLeftFrame">The last frame of the scene before it goes on: the one the answer is given on, or a later one when a part of the scene is left out.</param>
        private static void AddParts(CinematicScene Route, CinematicScene Scene, CinematicScene AnswerScene, int ChoiceFrame, int LastLeftFrame, int AnswerLength, bool SceneContinues)
        {
            int ResumedFrame = ChoiceFrame + 1 + AnswerLength;
            List<SceneRoutePart> ListLaterPart = new List<SceneRoutePart>();
            SceneRoutePart LeftPart = null;
            foreach (SceneRoutePart ScenePart in Scene.GetRouteParts())
            {
                if (ScenePart.Frame <= ChoiceFrame)
                {
                    Route.ListRoutePart.Add(ScenePart);
                }

                if (ScenePart.Frame <= LastLeftFrame)
                {
                    LeftPart = ScenePart;
                }
                else
                {
                    int PartFrame = ScenePart.Frame + ResumedFrame - (LastLeftFrame + 1);
                    ListLaterPart.Add(new SceneRoutePart(ScenePart.Timeline, ScenePart.TimelineFrame, ScenePart.StartFrame, PartFrame));
                }
            }

            if (AnswerLength > 0)
            {
                foreach (SceneRoutePart AnswerPart in AnswerScene.GetRouteParts())
                {
                    Route.ListRoutePart.Add(new SceneRoutePart(AnswerPart.Timeline, AnswerPart.TimelineFrame, AnswerPart.StartFrame, ChoiceFrame + 1 + AnswerPart.Frame));
                }
            }

            bool AskedOnLastFrame = ResumedFrame >= Route.FrameCount || (ListLaterPart.Count > 0 && ListLaterPart[0].Frame == ResumedFrame);
            if (SceneContinues && !AskedOnLastFrame)
            {
                int LeftTimelineFrame = LeftPart.GetTimelineFrame(LastLeftFrame);
                Route.ListRoutePart.Add(new SceneRoutePart(LeftPart.Timeline, LeftTimelineFrame + 1, LeftTimelineFrame, ResumedFrame));
            }

            if (SceneContinues)
            {
                Route.ListRoutePart.AddRange(ListLaterPart);
            }
        }
    }
}
