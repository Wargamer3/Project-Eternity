using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What the Scene Workbench asks an open game: the scene as it is being edited, the answers it is shown through, and the frame to show in the world or how its
    /// playing goes on. The game answers each request with a SceneViewAnswer and the picture it drew.
    /// </summary>
    public sealed class SceneViewRequest
    {
        // Show holds the scene on the frame and Play plays it from there. The others only count while it plays: KeepPlaying changes nothing, Confirm goes on past the
        // page or the signal it waits on, ChooseAnswer gives an answer, and PressButton presses the button the scene asks for.
        public enum Orders { Show, Play, KeepPlaying, Confirm, ChooseAnswer, PressButton }

        // Where a game that shows edited scenes listens, on the computer it runs on.
        public const int GamePort = 8095;
        public const string GamePath = "/scene/view";

        // From the content folder, whether the file already holds this scene or not.
        public readonly string ScenePath;
        public readonly byte[] ArraySceneByte;
        // Those of the scene when these bytes were written; empty in the request a game reads.
        private readonly List<SceneAnswer> ListSceneAnswer;
        private readonly List<SceneDialogue> ListSceneDialogue;
        private readonly List<SceneButtonPrompt> ListScenePrompt;
        private readonly List<CinematicScene> ListSceneTimeline;
        public Orders Order;
        // The names of the answers the player is supposed to have given in other scenes.
        public readonly List<string> ListStoryAnswer;
        // What the game is supposed to say yes to.
        public readonly List<string> ListTrueFact;
        // The answers the scene is shown through and the one the workbench has open, counted among all those of the scene; -1 for none.
        private readonly List<int> ListShownAnswerIndex;
        private int OpenAnswerIndex;
        // The dialogue whose page the frame belongs to, counted among all those of the scene; -1 when the frame is one of the scene.
        private int DialogueIndex;
        public int PageIndex { get; private set; }
        public int Frame { get; private set; }
        // The one to give, counted among those offered.
        public int GivenAnswerIndex;
        // The view of the workbench; null to look through the camera of the scene.
        public SceneCameraPose FreeCamera;

        public SceneViewRequest(string ScenePath, CinematicScene Scene)
        {
            this.ScenePath = ScenePath;
            ArraySceneByte = SceneSnapshot.Write(Scene);
            ListSceneAnswer = Scene.GetAllAnswers();
            ListSceneDialogue = Scene.GetAllDialogues();
            ListScenePrompt = Scene.GetAllButtonPrompts();
            ListSceneTimeline = Scene.GetAllTimelines();
            Order = Orders.Show;
            ListStoryAnswer = new List<string>();
            ListTrueFact = new List<string>();
            ListShownAnswerIndex = new List<int>();
            OpenAnswerIndex = -1;
            DialogueIndex = -1;
        }

        public SceneViewRequest(byte[] ArrayRequestByte)
        {
            using BinaryReader BR = new BinaryReader(new MemoryStream(ArrayRequestByte));
            ScenePath = BR.ReadString();
            ArraySceneByte = BR.ReadBytes(BR.ReadInt32());
            ListSceneAnswer = new List<SceneAnswer>();
            ListSceneDialogue = new List<SceneDialogue>();
            ListScenePrompt = new List<SceneButtonPrompt>();
            ListSceneTimeline = new List<CinematicScene>();
            Order = Enum.GetValues<Orders>()[BR.ReadByte()];
            ListStoryAnswer = ReadNames(BR);
            ListTrueFact = ReadNames(BR);

            ListShownAnswerIndex = new List<int>();
            int ShownAnswerCount = BR.ReadInt32();
            for (int A = 0; A < ShownAnswerCount; A++)
            {
                ListShownAnswerIndex.Add(BR.ReadInt32());
            }

            OpenAnswerIndex = BR.ReadInt32();
            DialogueIndex = BR.ReadInt32();
            PageIndex = BR.ReadInt32();
            Frame = BR.ReadInt32();
            GivenAnswerIndex = BR.ReadInt32();
            if (BR.ReadBoolean())
            {
                Vector3 CameraPosition = ReadVector(BR);
                Vector3 CameraTarget = ReadVector(BR);
                float FieldOfView = BR.ReadSingle();
                FreeCamera = new SceneCameraPose(CameraPosition, CameraTarget, FieldOfView, BR.ReadSingle());
            }
        }

        public byte[] Write()
        {
            using MemoryStream RequestStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(RequestStream);
            BW.Write(ScenePath);
            BW.Write(ArraySceneByte.Length);
            BW.Write(ArraySceneByte);
            BW.Write(Convert.ToByte(Order));
            WriteNames(BW, ListStoryAnswer);
            WriteNames(BW, ListTrueFact);

            BW.Write(ListShownAnswerIndex.Count);
            foreach (int ShownAnswerIndex in ListShownAnswerIndex)
            {
                BW.Write(ShownAnswerIndex);
            }

            BW.Write(OpenAnswerIndex);
            BW.Write(DialogueIndex);
            BW.Write(PageIndex);
            BW.Write(Frame);
            BW.Write(GivenAnswerIndex);
            BW.Write(FreeCamera != null);
            if (FreeCamera != null)
            {
                WriteVector(BW, FreeCamera.Position);
                WriteVector(BW, FreeCamera.Target);
                BW.Write(FreeCamera.FieldOfView);
                BW.Write(FreeCamera.Roll);
            }

            BW.Flush();
            return RequestStream.ToArray();
        }

        private static List<string> ReadNames(BinaryReader BR)
        {
            List<string> ListName = new List<string>();
            int NameCount = BR.ReadInt32();
            for (int N = 0; N < NameCount; N++)
            {
                ListName.Add(BR.ReadString());
            }

            return ListName;
        }

        private static void WriteNames(BinaryWriter BW, List<string> ListName)
        {
            BW.Write(ListName.Count);
            foreach (string Name in ListName)
            {
                BW.Write(Name);
            }
        }

        public static Vector3 ReadVector(BinaryReader BR)
        {
            float X = BR.ReadSingle();
            float Y = BR.ReadSingle();
            return new Vector3(X, Y, BR.ReadSingle());
        }

        public static void WriteVector(BinaryWriter BW, Vector3 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
        }

        public bool HoldsSameScene(SceneViewRequest OtherRequest)
        {
            return ScenePath == OtherRequest.ScenePath && ArraySceneByte.AsSpan().SequenceEqual(OtherRequest.ArraySceneByte);
        }

        /// <summary>
        /// The answers the scene is shown through and the open one, which can be null. Those given to the scene since are left out.
        /// </summary>
        public void SetAnswers(HashSet<SceneAnswer> SetShownAnswer, SceneAnswer OpenAnswer)
        {
            ListShownAnswerIndex.Clear();
            for (int A = 0; A < ListSceneAnswer.Count; A++)
            {
                if (SetShownAnswer.Contains(ListSceneAnswer[A]))
                {
                    ListShownAnswerIndex.Add(A);
                }
            }

            OpenAnswerIndex = ListSceneAnswer.IndexOf(OpenAnswer);
        }

        /// <summary>
        /// The same answers in the scene read from the bytes.
        /// </summary>
        public HashSet<SceneAnswer> GetShownAnswers(CinematicScene ReadScene)
        {
            List<SceneAnswer> ListReadAnswer = ReadScene.GetAllAnswers();
            HashSet<SceneAnswer> SetShownAnswer = new HashSet<SceneAnswer>();
            foreach (int ShownAnswerIndex in ListShownAnswerIndex)
            {
                SetShownAnswer.Add(ListReadAnswer[ShownAnswerIndex]);
            }

            return SetShownAnswer;
        }

        /// <summary>
        /// Null while no answer is open.
        /// </summary>
        public SceneAnswer GetOpenAnswer(CinematicScene ReadScene)
        {
            if (OpenAnswerIndex < 0)
            {
                return null;
            }

            return ReadScene.GetAllAnswers()[OpenAnswerIndex];
        }

        /// <summary>
        /// A frame of a page of a dialogue, or one of the scene when PageDialogue is null.
        /// </summary>
        public void SetFrame(SceneDialogue PageDialogue, int PageIndex, int Frame)
        {
            DialogueIndex = ListSceneDialogue.IndexOf(PageDialogue);
            this.PageIndex = PageIndex;
            this.Frame = Frame;
        }

        /// <summary>
        /// The dialogue whose page is on screen in what the game answered to this request; null while no page waits for the player.
        /// </summary>
        public SceneDialogue GetWaitingDialogue(SceneViewAnswer GameAnswer)
        {
            if (GameAnswer.DialogueIndex < 0)
            {
                return null;
            }

            return ListSceneDialogue[GameAnswer.DialogueIndex];
        }

        /// <summary>
        /// The answer last given to the scene in what the game answered to this request; null before the first one.
        /// </summary>
        public SceneAnswer GetChosenAnswer(SceneViewAnswer GameAnswer)
        {
            if (GameAnswer.ChosenAnswerIndex < 0)
            {
                return null;
            }

            return ListSceneAnswer[GameAnswer.ChosenAnswerIndex];
        }

        /// <summary>
        /// The button the player has to press in what the game answered to this request; null when there is none.
        /// </summary>
        public SceneButtonPrompt GetAskedPrompt(SceneViewAnswer GameAnswer)
        {
            if (GameAnswer.PromptIndex < 0)
            {
                return null;
            }

            return ListScenePrompt[GameAnswer.PromptIndex];
        }

        /// <summary>
        /// The frame the game is on in what it answered to this request, counted along a route of the scene; -1 when that route doesn't go through it.
        /// </summary>
        public int GetRouteFrame(SceneViewAnswer GameAnswer, CinematicScene Route)
        {
            if (GameAnswer.TimelineIndex < 0)
            {
                return -1;
            }

            return Route.GetRouteFrame(ListSceneTimeline[GameAnswer.TimelineIndex], GameAnswer.TimelineFrame);
        }

        /// <summary>
        /// The dialogue whose page the frame belongs to; null when the frame is one of the scene.
        /// </summary>
        public SceneDialogue GetDialogue(CinematicScene ReadScene)
        {
            if (DialogueIndex < 0)
            {
                return null;
            }

            return ReadScene.GetAllDialogues()[DialogueIndex];
        }
    }
}
