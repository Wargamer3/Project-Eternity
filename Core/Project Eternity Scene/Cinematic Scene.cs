using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    public sealed class CinematicScene
    {
        public const float DefaultFieldOfView = 45;
        public static readonly Vector3 DefaultCameraPosition = new Vector3(0, 2, 6);
        public static readonly Vector3 DefaultCameraTarget = Vector3.Up;

        public int FrameCount = 300;
        public SceneNextScene NextScene;
        public SceneFog Fog;
        public readonly List<SceneAudio> ListAudio;
        public readonly List<SceneModel> ListModel;
        public readonly List<SceneWorldModel> ListWorldModel;
        public readonly List<SceneCameraCut> ListCameraCut;
        public readonly List<SceneVectorKey> ListCameraPosition;
        public readonly List<SceneVectorKey> ListCameraTarget;
        public readonly List<SceneCameraLens> ListCameraLens;
        public readonly List<SceneCameraRoll> ListCameraRoll;
        public readonly List<SceneCameraFollow> ListCameraFollow;
        public readonly List<SceneCameraFocus> ListCameraFocus;
        public readonly List<SceneVectorKey> ListPosition;
        public readonly List<SceneVectorKey> ListScale;
        public readonly List<SceneModelClip> ListModelClip;
        public readonly List<SceneGesture> ListGesture;
        public readonly List<SceneRotation> ListRotation;
        public readonly List<SceneAnimation> ListAnimation;
        public readonly List<SceneTexture> ListTexture;
        public readonly List<SceneMouthTexture> ListMouthTexture;
        public readonly List<SceneMouthKey> ListMouthKey;
        public readonly List<SceneMaterialUvKey> ListMaterialUv;
        public readonly List<SceneOverlay> ListOverlay;
        public readonly List<SceneVideo> ListVideo;
        public readonly List<SceneOpacity> ListOpacity;
        public readonly List<SceneLight> ListLight;
        public readonly List<ScenePointLight> ListPointLight;
        public readonly List<SceneObjectFog> ListObjectFog;
        public readonly List<SceneShadow> ListShadow;
        public readonly List<SceneTransparency> ListTransparency;
        public readonly List<SceneFade> ListFade;
        public readonly List<SceneColorGrade> ListColorGrade;
        public readonly List<SceneFilmLook> ListFilmLook;
        public readonly List<SceneAttachment> ListAttachment;
        public readonly List<SceneFace> ListFace;
        public readonly List<SceneSpeech> ListSpeech;
        public readonly List<SceneShake> ListShake;
        public readonly List<SceneLightingTransition> ListLightingTransition;
        public readonly List<SceneSignalWait> ListSignalWait;
        public readonly List<SceneDialogue> ListDialogue;
        public readonly List<SceneButtonPrompt> ListButtonPrompt;
        public readonly List<SceneEvent> ListCustomEvent;
        // The boxes the scene is made of, in the order they play; empty for a scene written on a single timeline. With boxes, everything but the stage is in them.
        public readonly List<SceneBox> ListBox;
        // The timelines a scene built from its boxes and the player's answers follows, in order; empty for a scene as written.
        public readonly List<SceneRoutePart> ListRoutePart;
        // What the player's answers play while the scene goes on, the last one over the others; empty for a scene as written.
        public readonly List<SceneLayer> ListLayer;
        // Settings read before the scene is complete, until GiveKeySettings.
        private readonly List<SceneKeySetting> ListReadKeySetting;

        public CinematicScene()
        {
            NextScene = new SceneNextScene();
            ListModel = new List<SceneModel>();
            ListWorldModel = new List<SceneWorldModel>();
            ListCameraCut = new List<SceneCameraCut>();
            ListCameraPosition = new List<SceneVectorKey>();
            ListCameraTarget = new List<SceneVectorKey>();
            ListCameraLens = new List<SceneCameraLens>();
            ListCameraRoll = new List<SceneCameraRoll>();
            ListCameraFollow = new List<SceneCameraFollow>();
            ListCameraFocus = new List<SceneCameraFocus>();
            ListPosition = new List<SceneVectorKey>();
            ListScale = new List<SceneVectorKey>();
            ListModelClip = new List<SceneModelClip>();
            ListGesture = new List<SceneGesture>();
            ListRotation = new List<SceneRotation>();
            ListAnimation = new List<SceneAnimation>();
            ListTexture = new List<SceneTexture>();
            ListMouthTexture = new List<SceneMouthTexture>();
            ListMouthKey = new List<SceneMouthKey>();
            ListMaterialUv = new List<SceneMaterialUvKey>();
            ListOverlay = new List<SceneOverlay>();
            ListVideo = new List<SceneVideo>();
            ListOpacity = new List<SceneOpacity>();
            ListLight = new List<SceneLight>();
            ListPointLight = new List<ScenePointLight>();
            Fog = new SceneFog();
            ListObjectFog = new List<SceneObjectFog>();
            ListShadow = new List<SceneShadow>();
            ListTransparency = new List<SceneTransparency>();
            ListFade = new List<SceneFade>();
            ListColorGrade = new List<SceneColorGrade>();
            ListFilmLook = new List<SceneFilmLook>();
            ListAttachment = new List<SceneAttachment>();
            ListFace = new List<SceneFace>();
            ListSpeech = new List<SceneSpeech>();
            ListShake = new List<SceneShake>();
            ListLightingTransition = new List<SceneLightingTransition>();
            ListSignalWait = new List<SceneSignalWait>();
            ListDialogue = new List<SceneDialogue>();
            ListButtonPrompt = new List<SceneButtonPrompt>();
            ListAudio = new List<SceneAudio>();
            ListCustomEvent = new List<SceneEvent>();
            ListBox = new List<SceneBox>();
            ListRoutePart = new List<SceneRoutePart>();
            ListLayer = new List<SceneLayer>();
            ListReadKeySetting = new List<SceneKeySetting>();
        }

        public static Dictionary<string, SceneEvent> LoadAllSceneEvents()
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = new Dictionary<string, SceneEvent>();
            List<Assembly> ListSceneEventAssembly = ReflectionHelper.GetPluginAssemblies("Scenes", SearchOption.TopDirectoryOnly);
            ListSceneEventAssembly.Insert(0, typeof(SceneEvent).Assembly);
            foreach (Assembly ActiveAssembly in ListSceneEventAssembly)
            {
                foreach (SceneEvent Instance in ReflectionHelper.GetObjectsFromBaseTypes<SceneEvent>(typeof(SceneEvent), ActiveAssembly.GetTypes()))
                {
                    DicSceneEventByType.Add(Instance.SceneEventType, Instance);
                }
            }

            // An answer, a button and a box hold events of every type.
            DicSceneEventByType[SceneDialogueAnswer.EventType] = new SceneDialogueAnswer(DicSceneEventByType);
            DicSceneEventByType[SceneButtonPrompt.EventType] = new SceneButtonPrompt(DicSceneEventByType);
            DicSceneEventByType[SceneBox.EventType] = new SceneBox(DicSceneEventByType);
            return DicSceneEventByType;
        }

        public CinematicScene(string ScenePath)
            : this()
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = LoadAllSceneEvents();
            using BinaryReader BR = new BinaryReader(File.OpenRead(ScenePath));
            FrameCount = BR.ReadInt32();
            for (int F = 0; F < FrameCount; F++)
            {
                int EventCount = BR.ReadInt32();
                for (int E = 0; E < EventCount; E++)
                {
                    SceneEvent LoadedEvent = DicSceneEventByType[BR.ReadString()].Copy();
                    LoadedEvent.Frame = F;
                    LoadedEvent.Load(BR);
                    LoadedEvent.AddToScene(this);
                }
            }

            GiveKeySettings();
        }

        public List<SceneEvent> GetSceneEvents()
        {
            List<SceneEvent> ListSceneEvent = new List<SceneEvent>();
            ListSceneEvent.Add(Fog);
            ListSceneEvent.AddRange(ListModel);
            ListSceneEvent.AddRange(ListWorldModel);
            ListSceneEvent.AddRange(ListCameraCut);
            ListSceneEvent.AddRange(ListCameraPosition);
            ListSceneEvent.AddRange(ListCameraTarget);
            ListSceneEvent.AddRange(ListCameraLens);
            ListSceneEvent.AddRange(ListCameraRoll);
            ListSceneEvent.AddRange(ListCameraFollow);
            ListSceneEvent.AddRange(ListCameraFocus);
            ListSceneEvent.AddRange(ListPosition);
            ListSceneEvent.AddRange(ListScale);
            ListSceneEvent.AddRange(ListModelClip);
            ListSceneEvent.AddRange(ListGesture);
            ListSceneEvent.AddRange(ListRotation);
            ListSceneEvent.AddRange(ListAnimation);
            ListSceneEvent.AddRange(ListTexture);
            ListSceneEvent.AddRange(ListMouthTexture);
            ListSceneEvent.AddRange(ListMouthKey);
            ListSceneEvent.AddRange(ListMaterialUv);
            ListSceneEvent.AddRange(ListOverlay);
            ListSceneEvent.AddRange(ListVideo);
            ListSceneEvent.AddRange(ListOpacity);
            ListSceneEvent.AddRange(ListLight);
            ListSceneEvent.AddRange(ListPointLight);
            ListSceneEvent.AddRange(ListObjectFog);
            ListSceneEvent.AddRange(ListShadow);
            ListSceneEvent.AddRange(ListTransparency);
            ListSceneEvent.AddRange(ListFade);
            ListSceneEvent.AddRange(ListColorGrade);
            ListSceneEvent.AddRange(ListFilmLook);
            ListSceneEvent.AddRange(ListAttachment);
            ListSceneEvent.AddRange(ListFace);
            ListSceneEvent.AddRange(ListSpeech);
            ListSceneEvent.AddRange(ListShake);
            ListSceneEvent.AddRange(ListLightingTransition);
            ListSceneEvent.AddRange(ListSignalWait);
            if (NextScene.ScenePath.Length > 0)
            {
                ListSceneEvent.Add(NextScene);
            }

            ListSceneEvent.AddRange(ListAudio);
            ListSceneEvent.AddRange(ListDialogue);
            ListSceneEvent.AddRange(GetCameraDissolves());
            ListSceneEvent.AddRange(GetLightTimings());
            ListSceneEvent.AddRange(GetKeySettings());
            ListSceneEvent.AddRange(GetClipTimings());
            ListSceneEvent.AddRange(GetFaceLooks());
            ListSceneEvent.AddRange(GetColorGradeTables());
            AddPageEvents(ListSceneEvent);
            AddDialogueAnswers(ListSceneEvent);
            ListSceneEvent.AddRange(ListButtonPrompt);
            AddAnswerTimings(ListSceneEvent);
            ListSceneEvent.AddRange(ListBox);
            ListSceneEvent.AddRange(ListCustomEvent);
            return ListSceneEvent;
        }

        /// <summary>
        /// The events saved with a timeline that is part of a scene: all but those that set the stage.
        /// </summary>
        public List<SceneEvent> GetHeldEvents()
        {
            List<SceneEvent> ListHeldEvent = new List<SceneEvent>();
            foreach (SceneEvent TimelineEvent in GetSceneEvents())
            {
                if (SceneDialogueAnswer.CanHold(TimelineEvent.SceneEventType))
                {
                    ListHeldEvent.Add(TimelineEvent);
                }
            }

            return ListHeldEvent;
        }

        /// <summary>
        /// Frames the scene lasts: those of its boxes when it has some.
        /// </summary>
        public int GetLength()
        {
            if (ListBox.Count == 0)
            {
                return FrameCount;
            }

            int BoxesLength = 0;
            foreach (SceneBox PlayedBox in ListBox)
            {
                BoxesLength += PlayedBox.Timeline.FrameCount;
            }

            return BoxesLength;
        }

        /// <summary>
        /// The timeline a box is part of: that of the scene or of one of its answers.
        /// </summary>
        public CinematicScene GetHoldingTimeline(SceneBox HeldBox)
        {
            foreach (CinematicScene SceneTimeline in GetAllTimelines())
            {
                if (SceneTimeline.ListBox.Contains(HeldBox))
                {
                    return SceneTimeline;
                }
            }

            return null;
        }

        private void AddPageEvents(List<SceneEvent> ListSceneEvent)
        {
            Dictionary<int, int> DicDialogueCountByFrame = new Dictionary<int, int>();
            foreach (SceneDialogue Dialogue in ListDialogue)
            {
                int DialogueIndex;
                DicDialogueCountByFrame.TryGetValue(Dialogue.Frame, out DialogueIndex);
                DicDialogueCountByFrame[Dialogue.Frame] = DialogueIndex + 1;
                for (int P = 0; P < Dialogue.ListPage.Count; P++)
                {
                    if (Dialogue.ListPage[P].HasMotion())
                    {
                        ListSceneEvent.Add(new SceneDialogueMotion(Dialogue.Frame, DialogueIndex, P, Dialogue.ListPage[P].Motion));
                    }

                    if (Dialogue.ListPage[P].Expression != SceneDialoguePage.Expressions.Neutral)
                    {
                        ListSceneEvent.Add(new SceneDialogueExpression(Dialogue.Frame, DialogueIndex, P, Dialogue.ListPage[P].Expression));
                    }
                }
            }
        }

        private void AddDialogueAnswers(List<SceneEvent> ListSceneEvent)
        {
            Dictionary<int, int> DicDialogueCountByFrame = new Dictionary<int, int>();
            foreach (SceneDialogue Dialogue in ListDialogue)
            {
                int DialogueIndex;
                DicDialogueCountByFrame.TryGetValue(Dialogue.Frame, out DialogueIndex);
                DicDialogueCountByFrame[Dialogue.Frame] = DialogueIndex + 1;
                for (int A = 0; A < Dialogue.ListAnswer.Count; A++)
                {
                    SceneAnswer DialogueAnswer = Dialogue.ListAnswer[A];
                    ListSceneEvent.Add(new SceneDialogueAnswer(Dialogue.Frame, DialogueIndex, DialogueAnswer));
                    if (DialogueAnswer.ConditionScene.Length > 0)
                    {
                        ListSceneEvent.Add(new SceneAnswerConditionScene(Dialogue.Frame, DialogueIndex, A, DialogueAnswer.ConditionScene));
                    }
                }
            }
        }

        /// <summary>
        /// Adds what a file stores beside the answers that play while the scene goes on.
        /// </summary>
        private void AddAnswerTimings(List<SceneEvent> ListSceneEvent)
        {
            Dictionary<int, int> DicDialogueCountByFrame = new Dictionary<int, int>();
            foreach (SceneDialogue Dialogue in ListDialogue)
            {
                int DialogueIndex = CountQuestion(DicDialogueCountByFrame, Dialogue.Frame);
                AddAnswerTimings(ListSceneEvent, Dialogue.Frame, false, DialogueIndex, Dialogue.ListAnswer);
            }

            Dictionary<int, int> DicPromptCountByFrame = new Dictionary<int, int>();
            foreach (SceneButtonPrompt Prompt in ListButtonPrompt)
            {
                int PromptIndex = CountQuestion(DicPromptCountByFrame, Prompt.Frame);
                AddAnswerTimings(ListSceneEvent, Prompt.Frame, true, PromptIndex, Prompt.ListAnswer);
            }
        }

        private static void AddAnswerTimings(List<SceneEvent> ListSceneEvent, int Frame, bool IsPromptAnswer, int QuestionIndex, List<SceneAnswer> ListAnswer)
        {
            for (int A = 0; A < ListAnswer.Count; A++)
            {
                if (ListAnswer[A].Moment == SceneAnswer.Moments.WhileSceneGoesOn)
                {
                    ListSceneEvent.Add(new SceneAnswerTiming(Frame, IsPromptAnswer, QuestionIndex, A, ListAnswer[A]));
                }
            }
        }

        // The place of a question among those of its frame, counted as they come.
        private static int CountQuestion(Dictionary<int, int> DicQuestionCountByFrame, int Frame)
        {
            int QuestionIndex;
            DicQuestionCountByFrame.TryGetValue(Frame, out QuestionIndex);
            DicQuestionCountByFrame[Frame] = QuestionIndex + 1;
            return QuestionIndex;
        }

        /// <summary>
        /// Reads the events of a timeline stored inside one of the scene's own.
        /// </summary>
        public void ReadTimeline(BinaryReader BR, Dictionary<string, SceneEvent> DicTimelineEventByType)
        {
            FrameCount = BR.ReadInt32();
            int EventCount = BR.ReadInt32();
            for (int E = 0; E < EventCount; E++)
            {
                SceneEvent LoadedEvent = DicTimelineEventByType[BR.ReadString()].Copy();
                LoadedEvent.Frame = BR.ReadInt32();
                LoadedEvent.Load(BR);
                LoadedEvent.AddToScene(this);
            }

            GiveKeySettings();
        }

        public void WriteTimeline(BinaryWriter BW, List<SceneEvent> ListTimelineEvent)
        {
            BW.Write(GetLength());
            BW.Write(ListTimelineEvent.Count);
            foreach (SceneEvent SavedEvent in ListTimelineEvent)
            {
                BW.Write(SavedEvent.SceneEventType);
                BW.Write(SavedEvent.Frame);
                SavedEvent.Save(BW);
            }
        }

        /// <summary>
        /// Every key that moves something, those that put an object in the hand of its holder included. Those come last: they place the object whatever else is on their frame.
        /// </summary>
        public List<SceneMovingKey> GetMovingKeys()
        {
            List<SceneMovingKey> ListMovingKey = GetOwnMovingKeys();
            foreach (SceneAttachment Attachment in ListAttachment)
            {
                ListMovingKey.AddRange(Attachment.GetKeys());
            }

            return ListMovingKey;
        }

        /// <summary>
        /// The keys the timeline holds itself.
        /// </summary>
        public List<SceneMovingKey> GetOwnMovingKeys()
        {
            List<SceneMovingKey> ListMovingKey = new List<SceneMovingKey>();
            ListMovingKey.AddRange(ListCameraPosition);
            ListMovingKey.AddRange(ListCameraTarget);
            ListMovingKey.AddRange(ListCameraLens);
            ListMovingKey.AddRange(ListCameraRoll);
            ListMovingKey.AddRange(ListPosition);
            ListMovingKey.AddRange(ListScale);
            ListMovingKey.AddRange(ListRotation);
            return ListMovingKey;
        }

        public void AddKeySetting(SceneKeySetting KeySetting)
        {
            ListReadKeySetting.Add(KeySetting);
        }

        /// <summary>
        /// Gives the settings read from a file to their keys, once every event is read.
        /// </summary>
        public void GiveKeySettings()
        {
            if (ListReadKeySetting.Count == 0)
            {
                return;
            }

            Dictionary<string, List<SceneMovingKey>> DicFrameKeyByPlace = new Dictionary<string, List<SceneMovingKey>>();
            foreach (SceneMovingKey MovingKey in GetMovingKeys())
            {
                string KeyPlace = MovingKey.SceneEventType + " " + MovingKey.Frame;
                List<SceneMovingKey> ListFrameKey;
                if (!DicFrameKeyByPlace.TryGetValue(KeyPlace, out ListFrameKey))
                {
                    ListFrameKey = new List<SceneMovingKey>();
                    DicFrameKeyByPlace.Add(KeyPlace, ListFrameKey);
                }

                ListFrameKey.Add(MovingKey);
            }

            foreach (SceneKeySetting KeySetting in ListReadKeySetting)
            {
                KeySetting.GiveToKey(DicFrameKeyByPlace[KeySetting.KeyType + " " + KeySetting.Frame][KeySetting.KeyIndex]);
            }

            ListReadKeySetting.Clear();
        }

        /// <summary>
        /// What a file stores beside the camera changes, for those that dissolve.
        /// </summary>
        public List<SceneEvent> GetCameraDissolves()
        {
            List<SceneEvent> ListDissolve = new List<SceneEvent>();
            Dictionary<int, int> DicCutCountByFrame = new Dictionary<int, int>();
            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                int CutIndex;
                DicCutCountByFrame.TryGetValue(CameraCut.Frame, out CutIndex);
                DicCutCountByFrame[CameraCut.Frame] = CutIndex + 1;
                if (CameraCut.DissolveFrames > 0)
                {
                    ListDissolve.Add(new SceneCameraDissolve(CameraCut.Frame, CutIndex, CameraCut.DissolveFrames));
                }
            }

            return ListDissolve;
        }

        /// <summary>
        /// What a file stores beside the lights, for those that change little by little or are only for some hours.
        /// </summary>
        public List<SceneEvent> GetLightTimings()
        {
            List<SceneEvent> ListTiming = new List<SceneEvent>();
            Dictionary<int, int> DicLightCountByFrame = new Dictionary<int, int>();
            foreach (SceneLight Light in ListLight)
            {
                int LightIndex;
                DicLightCountByFrame.TryGetValue(Light.Frame, out LightIndex);
                DicLightCountByFrame[Light.Frame] = LightIndex + 1;
                if (Light.BlendFrames > 0 || Light.Hour != SceneLight.Hours.Always)
                {
                    ListTiming.Add(new SceneLightTiming(Light, LightIndex));
                }
            }

            Dictionary<int, int> DicPointLightCountByFrame = new Dictionary<int, int>();
            foreach (ScenePointLight PointLight in ListPointLight)
            {
                int PointLightIndex;
                DicPointLightCountByFrame.TryGetValue(PointLight.Frame, out PointLightIndex);
                DicPointLightCountByFrame[PointLight.Frame] = PointLightIndex + 1;
                if (PointLight.Hour != SceneLight.Hours.Always)
                {
                    ListTiming.Add(new ScenePointLightHour(PointLight, PointLightIndex));
                }
            }

            return ListTiming;
        }

        /// <summary>
        /// The easings and speeds a file stores beside the keys, for the keys that have one.
        /// </summary>
        public List<SceneEvent> GetKeySettings()
        {
            List<SceneEvent> ListKeySetting = new List<SceneEvent>();
            Dictionary<string, Dictionary<int, int>> DicKeyCountByFrameByType = new Dictionary<string, Dictionary<int, int>>();
            foreach (SceneMovingKey MovingKey in GetMovingKeys())
            {
                Dictionary<int, int> DicKeyCountByFrame;
                if (!DicKeyCountByFrameByType.TryGetValue(MovingKey.SceneEventType, out DicKeyCountByFrame))
                {
                    DicKeyCountByFrame = new Dictionary<int, int>();
                    DicKeyCountByFrameByType.Add(MovingKey.SceneEventType, DicKeyCountByFrame);
                }

                int KeyIndex;
                DicKeyCountByFrame.TryGetValue(MovingKey.Frame, out KeyIndex);
                DicKeyCountByFrame[MovingKey.Frame] = KeyIndex + 1;
                if (MovingKey.Easing != SceneKeyEasing.Easings.Linear)
                {
                    ListKeySetting.Add(new SceneKeyEasing(MovingKey.Frame, MovingKey.SceneEventType, KeyIndex, MovingKey.Easing));
                }

                if (MovingKey.ArrivalSpeed.Length > 0 || MovingKey.DepartureSpeed.Length > 0)
                {
                    ListKeySetting.Add(new SceneKeySpeed(MovingKey.Frame, MovingKey.SceneEventType, KeyIndex, MovingKey.ArrivalSpeed, MovingKey.DepartureSpeed));
                }
            }

            return ListKeySetting;
        }

        /// <summary>
        /// The timings a file stores beside the model clips, for the clips that have one.
        /// </summary>
        public List<SceneClipTiming> GetClipTimings()
        {
            List<SceneClipTiming> ListClipTiming = new List<SceneClipTiming>();
            Dictionary<int, int> DicClipCountByFrame = new Dictionary<int, int>();
            foreach (SceneModelClip ModelClip in ListModelClip)
            {
                int ClipIndex;
                DicClipCountByFrame.TryGetValue(ModelClip.Frame, out ClipIndex);
                DicClipCountByFrame[ModelClip.Frame] = ClipIndex + 1;
                if (ModelClip.HasTiming())
                {
                    ListClipTiming.Add(new SceneClipTiming(ModelClip.Frame, ClipIndex, ModelClip.Speed, ModelClip.ClipStartFrame, ModelClip.HoldDuringBlend));
                }
            }

            return ListClipTiming;
        }

        public SceneModelClip GetModelClipOnFrame(int Frame, int ClipIndex)
        {
            List<SceneModelClip> ListFrameClip = new List<SceneModelClip>();
            foreach (SceneModelClip ModelClip in ListModelClip)
            {
                if (ModelClip.Frame == Frame)
                {
                    ListFrameClip.Add(ModelClip);
                }
            }

            return ListFrameClip[ClipIndex];
        }

        /// <summary>
        /// What a file stores beside the face cues that turn the head or look at a point.
        /// </summary>
        public List<SceneFaceLook> GetFaceLooks()
        {
            List<SceneFaceLook> ListFaceLook = new List<SceneFaceLook>();
            Dictionary<int, int> DicFaceCountByFrame = new Dictionary<int, int>();
            foreach (SceneFace FaceCue in ListFace)
            {
                int FaceIndex;
                DicFaceCountByFrame.TryGetValue(FaceCue.Frame, out FaceIndex);
                DicFaceCountByFrame[FaceCue.Frame] = FaceIndex + 1;
                if (FaceCue.HasLook())
                {
                    ListFaceLook.Add(new SceneFaceLook(FaceCue.Frame, FaceIndex, FaceCue.LookAtPosition, FaceCue.HeadTurn));
                }
            }

            return ListFaceLook;
        }

        /// <summary>
        /// What a file stores beside the color cues that have a color table.
        /// </summary>
        public List<SceneColorGradeTable> GetColorGradeTables()
        {
            List<SceneColorGradeTable> ListTable = new List<SceneColorGradeTable>();
            Dictionary<int, int> DicGradeCountByFrame = new Dictionary<int, int>();
            foreach (SceneColorGrade ColorCue in ListColorGrade)
            {
                int GradeIndex;
                DicGradeCountByFrame.TryGetValue(ColorCue.Frame, out GradeIndex);
                DicGradeCountByFrame[ColorCue.Frame] = GradeIndex + 1;
                if (ColorCue.TablePath.Length > 0)
                {
                    ListTable.Add(new SceneColorGradeTable(ColorCue.Frame, GradeIndex, ColorCue.TablePath, ColorCue.TableStrength));
                }
            }

            return ListTable;
        }

        public SceneColorGrade GetColorGradeOnFrame(int Frame, int GradeIndex)
        {
            List<SceneColorGrade> ListFrameGrade = new List<SceneColorGrade>();
            foreach (SceneColorGrade ColorCue in ListColorGrade)
            {
                if (ColorCue.Frame == Frame)
                {
                    ListFrameGrade.Add(ColorCue);
                }
            }

            return ListFrameGrade[GradeIndex];
        }

        public SceneFace GetFaceOnFrame(int Frame, int FaceIndex)
        {
            List<SceneFace> ListFrameFace = new List<SceneFace>();
            foreach (SceneFace FaceCue in ListFace)
            {
                if (FaceCue.Frame == Frame)
                {
                    ListFrameFace.Add(FaceCue);
                }
            }

            return ListFrameFace[FaceIndex];
        }

        /// <summary>
        /// The key that opens or closes the mouth of a model on that frame; null before its first one.
        /// </summary>
        public SceneMouthKey GetMouthKey(string ModelName, double Frame)
        {
            SceneMouthKey ActiveKey = null;
            foreach (SceneMouthKey MouthKey in ListMouthKey)
            {
                if (MouthKey.ModelName == ModelName && MouthKey.IsPlaying(Frame) && MouthKey.TakesOver(ActiveKey))
                {
                    ActiveKey = MouthKey;
                }
            }

            return ActiveKey;
        }

        public bool HasMouthKeyAfter(string ModelName, double Frame)
        {
            foreach (SceneMouthKey MouthKey in ListMouthKey)
            {
                if (MouthKey.ModelName == ModelName && MouthKey.Frame > Frame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a model with mouth textures says a dialogue page.
        /// </summary>
        public bool ModelSaysPage(string ModelName, SceneDialoguePage Page)
        {
            if (Page.SpeakerSource == SceneDialoguePage.SpeakerSources.StoryPlayer)
            {
                foreach (SceneModel ModelPlacement in ListModel)
                {
                    if (ModelPlacement.Name == ModelName)
                    {
                        return ModelPlacement.UseStoryPlayerModel;
                    }
                }

                return false;
            }

            string SpeakerName = ModelName;
            foreach (SceneMouthTexture MouthTexture in ListMouthTexture)
            {
                if (MouthTexture.ModelName == ModelName && MouthTexture.Speaker.Length > 0)
                {
                    SpeakerName = MouthTexture.Speaker;
                }
            }

            return Page.Speaker == SpeakerName;
        }

        public SceneDialogue GetDialogueOnFrame(int Frame, int DialogueIndex)
        {
            List<SceneDialogue> ListFrameDialogue = new List<SceneDialogue>();
            foreach (SceneDialogue Dialogue in ListDialogue)
            {
                if (Dialogue.Frame == Frame)
                {
                    ListFrameDialogue.Add(Dialogue);
                }
            }

            return ListFrameDialogue[DialogueIndex];
        }

        public SceneButtonPrompt GetPromptOnFrame(int Frame, int PromptIndex)
        {
            List<SceneButtonPrompt> ListFramePrompt = new List<SceneButtonPrompt>();
            foreach (SceneButtonPrompt Prompt in ListButtonPrompt)
            {
                if (Prompt.Frame == Frame)
                {
                    ListFramePrompt.Add(Prompt);
                }
            }

            return ListFramePrompt[PromptIndex];
        }

        /// <summary>
        /// The events a dialogue page's timeline can hold: those moving the cameras and the objects of the stage, the sounds, and the faces.
        /// </summary>
        public List<SceneEvent> GetMotionEvents()
        {
            List<SceneEvent> ListMotionEvent = new List<SceneEvent>();
            ListMotionEvent.AddRange(ListCameraCut);
            ListMotionEvent.AddRange(ListCameraPosition);
            ListMotionEvent.AddRange(ListCameraTarget);
            ListMotionEvent.AddRange(ListCameraLens);
            ListMotionEvent.AddRange(ListCameraRoll);
            ListMotionEvent.AddRange(ListCameraFollow);
            ListMotionEvent.AddRange(ListCameraFocus);
            ListMotionEvent.AddRange(ListColorGrade);
            ListMotionEvent.AddRange(ListFilmLook);
            ListMotionEvent.AddRange(ListAttachment);
            ListMotionEvent.AddRange(ListFace);
            ListMotionEvent.AddRange(ListSpeech);
            ListMotionEvent.AddRange(ListPosition);
            ListMotionEvent.AddRange(ListScale);
            ListMotionEvent.AddRange(ListRotation);
            ListMotionEvent.AddRange(ListModelClip);
            ListMotionEvent.AddRange(ListGesture);
            ListMotionEvent.AddRange(ListAudio);
            ListMotionEvent.AddRange(ListTexture);
            ListMotionEvent.AddRange(ListMouthKey);
            return ListMotionEvent;
        }

        /// <summary>
        /// The cues that only have a frame to play on, unlike the clips and animations, which can end on another one, and the dialogues, which hold pages.
        /// </summary>
        public List<SceneEvent> GetSimpleCues()
        {
            List<SceneEvent> ListSimpleCue = new List<SceneEvent>();
            ListSimpleCue.AddRange(ListCameraFollow);
            ListSimpleCue.AddRange(ListCameraFocus);
            ListSimpleCue.AddRange(ListGesture);
            ListSimpleCue.AddRange(ListTexture);
            ListSimpleCue.AddRange(ListMouthKey);
            ListSimpleCue.AddRange(ListMaterialUv);
            ListSimpleCue.AddRange(ListOverlay);
            ListSimpleCue.AddRange(ListVideo);
            ListSimpleCue.AddRange(ListOpacity);
            ListSimpleCue.AddRange(ListLight);
            ListSimpleCue.AddRange(ListPointLight);
            ListSimpleCue.AddRange(ListObjectFog);
            ListSimpleCue.AddRange(ListShadow);
            ListSimpleCue.AddRange(ListTransparency);
            ListSimpleCue.AddRange(ListFade);
            ListSimpleCue.AddRange(ListColorGrade);
            ListSimpleCue.AddRange(ListFilmLook);
            ListSimpleCue.AddRange(ListAttachment);
            ListSimpleCue.AddRange(ListFace);
            ListSimpleCue.AddRange(ListSpeech);
            ListSimpleCue.AddRange(ListShake);
            ListSimpleCue.AddRange(ListLightingTransition);
            ListSimpleCue.AddRange(ListSignalWait);
            ListSimpleCue.AddRange(ListAudio);
            ListSimpleCue.AddRange(ListCustomEvent);
            return ListSimpleCue;
        }

        /// <summary>
        /// Whether nothing happens on this timeline.
        /// </summary>
        public bool IsEmpty()
        {
            foreach (SceneBox PlayedBox in ListBox)
            {
                if (!PlayedBox.Timeline.IsEmpty())
                {
                    return false;
                }
            }

            bool HasCue = ListAnimation.Count > 0 || GetMotionEvents().Count > 0 || GetSimpleCues().Count > 0;
            return !HasCue && ListDialogue.Count == 0 && ListButtonPrompt.Count == 0;
        }

        /// <summary>
        /// The scene, the timelines of its boxes, of its dialogue pages and of its answers, with what those hold in turn.
        /// </summary>
        public List<CinematicScene> GetAllTimelines()
        {
            List<CinematicScene> ListTimeline = new List<CinematicScene>();
            ListTimeline.Add(this);
            for (int T = 0; T < ListTimeline.Count; T++)
            {
                foreach (SceneBox PlayedBox in ListTimeline[T].ListBox)
                {
                    ListTimeline.Add(PlayedBox.Timeline);
                }

                foreach (SceneDialogue Dialogue in ListTimeline[T].ListDialogue)
                {
                    foreach (SceneDialoguePage Page in Dialogue.ListPage)
                    {
                        if (Page.Motion != null)
                        {
                            ListTimeline.Add(Page.Motion);
                        }
                    }

                    foreach (SceneAnswer DialogueAnswer in Dialogue.ListAnswer)
                    {
                        ListTimeline.Add(DialogueAnswer.Timeline);
                    }
                }

                foreach (SceneButtonPrompt Prompt in ListTimeline[T].ListButtonPrompt)
                {
                    foreach (SceneAnswer PromptAnswer in Prompt.ListAnswer)
                    {
                        ListTimeline.Add(PromptAnswer.Timeline);
                    }
                }
            }

            return ListTimeline;
        }

        /// <summary>
        /// Every dialogue of the scene, those of its boxes and answers included.
        /// </summary>
        public List<SceneDialogue> GetAllDialogues()
        {
            List<SceneDialogue> ListAllDialogue = new List<SceneDialogue>();
            foreach (CinematicScene SceneTimeline in GetAllTimelines())
            {
                ListAllDialogue.AddRange(SceneTimeline.ListDialogue);
            }

            return ListAllDialogue;
        }

        /// <summary>
        /// Every button the scene asks for, those of its boxes and answers included.
        /// </summary>
        public List<SceneButtonPrompt> GetAllButtonPrompts()
        {
            List<SceneButtonPrompt> ListAllPrompt = new List<SceneButtonPrompt>();
            foreach (CinematicScene SceneTimeline in GetAllTimelines())
            {
                ListAllPrompt.AddRange(SceneTimeline.ListButtonPrompt);
            }

            return ListAllPrompt;
        }

        /// <summary>
        /// Every answer of the scene, those asked while another answer plays and those given by pressing a button included.
        /// </summary>
        public List<SceneAnswer> GetAllAnswers()
        {
            List<SceneAnswer> ListAnswer = new List<SceneAnswer>();
            foreach (CinematicScene SceneTimeline in GetAllTimelines())
            {
                foreach (SceneDialogue Dialogue in SceneTimeline.ListDialogue)
                {
                    ListAnswer.AddRange(Dialogue.ListAnswer);
                }

                foreach (SceneButtonPrompt Prompt in SceneTimeline.ListButtonPrompt)
                {
                    ListAnswer.AddRange(Prompt.ListAnswer);
                }
            }

            return ListAnswer;
        }

        /// <summary>
        /// The dialogues the scene shows: only the first one of a frame, and none without a page.
        /// </summary>
        public List<SceneDialogue> GetShownDialogues()
        {
            List<SceneDialogue> ListShownDialogue = new List<SceneDialogue>();
            HashSet<int> SetDialogueFrame = new HashSet<int>();
            foreach (SceneDialogue Dialogue in ListDialogue)
            {
                if (Dialogue.Frame >= 0 && Dialogue.Frame < FrameCount && Dialogue.ListPage.Count > 0 && SetDialogueFrame.Add(Dialogue.Frame))
                {
                    ListShownDialogue.Add(Dialogue);
                }
            }

            return ListShownDialogue;
        }

        /// <summary>
        /// The buttons the scene asks for, in order: one at a time, each on the last frame of its time.
        /// </summary>
        public List<SceneChoice> GetPromptChoices()
        {
            List<SceneButtonPrompt> ListOrderedPrompt = new List<SceneButtonPrompt>();
            foreach (SceneButtonPrompt Prompt in ListButtonPrompt)
            {
                int InsertIndex = ListOrderedPrompt.Count;
                while (InsertIndex > 0 && ListOrderedPrompt[InsertIndex - 1].Frame > Prompt.Frame)
                {
                    InsertIndex--;
                }

                ListOrderedPrompt.Insert(InsertIndex, Prompt);
            }

            List<SceneChoice> ListPromptChoice = new List<SceneChoice>();
            int LastAskedFrame = -1;
            foreach (SceneButtonPrompt Prompt in ListOrderedPrompt)
            {
                if (Prompt.Frame > LastAskedFrame && Prompt.Frame < FrameCount)
                {
                    SceneChoice PromptChoice = GetPromptChoice(Prompt);
                    if (!EndsGroup(Prompt))
                    {
                        PromptChoice = SceneChoice.CreateUndecided(Prompt, FrameCount);
                    }

                    ListPromptChoice.Add(PromptChoice);
                    LastAskedFrame = PromptChoice.Frame;
                }
            }

            return ListPromptChoice;
        }

        /// <summary>
        /// Whether a QTE is the one that shows the success or the failure of its group: the last one, or the only one.
        /// </summary>
        public bool EndsGroup(SceneButtonPrompt GroupPrompt)
        {
            if (GroupPrompt.Group.Length == 0)
            {
                return true;
            }

            foreach (SceneButtonPrompt Prompt in ListButtonPrompt)
            {
                if (Prompt.Group == GroupPrompt.Group && Prompt.Frame > GroupPrompt.Frame && Prompt.Frame < FrameCount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The choice a button gives this scene. Its time ends with the scene.
        /// </summary>
        public SceneChoice GetPromptChoice(SceneButtonPrompt Prompt)
        {
            return new SceneChoice(Prompt, FrameCount);
        }

        /// <summary>
        /// The button asked for on that frame; null when there is none.
        /// </summary>
        public SceneChoice GetPromptChoiceOnFrame(int Frame)
        {
            if (ListButtonPrompt.Count > 0)
            {
                foreach (SceneChoice PromptChoice in GetPromptChoices())
                {
                    if (PromptChoice.AskedFrame <= Frame && PromptChoice.Frame >= Frame)
                    {
                        return PromptChoice;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The first dialogue or button from that frame on that gives the scene several ways to go on; null when there is none.
        /// </summary>
        public SceneChoice GetNextChoice(int FirstFrame)
        {
            List<SceneChoice> ListChoice = new List<SceneChoice>();
            foreach (SceneDialogue Dialogue in GetShownDialogues())
            {
                if (Dialogue.AsksChoice())
                {
                    ListChoice.Add(new SceneChoice(Dialogue));
                }
            }

            ListChoice.AddRange(GetPromptChoices());
            SceneChoice NextChoice = null;
            foreach (SceneChoice LaterChoice in ListChoice)
            {
                if (LaterChoice.Frame >= FirstFrame && (NextChoice == null || LaterChoice.Frame < NextChoice.Frame))
                {
                    NextChoice = LaterChoice;
                }
            }

            return NextChoice;
        }

        /// <summary>
        /// The choice that comes after another one of the scene; null when there is none. A button whose time ends on the frame of a dialogue comes after it.
        /// </summary>
        public SceneChoice GetChoiceAfter(SceneChoice GivenChoice)
        {
            if (GivenChoice.Dialogue != null)
            {
                SceneChoice PromptChoice = GetPromptChoiceOnFrame(GivenChoice.Frame);
                if (PromptChoice != null && PromptChoice.Frame == GivenChoice.Frame)
                {
                    return PromptChoice;
                }
            }

            return GetNextChoice(GivenChoice.Frame + 1);
        }

        /// <summary>
        /// The timelines this scene follows, in order: itself alone when it is the scene as written.
        /// </summary>
        public List<SceneRoutePart> GetRouteParts()
        {
            if (ListRoutePart.Count > 0)
            {
                return ListRoutePart;
            }

            List<SceneRoutePart> ListOwnPart = new List<SceneRoutePart>();
            ListOwnPart.Add(new SceneRoutePart(this, 0, 0, 0));
            return ListOwnPart;
        }

        /// <summary>
        /// The part of the scene that frame belongs to.
        /// </summary>
        public SceneRoutePart GetRoutePart(int RouteFrame)
        {
            SceneRoutePart FramePart = null;
            foreach (SceneRoutePart ScenePart in GetRouteParts())
            {
                if (FramePart == null || ScenePart.Frame <= RouteFrame)
                {
                    FramePart = ScenePart;
                }
            }

            return FramePart;
        }

        /// <summary>
        /// The frame on which this scene shows a frame of one of its timelines, those that play while it goes on included; -1 when it doesn't go through it.
        /// </summary>
        public int GetRouteFrame(CinematicScene Timeline, int TimelineFrame)
        {
            List<SceneRoutePart> ListPart = GetRouteParts();
            for (int P = 0; P < ListPart.Count; P++)
            {
                int EndFrame = FrameCount;
                if (P + 1 < ListPart.Count)
                {
                    EndFrame = ListPart[P + 1].Frame;
                }

                int RouteFrame = ListPart[P].Frame + TimelineFrame - ListPart[P].TimelineFrame;
                if (ListPart[P].Timeline == Timeline && TimelineFrame >= ListPart[P].TimelineFrame && RouteFrame < EndFrame)
                {
                    return RouteFrame;
                }
            }

            foreach (SceneLayer PlayedLayer in ListLayer)
            {
                int LayerFrame = PlayedLayer.Timeline.GetRouteFrame(Timeline, TimelineFrame);
                if (LayerFrame >= 0 && PlayedLayer.StartFrame + LayerFrame < PlayedLayer.EndFrame)
                {
                    return PlayedLayer.StartFrame + LayerFrame;
                }
            }

            return -1;
        }

        /// <summary>
        /// The frame of the last motion event, or the last clip end or camera transition end after it.
        /// </summary>
        public int GetMotionLength()
        {
            int MotionLength = 0;
            foreach (SceneEvent MotionEvent in GetMotionEvents())
            {
                MotionLength = Math.Max(MotionLength, MotionEvent.Frame);
            }

            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                MotionLength = Math.Max(MotionLength, CameraCut.Frame + CameraCut.DissolveFrames);
            }

            foreach (SceneModelClip ModelClip in ListModelClip)
            {
                MotionLength = Math.Max(MotionLength, ModelClip.EndFrame);
            }

            foreach (SceneGesture Gesture in ListGesture)
            {
                MotionLength = Math.Max(MotionLength, Gesture.Frame + Gesture.Duration);
            }

            foreach (SceneCameraFollow FollowCue in ListCameraFollow)
            {
                MotionLength = Math.Max(MotionLength, FollowCue.Frame + FollowCue.BlendFrames);
            }

            foreach (SceneCameraFocus FocusCue in ListCameraFocus)
            {
                MotionLength = Math.Max(MotionLength, FocusCue.Frame + FocusCue.BlendFrames);
            }

            foreach (SceneColorGrade ColorCue in ListColorGrade)
            {
                MotionLength = Math.Max(MotionLength, ColorCue.Frame + ColorCue.BlendFrames);
            }

            foreach (SceneFilmLook LookCue in ListFilmLook)
            {
                MotionLength = Math.Max(MotionLength, LookCue.Frame + LookCue.BlendFrames);
            }

            foreach (SceneFace FaceCue in ListFace)
            {
                MotionLength = Math.Max(MotionLength, FaceCue.Frame + FaceCue.BlendFrames);
            }

            foreach (SceneSpeech SpeechCue in ListSpeech)
            {
                MotionLength = Math.Max(MotionLength, SpeechCue.Frame + SpeechCue.GetLength());
            }

            return MotionLength;
        }

        /// <summary>
        /// A scene with only the motion events that come after that frame.
        /// </summary>
        public CinematicScene CreateMotionAfter(int Frame)
        {
            CinematicScene LaterMotion = new CinematicScene();
            LaterMotion.FrameCount = FrameCount;
            foreach (SceneEvent MotionEvent in GetMotionEvents())
            {
                if (MotionEvent.Frame > Frame)
                {
                    MotionEvent.AddToScene(LaterMotion);
                }
            }

            return LaterMotion;
        }

        public void Save(string ScenePath)
        {
            using BinaryWriter BW = new BinaryWriter(File.Create(ScenePath));
            WriteSceneEvents(BW, GetLength(), GetSceneEvents());
        }

        public static void WriteSceneEvents(BinaryWriter BW, int FrameCount, List<SceneEvent> ListSceneEvent)
        {
            Dictionary<int, List<SceneEvent>> DicSceneEventByFrame = new Dictionary<int, List<SceneEvent>>();
            foreach (SceneEvent SavedEvent in ListSceneEvent)
            {
                if (!DicSceneEventByFrame.ContainsKey(SavedEvent.Frame))
                {
                    DicSceneEventByFrame.Add(SavedEvent.Frame, new List<SceneEvent>());
                }

                DicSceneEventByFrame[SavedEvent.Frame].Add(SavedEvent);
            }

            BW.Write(FrameCount);
            for (int F = 0; F < FrameCount; F++)
            {
                if (!DicSceneEventByFrame.ContainsKey(F))
                {
                    BW.Write(0);
                    continue;
                }

                BW.Write(DicSceneEventByFrame[F].Count);
                foreach (SceneEvent SavedEvent in DicSceneEventByFrame[F])
                {
                    BW.Write(SavedEvent.SceneEventType);
                    SavedEvent.Save(BW);
                }
            }
        }

        /// <summary>
        /// Whether every cue plays inside its timeline. A clip of a box can end in the next ones.
        /// </summary>
        public bool CuesFitLength()
        {
            return CuesFitLength(FrameCount);
        }

        private bool CuesFitLength(int LastEndFrame)
        {
            foreach (SceneBox PlayedBox in ListBox)
            {
                if (!PlayedBox.Timeline.CuesFitLength(int.MaxValue))
                {
                    return false;
                }
            }

            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                if (!CueFitsLength(CameraCut.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneCameraLens LensKey in ListCameraLens)
            {
                if (!CueFitsLength(LensKey.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneCameraRoll RollKey in ListCameraRoll)
            {
                if (!CueFitsLength(RollKey.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneCameraFollow FollowCue in ListCameraFollow)
            {
                if (!CueFitsLength(FollowCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneCameraFocus FocusCue in ListCameraFocus)
            {
                if (!CueFitsLength(FocusCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneAttachment Attachment in ListAttachment)
            {
                if (!CueFitsLength(Attachment.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneFace FaceCue in ListFace)
            {
                if (!CueFitsLength(FaceCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneSpeech SpeechCue in ListSpeech)
            {
                if (!CueFitsLength(SpeechCue.Frame, -1))
                {
                    return false;
                }
            }

            if (!TransformKeysFitLength(ListCameraPosition) || !TransformKeysFitLength(ListCameraTarget) || !TransformKeysFitLength(ListPosition) || !TransformKeysFitLength(ListScale))
            {
                return false;
            }

            foreach (SceneModelClip ModelClipCue in ListModelClip)
            {
                if (!CueFitsLength(ModelClipCue.Frame, ModelClipCue.EndFrame, LastEndFrame))
                {
                    return false;
                }
            }

            foreach (SceneRotation RotationKey in ListRotation)
            {
                if (RotationKey.Frame < 0 || RotationKey.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneAnimation AnimationCue in ListAnimation)
            {
                if (!CueFitsLength(AnimationCue.Frame, AnimationCue.StopFrame, LastEndFrame))
                {
                    return false;
                }
            }

            foreach (SceneTexture TextureCue in ListTexture)
            {
                if (TextureCue.Frame < 0 || TextureCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneMouthTexture MouthTexture in ListMouthTexture)
            {
                if (!CueFitsLength(MouthTexture.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneMouthKey MouthKey in ListMouthKey)
            {
                if (!CueFitsLength(MouthKey.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneMaterialUvKey UvKey in ListMaterialUv)
            {
                if (!CueFitsLength(UvKey.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneOverlay OverlayCue in ListOverlay)
            {
                if (!CueFitsLength(OverlayCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneVideo VideoCue in ListVideo)
            {
                if (!CueFitsLength(VideoCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneOpacity OpacityCue in ListOpacity)
            {
                if (!CueFitsLength(OpacityCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneLight LightCue in ListLight)
            {
                if (LightCue.Frame < 0 || LightCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (ScenePointLight PointLightCue in ListPointLight)
            {
                if (!CueFitsLength(PointLightCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneObjectFog ObjectFogCue in ListObjectFog)
            {
                if (ObjectFogCue.Frame < 0 || ObjectFogCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneShadow ShadowCue in ListShadow)
            {
                if (ShadowCue.Frame < 0 || ShadowCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneTransparency TransparencyCue in ListTransparency)
            {
                if (TransparencyCue.Frame < 0 || TransparencyCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneGesture Gesture in ListGesture)
            {
                if (!CueFitsLength(Gesture.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneColorGrade ColorCue in ListColorGrade)
            {
                if (!CueFitsLength(ColorCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneFilmLook LookCue in ListFilmLook)
            {
                if (!CueFitsLength(LookCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneFade FadeCue in ListFade)
            {
                if (FadeCue.Frame < 0 || FadeCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneShake ShakeCue in ListShake)
            {
                if (ShakeCue.Frame < 0 || ShakeCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneLightingTransition LightingTransitionCue in ListLightingTransition)
            {
                if (LightingTransitionCue.Frame < 0 || LightingTransitionCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneSignalWait SignalWaitCue in ListSignalWait)
            {
                if (SignalWaitCue.Frame < 0 || SignalWaitCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (AudioCue.Frame < 0 || AudioCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneDialogue DialogueCue in ListDialogue)
            {
                if (DialogueCue.Frame < 0 || DialogueCue.Frame >= FrameCount)
                {
                    return false;
                }

                foreach (SceneDialoguePage Page in DialogueCue.ListPage)
                {
                    if (Page.HasMotion() && !Page.Motion.CuesFitLength())
                    {
                        return false;
                    }
                }

                foreach (SceneAnswer DialogueAnswer in DialogueCue.ListAnswer)
                {
                    if (!DialogueAnswer.Timeline.CuesFitLength())
                    {
                        return false;
                    }
                }
            }

            foreach (SceneButtonPrompt Prompt in ListButtonPrompt)
            {
                if (!CueFitsLength(Prompt.Frame, -1))
                {
                    return false;
                }

                foreach (SceneAnswer PromptAnswer in Prompt.ListAnswer)
                {
                    if (!PromptAnswer.Timeline.CuesFitLength())
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool TransformKeysFitLength(List<SceneVectorKey> ListKey)
        {
            foreach (SceneVectorKey TransformKey in ListKey)
            {
                if (!CueFitsLength(TransformKey.Frame, -1))
                {
                    return false;
                }
            }

            return true;
        }

        private bool CueFitsLength(int StartFrame, int EndFrame)
        {
            return CueFitsLength(StartFrame, EndFrame, FrameCount);
        }

        private bool CueFitsLength(int StartFrame, int EndFrame, int LastEndFrame)
        {
            return StartFrame >= 0 && StartFrame < FrameCount && (EndFrame == -1 || EndFrame > StartFrame && EndFrame <= LastEndFrame);
        }

        /// <summary>
        /// Where the texture of a material has slid to. The highest layer that slides it answers for the scene.
        /// </summary>
        public bool SampleMaterialUv(string ModelName, string MaterialName, string MaterialSlot, float Frame, out Vector2 Offset)
        {
            for (int L = ListLayer.Count; L > 0; L--)
            {
                if (ListLayer[L - 1].Covers(Frame) && SampleLayerMaterialUv(L, ModelName, MaterialName, MaterialSlot, Frame, out Offset))
                {
                    return true;
                }
            }

            return SampleLayerMaterialUv(0, ModelName, MaterialName, MaterialSlot, Frame, out Offset);
        }

        // For the scene itself the index is 0.
        public bool SampleLayerMaterialUv(int LayerIndex, string ModelName, string MaterialName, string MaterialSlot, float Frame, out Vector2 Offset)
        {
            SceneMaterialUvKey PreviousKey = null;
            SceneMaterialUvKey NextKey = null;
            SceneMaterialUvKey FollowingKey = null;
            foreach (SceneMaterialUvKey UvKey in ListMaterialUv)
            {
                if (UvKey.LayerIndex != LayerIndex)
                {
                    continue;
                }

                if (UvKey.ModelName != ModelName || string.IsNullOrEmpty(UvKey.Material) || (UvKey.Material != MaterialName && UvKey.Material != MaterialSlot))
                {
                    continue;
                }

                if (UvKey.Frame <= Frame)
                {
                    if (PreviousKey == null || UvKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = UvKey;
                    }
                }
                else if (NextKey == null || UvKey.Frame < NextKey.Frame)
                {
                    FollowingKey = NextKey;
                    NextKey = UvKey;
                }
                else if (UvKey.Frame == NextKey.Frame)
                {
                    NextKey = UvKey;
                }
                else if (FollowingKey == null || UvKey.Frame <= FollowingKey.Frame)
                {
                    FollowingKey = UvKey;
                }
            }

            // Extend the first segment backward and hold the final key.
            if (PreviousKey == null)
            {
                PreviousKey = NextKey;
                NextKey = FollowingKey;
            }

            Offset = Vector2.Zero;
            if (PreviousKey == null)
            {
                return false;
            }

            Offset = new Vector2(PreviousKey.UOffset, PreviousKey.VOffset);
            if (NextKey != null)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                Offset = Vector2.Lerp(Offset, new Vector2(NextKey.UOffset, NextKey.VOffset), Progress);
            }

            return true;
        }

        /// <summary>
        /// How opaque an object or one of its materials is. The highest layer that fades it answers for the scene.
        /// </summary>
        public bool SampleOpacity(string ObjectName, float Frame, out float Opacity, string MaterialName = "", string MaterialSlot = "")
        {
            for (int L = ListLayer.Count; L > 0; L--)
            {
                if (ListLayer[L - 1].Covers(Frame) && SampleLayerOpacity(L, ObjectName, Frame, out Opacity, MaterialName, MaterialSlot))
                {
                    return true;
                }
            }

            return SampleLayerOpacity(0, ObjectName, Frame, out Opacity, MaterialName, MaterialSlot);
        }

        // For the scene itself the index is 0.
        public bool SampleLayerOpacity(int LayerIndex, string ObjectName, float Frame, out float Opacity, string MaterialName, string MaterialSlot)
        {
            SceneOpacity PreviousKey = null;
            SceneOpacity NextKey = null;
            SceneOpacity FollowingKey = null;
            foreach (SceneOpacity OpacityKey in ListOpacity)
            {
                if (OpacityKey.LayerIndex != LayerIndex)
                {
                    continue;
                }

                if (OpacityKey.ObjectName != ObjectName || string.IsNullOrEmpty(OpacityKey.Material) != string.IsNullOrEmpty(MaterialSlot))
                {
                    continue;
                }

                if (OpacityKey.Material != MaterialName && OpacityKey.Material != MaterialSlot)
                {
                    continue;
                }

                if (OpacityKey.Frame <= Frame)
                {
                    if (PreviousKey == null || OpacityKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = OpacityKey;
                    }
                }
                else if (NextKey == null || OpacityKey.Frame < NextKey.Frame)
                {
                    FollowingKey = NextKey;
                    NextKey = OpacityKey;
                }
                else if (OpacityKey.Frame == NextKey.Frame)
                {
                    NextKey = OpacityKey;
                }
                else if (FollowingKey == null || OpacityKey.Frame <= FollowingKey.Frame)
                {
                    FollowingKey = OpacityKey;
                }
            }

            // The first segment also supplies the opacity before its first key.
            if (PreviousKey == null)
            {
                PreviousKey = NextKey;
                NextKey = FollowingKey;
            }

            Opacity = 1;
            if (PreviousKey == null)
            {
                return false;
            }

            float Percent = PreviousKey.Percent;
            if (NextKey != null)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                Percent = MathHelper.Lerp(PreviousKey.Percent, NextKey.Percent, Progress);
            }

            Opacity = Math.Clamp(Percent * 0.01f, 0, 1);
            return true;
        }

        public Vector3 GetObjectPosition(string ObjectName, Vector3 InitialPosition, float Frame)
        {
            return SampleVectorKeys(ListPosition, ObjectName, InitialPosition, Frame);
        }

        public Vector3 GetObjectScale(string ObjectName, Vector3 InitialScale, float Frame)
        {
            return SampleVectorKeys(ListScale, ObjectName, InitialScale, Frame);
        }

        private static Vector3 SampleVectorKeys(List<SceneVectorKey> ListKey, string ObjectName, Vector3 InitialCoordinates, float Frame)
        {
            SceneVectorKey PreviousKey = null;
            SceneVectorKey NextKey = null;
            foreach (SceneVectorKey TransformKey in ListKey)
            {
                if (TransformKey.ObjectName != ObjectName)
                {
                    continue;
                }

                if (TransformKey.Frame <= Frame)
                {
                    if (PreviousKey == null || TransformKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = TransformKey;
                    }
                }
                else if (NextKey == null || TransformKey.Frame <= NextKey.Frame)
                {
                    NextKey = TransformKey;
                }
            }

            return InterpolateVectorKeys(PreviousKey, NextKey, InitialCoordinates, Frame);
        }

        public static Vector3 InterpolateVectorKeys(SceneVectorKey PreviousKey, SceneVectorKey NextKey, Vector3 InitialCoordinates, float Frame)
        {
            if (PreviousKey == null)
            {
                return InitialCoordinates;
            }

            Vector3 PreviousCoordinates = ReadVector(PreviousKey.Coordinates, InitialCoordinates);
            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = SceneKeyEasing.GetProgress(NextKey.Easing, (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame));
                return Vector3.Lerp(PreviousCoordinates, ReadVector(NextKey.Coordinates, InitialCoordinates), Progress);
            }

            return PreviousCoordinates;
        }

        public static Vector3 ReadVector(string Coordinates, Vector3 DefaultCoordinates)
        {
            string[] ArrayComponent = Coordinates.Split(',');
            if (ArrayComponent.Length == 3 && float.TryParse(ArrayComponent[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float X)
                && float.TryParse(ArrayComponent[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float Y)
                && float.TryParse(ArrayComponent[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float Z))
            {
                return new Vector3(X, Y, Z);
            }

            return DefaultCoordinates;
        }

        public static string WriteVector(Vector3 Coordinates)
        {
            return FormattableString.Invariant($"{Coordinates.X}, {Coordinates.Y}, {Coordinates.Z}");
        }

        public Quaternion GetObjectRotation(string ObjectName, Quaternion InitialRotation, float Frame)
        {
            SceneRotation PreviousKey = null;
            SceneRotation NextKey = null;
            foreach (SceneRotation RotationKey in ListRotation)
            {
                if (RotationKey.ObjectName != ObjectName)
                {
                    continue;
                }

                if (RotationKey.Frame <= Frame)
                {
                    if (PreviousKey == null || RotationKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = RotationKey;
                    }
                }
                else if (NextKey == null || RotationKey.Frame <= NextKey.Frame)
                {
                    NextKey = RotationKey;
                }
            }

            return InterpolateRotation(PreviousKey, NextKey, InitialRotation, Frame);
        }

        public static Quaternion InterpolateRotation(SceneRotation PreviousKey, SceneRotation NextKey, Quaternion InitialRotation, float Frame)
        {
            if (PreviousKey == null)
            {
                return InitialRotation;
            }

            Quaternion Facing = PreviousKey.GetOrientation();
            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = SceneKeyEasing.GetProgress(NextKey.Easing, (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame));
                return Quaternion.Slerp(Facing, NextKey.GetOrientation(), Progress);
            }

            return Facing;
        }

        public SceneCameraCut GetCameraCut(float Frame)
        {
            SceneCameraCut ActiveCut = null;
            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                if (CameraCut.Frame <= Frame && (ActiveCut == null || CameraCut.Frame >= ActiveCut.Frame))
                {
                    ActiveCut = CameraCut;
                }
            }

            return ActiveCut;
        }

        public Vector3 GetCameraPosition(string CameraName, float Frame)
        {
            return SampleVectorKeys(ListCameraPosition, CameraName, DefaultCameraPosition, Frame);
        }

        public Vector3 GetCameraTarget(string CameraName, float Frame)
        {
            return SampleVectorKeys(ListCameraTarget, CameraName, DefaultCameraTarget, Frame);
        }

        public float GetCameraFieldOfView(string CameraName, float Frame)
        {
            SceneCameraLens PreviousKey = null;
            SceneCameraLens NextKey = null;
            foreach (SceneCameraLens LensKey in ListCameraLens)
            {
                if (LensKey.CameraName != CameraName)
                {
                    continue;
                }

                if (LensKey.Frame <= Frame)
                {
                    if (PreviousKey == null || LensKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = LensKey;
                    }
                }
                else if (NextKey == null || LensKey.Frame <= NextKey.Frame)
                {
                    NextKey = LensKey;
                }
            }

            return InterpolateCameraValue(PreviousKey, NextKey, DefaultFieldOfView, Frame);
        }

        public static float InterpolateCameraValue(SceneCameraValueKey PreviousKey, SceneCameraValueKey NextKey, float InitialValue, float Frame)
        {
            if (PreviousKey == null)
            {
                return InitialValue;
            }

            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = SceneKeyEasing.GetProgress(NextKey.Easing, (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame));
                return MathHelper.Lerp(PreviousKey.GetValue(), NextKey.GetValue(), Progress);
            }

            return PreviousKey.GetValue();
        }
    }

    public sealed class SceneModel : SceneEvent
    {
        private int _Frame;
        private string _Name = "Model";
        private string _ModelPath = "";
        private string _PositionText = "0, 0, 0";
        private float _Scale = 1f;
        private float _Yaw = 0f;
        private string _IdleClip = "";
        private string _ParentModelName = "";
        private int _ParentNodeIndex = -1;

        private string _LightingGroup = "Characters";
        private bool _UseStoryPlayerModel;
        private float _StoryPlayerModelScale = 1f;

        public SceneModel()
            : base("Model")
        {
        }

        public Quaternion GetPlacedRotation()
        {
            return Quaternion.CreateFromAxisAngle(Vector3.Up, MathHelper.ToRadians(_Yaw));
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            ModelPath = BR.ReadString();
            PositionText = BR.ReadString();
            Scale = BR.ReadSingle();
            Yaw = BR.ReadSingle();
            IdleClip = BR.ReadString();
            LightingGroup = BR.ReadString();
            UseStoryPlayerModel = BR.ReadBoolean();
            StoryPlayerModelScale = BR.ReadSingle();
            ParentModelName = BR.ReadString();
            ParentNodeIndex = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(ModelPath);
            BW.Write(PositionText);
            BW.Write(Scale);
            BW.Write(Yaw);
            BW.Write(IdleClip);
            BW.Write(LightingGroup);
            BW.Write(UseStoryPlayerModel);
            BW.Write(StoryPlayerModelScale);
            BW.Write(ParentModelName);
            BW.Write(ParentNodeIndex);
        }

        public override SceneEvent Copy()
        {
            return new SceneModel();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListModel.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Use the current story player's stage model. Model Path is used when the player's model is unavailable.")]
        [DefaultValue(false)]
        public bool UseStoryPlayerModel
        {
            get
            {
                return _UseStoryPlayerModel;
            }
            set
            {
                _UseStoryPlayerModel = value;
            }
        }

        [Category("Scene")]
        [Description("Additional scale applied to the story player's model so it fits the scene's units.")]
        [DefaultValue(1f)]
        public float StoryPlayerModelScale
        {
            get
            {
                return _StoryPlayerModelScale;
            }
            set
            {
                _StoryPlayerModelScale = value;
            }
        }

        [Category("Scene")]
        [Description("Name used to select this model in a motion cue.")]
        [DefaultValue("Model")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Content-relative path to the stage model.")]
        [DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = string.Empty;
                if (value != null)
                {
                    _ModelPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Position in the scene as X, Y, Z.")]
        [DefaultValue("0, 0, 0")]
        public string PositionText
        {
            get
            {
                return _PositionText;
            }
            set
            {
                _PositionText = string.Empty;
                if (value != null)
                {
                    _PositionText = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Uniform scale of the model.")]
        [DefaultValue(1f)]
        public float Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
            }
        }

        [Category("Scene")]
        [Description("Model rotation around the vertical axis, in degrees.")]
        [DefaultValue(0f)]
        public float Yaw
        {
            get
            {
                return _Yaw;
            }
            set
            {
                _Yaw = value;
            }
        }

        [Category("Attachment")]
        [Description("Name of the Stage model this model follows. Its position, rotation and scale are relative to the parent.")]
        [DefaultValue("")]
        public string ParentModelName
        {
            get
            {
                return _ParentModelName;
            }
            set
            {
                _ParentModelName = string.Empty;
                if (value != null)
                {
                    _ParentModelName = value;
                }
            }
        }

        [Category("Attachment")]
        [Description("Zero-based glTF node on the parent model. Use -1 for the parent model origin.")]
        [DefaultValue(-1)]
        public int ParentNodeIndex
        {
            get
            {
                return _ParentNodeIndex;
            }
            set
            {
                _ParentNodeIndex = value;
            }
        }

        [Category("Scene")]
        [Description("Optional model animation that loops outside motion cues.")]
        [DefaultValue("")]
        public string IdleClip
        {
            get
            {
                return _IdleClip;
            }
            set
            {
                _IdleClip = string.Empty;
                if (value != null)
                {
                    _IdleClip = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Name of the lighting group for this stage model.")]
        [DefaultValue("Characters")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        [Browsable(false)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        #endregion
    }

    public sealed class SceneCameraCut : SceneEvent
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        // Saved beside the change, see SceneCameraDissolve.
        private int _DissolveFrames;

        public SceneCameraCut()
            : base("CameraCut")
        {
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraCut();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraCut.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which this camera takes over.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the camera to put on screen.")]
        [DefaultValue("Camera 1")]
        public string CameraName
        {
            get
            {
                return _CameraName;
            }
            set
            {
                _CameraName = value;
                if (_CameraName == null)
                {
                    _CameraName = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames the last picture of the previous camera takes to fade out over this one. 0 cuts straight to this camera.")]
        [DefaultValue(0)]
        public int DissolveFrames
        {
            get
            {
                return _DissolveFrames;
            }
            set
            {
                _DissolveFrames = Math.Max(0, value);
            }
        }

        #endregion
    }

    public sealed class SceneCameraLens : SceneCameraValueKey
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        private float _FieldOfView = 45f;
        private bool _Cut;

        public SceneCameraLens()
            : base("CameraLens")
        {
        }

        public override float GetValue()
        {
            return _FieldOfView;
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            return new Vector4(Motion.GetCameraFieldOfView(_CameraName, StoryFrame), 0, 0, 0);
        }

        public override SceneMovingKey CreateKeyTo(Vector4 Pose)
        {
            SceneCameraLens CreatedKey = new SceneCameraLens();
            CreatedKey.CameraName = _CameraName;
            CreatedKey.FieldOfView = Pose.X;
            return CreatedKey;
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
            FieldOfView = BR.ReadSingle();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
            BW.Write(FieldOfView);
            BW.Write(Cut);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraLens();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraLens.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the lens reaches this field of view.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the camera whose lens this key controls.")]
        [DefaultValue("Camera 1")]
        public override string CameraName
        {
            get
            {
                return _CameraName;
            }
            set
            {
                _CameraName = value;
                if (_CameraName == null)
                {
                    _CameraName = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Vertical field of view in degrees.")]
        [DefaultValue(45f)]
        public float FieldOfView
        {
            get
            {
                return _FieldOfView;
            }
            set
            {
                _FieldOfView = value;
            }
        }

        [Category("Scene")]
        [Description("Set the field of view immediately instead of interpolating from the previous key.")]
        [DefaultValue(false)]
        public override bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public abstract class SceneVectorKey : SceneMovingKey
    {
        private int _Frame;
        private string _ObjectName = "";
        private string _Coordinates = "";
        private bool _Cut;

        protected SceneVectorKey(string SceneEventType)
            : base(SceneEventType)
        {
        }

        public override string GetMovedName()
        {
            return _ObjectName;
        }

        public override SceneMovingKey CreateKeyTo(Vector4 Pose)
        {
            SceneVectorKey CreatedKey = (SceneVectorKey)Copy();
            CreatedKey.ObjectName = _ObjectName;
            CreatedKey.Coordinates = CinematicScene.WriteVector(new Vector3(Pose.X, Pose.Y, Pose.Z));
            return CreatedKey;
        }

        public override Vector3 GetChange(Vector4 StartPose, Vector4 EndPose)
        {
            return new Vector3(EndPose.X - StartPose.X, EndPose.Y - StartPose.Y, EndPose.Z - StartPose.Z);
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            Coordinates = BR.ReadString();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(Coordinates);
            BW.Write(Cut);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the object reaches these coordinates.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model or .pea instance.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("X, Y, Z position or scale values, separated by commas.")]
        [DefaultValue("")]
        public string Coordinates
        {
            get
            {
                return _Coordinates;
            }
            set
            {
                _Coordinates = string.Empty;
                if (value != null)
                {
                    _Coordinates = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Apply this key immediately instead of interpolating from the previous key.")]
        [DefaultValue(false)]
        public override bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public sealed class SceneCameraPositionKey : SceneVectorKey
    {
        public SceneCameraPositionKey()
            : base("CameraPosition")
        {
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            return new Vector4(Motion.GetCameraPosition(ObjectName, StoryFrame), 0);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraPositionKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraPosition.Add(this);
        }
    }

    public sealed class SceneCameraTargetKey : SceneVectorKey
    {
        public SceneCameraTargetKey()
            : base("CameraTarget")
        {
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            return new Vector4(Motion.GetCameraTarget(ObjectName, StoryFrame), 0);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraTargetKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraTarget.Add(this);
        }
    }

    public sealed class ScenePositionKey : SceneVectorKey
    {
        public ScenePositionKey()
            : base("Position")
        {
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            Vector3 PlacedPosition = new Vector3(float.NaN);
            SceneModel Placement = Motion.GetPlacement(ObjectName);
            if (Placement != null)
            {
                PlacedPosition = CinematicScene.ReadVector(Placement.PositionText, Vector3.Zero);
            }

            return new Vector4(Motion.GetObjectPosition(ObjectName, PlacedPosition, StoryFrame), 0);
        }

        public override SceneEvent Copy()
        {
            return new ScenePositionKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListPosition.Add(this);
        }
    }

    public sealed class SceneScaleKey : SceneVectorKey
    {
        public SceneScaleKey()
            : base("Scale")
        {
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            Vector3 PlacedScale = new Vector3(float.NaN);
            SceneModel Placement = Motion.GetPlacement(ObjectName);
            if (Placement != null)
            {
                PlacedScale = new Vector3(Placement.Scale);
            }

            return new Vector4(Motion.GetObjectScale(ObjectName, PlacedScale, StoryFrame), 0);
        }

        public override SceneEvent Copy()
        {
            return new SceneScaleKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListScale.Add(this);
        }
    }

    public sealed class SceneModelClip : SceneEvent
    {
        private int _Frame = 0;
        private string _ModelName = "";
        private int _EndFrame = -1;
        private string _Clip = "";

        private int _BlendFrames = 0;
        private bool _Loop = true;
        private float _Speed = 1;
        private float _ClipStartFrame = 0;
        private bool _HoldDuringBlend = false;

        public SceneModelClip()
            : base("ModelClip")
        {
        }

        /// <summary>
        /// Whether the clip plays another way than from its start at its normal speed.
        /// </summary>
        public bool HasTiming()
        {
            return Speed != 1 || ClipStartFrame != 0 || HoldDuringBlend;
        }

        /// <summary>
        /// The frame of the clip, at its normal speed, shown once that many frames have passed since the cue.
        /// </summary>
        public float GetClipFrame(float ElapsedFrames)
        {
            float PlayedFrames = ElapsedFrames;
            if (HoldDuringBlend)
            {
                PlayedFrames = Math.Max(0, ElapsedFrames - BlendFrames);
            }

            return ClipStartFrame + PlayedFrames * Speed;
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            EndFrame = BR.ReadInt32();
            Clip = BR.ReadString();
            BlendFrames = BR.ReadInt32();
            Loop = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(EndFrame);
            BW.Write(Clip);
            BW.Write(BlendFrames);
            BW.Write(Loop);
        }

        public override SceneEvent Copy()
        {
            return new SceneModelClip();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListModelClip.Add(this);
        }

        /// <summary>
        /// The same clip on other frames.
        /// </summary>
        public SceneModelClip CopyTo(int CopyFrame, int CopyEndFrame)
        {
            SceneModelClip CopiedClip = new SceneModelClip();
            CopiedClip.Frame = CopyFrame;
            CopiedClip.EndFrame = CopyEndFrame;
            CopiedClip.ModelName = ModelName;
            CopiedClip.Clip = Clip;
            CopiedClip.BlendFrames = BlendFrames;
            CopiedClip.Loop = Loop;
            CopiedClip.Speed = Speed;
            CopiedClip.ClipStartFrame = ClipStartFrame;
            CopiedClip.HoldDuringBlend = HoldDuringBlend;
            return CopiedClip;
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the model placed on the Stage track.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frame to return to idle. Use -1 to keep this clip until another clip starts.")]
        [DefaultValue(-1)]
        public int EndFrame
        {
            get
            {
                return _EndFrame;
            }
            set
            {
                _EndFrame = value;
            }
        }

        [Category("Scene")]
        [Description("Animation clip in the selected glTF model. Leave empty to return to idle.")]
        [DefaultValue("")]
        public string Clip
        {
            get
            {
                return _Clip;
            }
            set
            {
                _Clip = string.Empty;
                if (value != null)
                {
                    _Clip = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames spent blending from the previous animation into this clip.")]
        [DefaultValue(0)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = value;
            }
        }

        [Category("Scene")]
        [Description("Repeat the clip. A non-looping clip holds its final pose.")]
        [DefaultValue(true)]
        public bool Loop
        {
            get
            {
                return _Loop;
            }
            set
            {
                _Loop = value;
            }
        }

        [Category("Scene")]
        [Description("How fast the clip plays. 1 is its normal speed, 0.5 plays it at half speed and 0 holds its first pose.")]
        [DefaultValue(1f)]
        public float Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("Frame of the clip to start from, counted at its normal speed. 0 plays it from its start.")]
        [DefaultValue(0f)]
        public float ClipStartFrame
        {
            get
            {
                return _ClipStartFrame;
            }
            set
            {
                _ClipStartFrame = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("Keep the clip on its first pose while blending into it. It starts moving once the blend ends.")]
        [DefaultValue(false)]
        public bool HoldDuringBlend
        {
            get
            {
                return _HoldDuringBlend;
            }
            set
            {
                _HoldDuringBlend = value;
            }
        }

        #endregion
    }

    public sealed class SceneRotation : SceneMovingKey
    {
        private const double SmallestFrontLength = 0.0001;
        private int _Frame;
        private string _ObjectName = "";
        private float _Yaw;
        private float _Pitch;
        private float _Roll;
        private bool _Cut;

        public SceneRotation()
            : base("Rotation")
        {
        }

        public Quaternion GetOrientation()
        {
            return Quaternion.CreateFromYawPitchRoll(MathHelper.ToRadians(_Yaw), MathHelper.ToRadians(_Pitch), MathHelper.ToRadians(_Roll));
        }

        public void SetOrientation(Quaternion Orientation)
        {
            Matrix Axes = Matrix.CreateFromQuaternion(Orientation);
            double FrontLength = Math.Sqrt(Axes.M31 * Axes.M31 + Axes.M33 * Axes.M33);
            _Pitch = MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(-Axes.M32, FrontLength)));
            if (FrontLength < SmallestFrontLength)
            {
                // Facing straight up or down, the yaw and the roll turn around the same axis.
                _Yaw = MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(-Axes.M13, Axes.M11)));
                _Roll = 0;
                return;
            }

            _Yaw = MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(Axes.M31, Axes.M33)));
            _Roll = MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(Axes.M12, Axes.M22)));
        }

        public override string GetMovedName()
        {
            return _ObjectName;
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            Quaternion PlacedRotation = new Quaternion(float.NaN, float.NaN, float.NaN, float.NaN);
            SceneModel Placement = Motion.GetPlacement(_ObjectName);
            if (Placement != null)
            {
                PlacedRotation = Placement.GetPlacedRotation();
            }

            return Motion.GetObjectRotation(_ObjectName, PlacedRotation, StoryFrame).ToVector4();
        }

        public override SceneMovingKey CreateKeyTo(Vector4 Pose)
        {
            SceneRotation CreatedKey = new SceneRotation();
            CreatedKey.ObjectName = _ObjectName;
            CreatedKey.SetOrientation(new Quaternion(Pose));
            return CreatedKey;
        }

        public override Vector3 GetChange(Vector4 StartPose, Vector4 EndPose)
        {
            return SceneRotationTrack.GetTurn(new Quaternion(StartPose), new Quaternion(EndPose));
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            Yaw = BR.ReadSingle();
            Pitch = BR.ReadSingle();
            Roll = BR.ReadSingle();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(Yaw);
            BW.Write(Pitch);
            BW.Write(Roll);
            BW.Write(Cut);
        }

        public override SceneEvent Copy()
        {
            return new SceneRotation();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListRotation.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the model reaches this orientation.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model or .pea instance.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Turn left or right around the vertical axis, in degrees.")]
        [DefaultValue(0f)]
        public float Yaw
        {
            get
            {
                return _Yaw;
            }
            set
            {
                _Yaw = value;
            }
        }

        [Category("Scene")]
        [Description("Tilt forward or back, in degrees.")]
        [DefaultValue(0f)]
        public float Pitch
        {
            get
            {
                return _Pitch;
            }
            set
            {
                _Pitch = value;
            }
        }

        [Category("Scene")]
        [Description("Tilt sideways, in degrees.")]
        [DefaultValue(0f)]
        public float Roll
        {
            get
            {
                return _Roll;
            }
            set
            {
                _Roll = value;
            }
        }

        [Category("Scene")]
        [Description("Switch to this orientation immediately instead of turning from the previous key.")]
        [DefaultValue(false)]
        public override bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public sealed class SceneAnimation : SceneEvent
    {
        private int _Frame = 0;
        private string _Name = "";
        private int _StopFrame = -1;
        private string _AnimationPath = "";
        private string _PositionText = "0, 0, 0";
        private string _LightingGroup = "";
        // The cue of the scene file this one was copied from; null for that cue itself.
        private SceneAnimation WrittenCue;

        public SceneAnimation()
            : base("Animation")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            StopFrame = BR.ReadInt32();
            AnimationPath = BR.ReadString();
            PositionText = BR.ReadString();
            LightingGroup = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(StopFrame);
            BW.Write(AnimationPath);
            BW.Write(PositionText);
            BW.Write(LightingGroup);
        }

        public override SceneEvent Copy()
        {
            return new SceneAnimation();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListAnimation.Add(this);
        }

        /// <summary>
        /// The same animation on other frames.
        /// </summary>
        public SceneAnimation CopyTo(int CopyFrame, int CopyStopFrame)
        {
            SceneAnimation CopiedAnimation = new SceneAnimation();
            CopiedAnimation.WrittenCue = GetWrittenCue();
            CopiedAnimation.Frame = CopyFrame;
            CopiedAnimation.StopFrame = CopyStopFrame;
            CopiedAnimation.Name = Name;
            CopiedAnimation.AnimationPath = AnimationPath;
            CopiedAnimation.PositionText = PositionText;
            CopiedAnimation.LightingGroup = LightingGroup;
            return CopiedAnimation;
        }

        /// <summary>
        /// The cue of the scene file this one plays: itself, unless an answer moved it.
        /// </summary>
        public SceneAnimation GetWrittenCue()
        {
            if (WrittenCue != null)
            {
                return WrittenCue;
            }

            return this;
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of this animation instance for Position, Rotation and Scale keys.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Scene")]
        [Description("First frame where this instance is hidden and silent. Use -1 to play the full clip.")]
        [DefaultValue(-1)]
        public int StopFrame
        {
            get
            {
                return _StopFrame;
            }
            set
            {
                _StopFrame = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative path to the animation file.")]
        [DefaultValue("")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = string.Empty;
                if (value != null)
                {
                    _AnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Position in the scene as X, Y, Z.")]
        [DefaultValue("0, 0, 0")]
        public string PositionText
        {
            get
            {
                return _PositionText;
            }
            set
            {
                _PositionText = string.Empty;
                if (value != null)
                {
                    _PositionText = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Lighting group whose lights shade this animation's models.")]
        [DefaultValue("")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneTexture : SceneEvent
    {
        private int _Frame = 0;
        private string _ModelName = "";
        private string _Material = "";
        private string _TexturePath = "";

        public SceneTexture()
            : base("Texture")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Material = BR.ReadString();
            TexturePath = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Material);
            BW.Write(TexturePath);
        }

        public override SceneEvent Copy()
        {
            return new SceneTexture();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListTexture.Add(this);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneTexture CopyTo(int CopyFrame)
        {
            SceneTexture CopiedTexture = new SceneTexture();
            CopiedTexture.Frame = CopyFrame;
            CopiedTexture.ModelName = ModelName;
            CopiedTexture.Material = Material;
            CopiedTexture.TexturePath = TexturePath;
            return CopiedTexture;
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the cue takes effect.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Stage model that receives the texture.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("GlTF material name or zero-based material index.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = string.Empty;
                if (value != null)
                {
                    _Material = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Texture asset under Content, without extension. Clear the path to restore the model texture.")]
        [DefaultValue("")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = string.Empty;
                if (value != null)
                {
                    _TexturePath = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneLight : SceneEvent
    {
        public enum Hours { Always, Day, Night }

        // The group of the characters a game world lends to the scene. Without a light for it, or for their own name, they keep those of their world.
        public const string WorldCharactersGroup = "World Characters";
        // The group of the scenery and the sky of the game world.
        public const string WorldGroup = "World";

        private int _Frame = 0;
        private string _LightingGroup = "Characters";
        private bool _Enabled = true;
        private string _Ambient = "0.6, 0.6, 0.6";
        private string _Direction = "0, 1, 0";
        private string _Color = "0.4, 0.4, 0.4";

        private string _FillDirection = "0, 1, 0";
        private string _FillColor = "0, 0, 0";
        private int _BlendFrames;
        private Hours _Hour = Hours.Always;

        public SceneLight()
            : base("Light")
        {
        }

        public override void Load(BinaryReader BR)
        {
            LightingGroup = BR.ReadString();
            Enabled = BR.ReadBoolean();
            Ambient = BR.ReadString();
            Direction = BR.ReadString();
            Color = BR.ReadString();
            FillDirection = BR.ReadString();
            FillColor = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(LightingGroup);
            BW.Write(Enabled);
            BW.Write(Ambient);
            BW.Write(Direction);
            BW.Write(Color);
            BW.Write(FillDirection);
            BW.Write(FillColor);
        }

        public override SceneEvent Copy()
        {
            SceneLight CopiedLight = new SceneLight();
            CopiedLight._BlendFrames = _BlendFrames;
            CopiedLight._Hour = _Hour;
            return CopiedLight;
        }

        /// <summary>
        /// Lights as another cue does, on its own frame and for its own group.
        /// </summary>
        public void TakeLight(SceneLight OtherLight)
        {
            _Enabled = OtherLight._Enabled;
            _Ambient = OtherLight._Ambient;
            _Direction = OtherLight._Direction;
            _Color = OtherLight._Color;
            _FillDirection = OtherLight._FillDirection;
            _FillColor = OtherLight._FillColor;
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListLight.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the cue takes effect.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Lighting group such as Map or Characters. Use Effects for models inside .pea clips. In a game world, use World Characters, the name one of them has in the scene, or World for the scenery and the sky.")]
        [DefaultValue("Characters")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames the light takes to change from the one before it in its group. 0 changes it at once.")]
        [DefaultValue(0)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("When the light counts: always, or only by day or at night. With one of each on the same frame, the game goes from one to the other as its sun rises and sets.")]
        [DefaultValue(Hours.Always)]
        public Hours Hour
        {
            get
            {
                return _Hour;
            }
            set
            {
                _Hour = value;
            }
        }

        [Category("Scene")]
        [Description("Apply this group lighting. Turn off to restore unlit rendering.")]
        [DefaultValue(true)]
        public bool Enabled
        {
            get
            {
                return _Enabled;
            }
            set
            {
                _Enabled = value;
            }
        }

        [Category("Scene")]
        [Description("Ambient red, green and blue intensity.")]
        [DefaultValue("0.6, 0.6, 0.6")]
        public string Ambient
        {
            get
            {
                return _Ambient;
            }
            set
            {
                _Ambient = string.Empty;
                if (value != null)
                {
                    _Ambient = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Direction toward the light as X, Y, Z.")]
        [DefaultValue("0, 1, 0")]
        public string Direction
        {
            get
            {
                return _Direction;
            }
            set
            {
                _Direction = string.Empty;
                if (value != null)
                {
                    _Direction = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Directional red, green and blue intensity.")]
        [DefaultValue("0.4, 0.4, 0.4")]
        public string Color
        {
            get
            {
                return _Color;
            }
            set
            {
                _Color = string.Empty;
                if (value != null)
                {
                    _Color = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Direction toward the second light as X, Y, Z.")]
        [DefaultValue("0, 1, 0")]
        public string FillDirection
        {
            get
            {
                return _FillDirection;
            }
            set
            {
                _FillDirection = string.Empty;
                if (value != null)
                {
                    _FillDirection = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Second directional light red, green and blue intensity.")]
        [DefaultValue("0, 0, 0")]
        public string FillColor
        {
            get
            {
                return _FillColor;
            }
            set
            {
                _FillColor = string.Empty;
                if (value != null)
                {
                    _FillColor = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneDialogue : SceneEvent
    {
        private int _Frame = 0;
        private int _Duration = 120;
        private bool _WaitForConfirm = true;
        private string _ConfirmSoundPath = "";
        private float _ConfirmSoundVolume = 1f;
        private string _BoxAnimationPath = "";
        private int _RevealFramesPerCharacter = 2;
        private int _OpeningDelay = 0;
        public readonly List<SceneDialoguePage> ListPage;
        // What the player can answer once the last page is read; empty when the dialogue asks nothing.
        public readonly List<SceneAnswer> ListAnswer;

        public SceneDialogue()
            : base("Dialogue")
        {
            ListPage = new List<SceneDialoguePage>();
            ListAnswer = new List<SceneAnswer>();
        }

        private SceneDialogue(List<SceneDialoguePage> ListPage, List<SceneAnswer> ListAnswer)
            : base("Dialogue")
        {
            this.ListPage = ListPage;
            this.ListAnswer = ListAnswer;
        }

        /// <summary>
        /// Whether the scene has answers to go on with once the dialogue is read.
        /// </summary>
        public bool AsksChoice()
        {
            return WaitForConfirm && ListAnswer.Count > 0;
        }

        /// <summary>
        /// The answers that can be given after those given so far, those remembered from the scenes played before, and what the game says:
        /// those the player chooses from, or the only one the scene takes by itself.
        /// With none, the scene goes on as if the dialogue asked nothing.
        /// </summary>
        public List<SceneAnswer> GetOfferedAnswers(List<SceneGivenAnswer> ListGivenAnswer, SceneStory Story)
        {
            List<SceneAnswer> ListOfferedAnswer = new List<SceneAnswer>();
            if (!AsksChoice())
            {
                return ListOfferedAnswer;
            }

            foreach (SceneAnswer DialogueAnswer in ListAnswer)
            {
                if (!DialogueAnswer.IsOffered(ListGivenAnswer, Story))
                {
                    continue;
                }

                if (DialogueAnswer.Automatic)
                {
                    ListOfferedAnswer.Clear();
                    ListOfferedAnswer.Add(DialogueAnswer);
                    break;
                }

                ListOfferedAnswer.Add(DialogueAnswer);
            }

            return ListOfferedAnswer;
        }

        /// <summary>
        /// Whether the dialogue only decides what comes next: it says nothing, and the scene takes each of its answers by itself. The player never sees it.
        /// </summary>
        public bool OnlyDecides()
        {
            if (!AsksChoice())
            {
                return false;
            }

            foreach (SceneAnswer DialogueAnswer in ListAnswer)
            {
                if (!DialogueAnswer.Automatic)
                {
                    return false;
                }
            }

            foreach (SceneDialoguePage DialoguePage in ListPage)
            {
                if (DialoguePage.Text.Length > 0 || DialoguePage.VoicePath.Length > 0 || DialoguePage.HasMotion())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether some answers given before can leave the dialogue with none to offer.
        /// </summary>
        public bool CanOfferNothing()
        {
            foreach (SceneAnswer DialogueAnswer in ListAnswer)
            {
                if (DialogueAnswer.Condition == SceneAnswer.Conditions.Always)
                {
                    return false;
                }
            }

            return ListAnswer.Count > 0;
        }

        /// <summary>
        /// The same dialogue on another frame, with the same pages and answers.
        /// </summary>
        public SceneDialogue CopyTo(int CopyFrame)
        {
            SceneDialogue CopiedDialogue = new SceneDialogue(ListPage, ListAnswer);
            CopiedDialogue.Frame = CopyFrame;
            CopiedDialogue.Duration = Duration;
            CopiedDialogue.WaitForConfirm = WaitForConfirm;
            CopiedDialogue.ConfirmSoundPath = ConfirmSoundPath;
            CopiedDialogue.ConfirmSoundVolume = ConfirmSoundVolume;
            CopiedDialogue.BoxAnimationPath = BoxAnimationPath;
            CopiedDialogue.RevealFramesPerCharacter = RevealFramesPerCharacter;
            CopiedDialogue.OpeningDelay = OpeningDelay;
            return CopiedDialogue;
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            WaitForConfirm = BR.ReadBoolean();
            ConfirmSoundPath = BR.ReadString();
            ConfirmSoundVolume = BR.ReadSingle();
            BoxAnimationPath = BR.ReadString();
            RevealFramesPerCharacter = BR.ReadInt32();
            OpeningDelay = BR.ReadInt32();
            int PageCount = BR.ReadInt32();
            for (int P = 0; P < PageCount; P++)
            {
                SceneDialoguePage LoadedPage = new SceneDialoguePage();
                LoadedPage.Text = BR.ReadString();
                LoadedPage.VoicePath = BR.ReadString();
                LoadedPage.Speaker = BR.ReadString();
                LoadedPage.PortraitAnimationPath = BR.ReadString();
                LoadedPage.SpeakerSource = Enum.Parse<SceneDialoguePage.SpeakerSources>(BR.ReadString());
                LoadedPage.VoiceDelay = BR.ReadInt32();
                LoadedPage.VoiceVolume = BR.ReadSingle();
                ListPage.Add(LoadedPage);
            }
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(WaitForConfirm);
            BW.Write(ConfirmSoundPath);
            BW.Write(ConfirmSoundVolume);
            BW.Write(BoxAnimationPath);
            BW.Write(RevealFramesPerCharacter);
            BW.Write(OpeningDelay);
            BW.Write(ListPage.Count);
            foreach (SceneDialoguePage SavedPage in ListPage)
            {
                BW.Write(SavedPage.Text);
                BW.Write(SavedPage.VoicePath);
                BW.Write(SavedPage.Speaker);
                BW.Write(SavedPage.PortraitAnimationPath);
                BW.Write(SavedPage.SpeakerSource.ToString());
                BW.Write(SavedPage.VoiceDelay);
                BW.Write(SavedPage.VoiceVolume);
            }
        }

        public override SceneEvent Copy()
        {
            return new SceneDialogue();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListDialogue.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Length on the timeline in frames. Timed dialogue shares this time between the pages.")]
        [DefaultValue(120)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Pause the scene while the player reads and advances through the pages.")]
        [DefaultValue(true)]
        public bool WaitForConfirm
        {
            get
            {
                return _WaitForConfirm;
            }
            set
            {
                _WaitForConfirm = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.SFXSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Sound played when confirm reveals text, advances a page, or closes this dialogue.")]
        [DefaultValue("")]
        public string ConfirmSoundPath
        {
            get
            {
                return _ConfirmSoundPath;
            }
            set
            {
                _ConfirmSoundPath = string.Empty;
                if (value != null)
                {
                    _ConfirmSoundPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Volume of the dialogue confirmation sound.")]
        [DefaultValue(1f)]
        public float ConfirmSoundVolume
        {
            get
            {
                return _ConfirmSoundVolume;
            }
            set
            {
                _ConfirmSoundVolume = Math.Clamp(value, 0f, 1f);
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative .pea animation that draws the dialog box. Its timelines show the current page.")]
        [DefaultValue("")]
        public string BoxAnimationPath
        {
            get
            {
                return _BoxAnimationPath;
            }
            set
            {
                _BoxAnimationPath = string.Empty;
                if (value != null)
                {
                    _BoxAnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames each character of a page takes to appear. A Dialogue Text Speed track on the box replaces it.")]
        [DefaultValue(2)]
        public int RevealFramesPerCharacter
        {
            get
            {
                return _RevealFramesPerCharacter;
            }
            set
            {
                _RevealFramesPerCharacter = Math.Max(1, value);
            }
        }

        [Category("Scene")]
        [Description("Frames a waiting dialogue holds after it opens before its text appears and confirm is read.")]
        [DefaultValue(0)]
        public int OpeningDelay
        {
            get
            {
                return _OpeningDelay;
            }
            set
            {
                _OpeningDelay = Math.Max(0, value);
            }
        }

        #endregion
    }

    public sealed class SceneDialoguePage
    {
        public enum SpeakerSources { FixedName, StoryPlayer }
        public enum Expressions
        {
            Neutral,
            Smiling,
            Happy,
            Sad,
            Worried,
            Angry,
            Surprised,
            Serious,
            Gentle,
            Laughing,
            Delighted,
            Annoyed,
            Furious,
            Tense,
            Scared,
            Weary,
            Disappointed,
            Crying,
            Hurt,
            Asleep
        }

        private SpeakerSources _SpeakerSource;
        private Expressions _Expression;
        private string _Text = "";
        private string _VoicePath = "";
        private string _Speaker = "";
        private string _PortraitAnimationPath = "";
        private int _VoiceDelay;
        private float _VoiceVolume = 1f;
        // The camera and object keys played while this page is shown, counted from the moment it appears; null when the page has no timeline.
        public CinematicScene Motion;

        public bool HasMotion()
        {
            return Motion != null && Motion.GetMotionEvents().Count > 0;
        }

        public string GetSpeakerName(string StoryPlayerName)
        {
            if (_SpeakerSource == SpeakerSources.StoryPlayer)
            {
                return StoryPlayerName;
            }

            return _Speaker;
        }

        #region Properties

        [Category("Scene")]
        [Description("Use a fixed speaker or the current story player's name and portrait. The page portrait is used when the player has no portrait animation.")]
        [DefaultValue(SpeakerSources.FixedName)]
        public SpeakerSources SpeakerSource
        {
            get
            {
                return _SpeakerSource;
            }
            set
            {
                _SpeakerSource = value;
            }
        }

        [Category("Scene")]
        [Description("Name shown above the subtitle when the speaker source is Fixed Name.")]
        [DefaultValue("")]
        public string Speaker
        {
            get
            {
                return _Speaker;
            }
            set
            {
                _Speaker = string.Empty;
                if (value != null)
                {
                    _Speaker = value;
                }
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative .pea animation of the speaker's portrait, played for the whole page.")]
        [DefaultValue("")]
        public string PortraitAnimationPath
        {
            get
            {
                return _PortraitAnimationPath;
            }
            set
            {
                _PortraitAnimationPath = string.Empty;
                if (value != null)
                {
                    _PortraitAnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Face the speaker takes with this page and keeps until its next one. It shows on a character of the game world whose model has a face that moves.")]
        [DefaultValue(Expressions.Neutral)]
        public Expressions Expression
        {
            get
            {
                return _Expression;
            }
            set
            {
                _Expression = value;
            }
        }

        [Category("Scene")]
        [Description("Subtitle displayed on this page.")]
        [DefaultValue("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = string.Empty;
                if (value != null)
                {
                    _Text = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Optional content-relative voice clip for this page.")]
        [DefaultValue("")]
        public string VoicePath
        {
            get
            {
                return _VoicePath;
            }
            set
            {
                _VoicePath = string.Empty;
                if (value != null)
                {
                    _VoicePath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Dialogue frames to wait before playing the voice.")]
        [DefaultValue(0)]
        public int VoiceDelay
        {
            get
            {
                return _VoiceDelay;
            }
            set
            {
                _VoiceDelay = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("Volume of the page voice.")]
        [DefaultValue(1f)]
        public float VoiceVolume
        {
            get
            {
                return _VoiceVolume;
            }
            set
            {
                _VoiceVolume = Math.Clamp(value, 0f, 1f);
            }
        }

        #endregion
    }
}
