using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What an open game answers to a SceneViewRequest: whether it shows the scene, who plays in it and where the scene is now. The picture comes after it.
    /// </summary>
    public sealed class SceneViewAnswer
    {
        // GettingReady: the people of the scene end what they were doing. Nothing follows it or a refusal but the message.
        public enum States { Refused, GettingReady, Shown }

        public readonly States State;
        // Why the game refuses, or where it shows the scene.
        public readonly string Message;
        // A SceneViewCast. It stays the same until the game takes the scene again.
        public readonly byte[] ArrayCastByte;
        public readonly bool IsPlaying;
        // The scene it went on to at its end, which stops it; empty while it is in the asked one. The frame below is then one of that other scene.
        public readonly string NextScenePath;
        public readonly int Frame;
        // The timeline of the asked scene this frame belongs to, counted as in the request, which finds it again, and its own frame there; -1 in another scene.
        // The way the game went can be shorter than the one the workbench shows: a button pressed at once ends its time.
        public readonly int TimelineIndex;
        public readonly int TimelineFrame;
        public readonly int PageIndex;
        public readonly int PageFrame;
        public readonly bool WaitingForConfirm;
        public readonly bool ChoosingAnswer;
        public readonly string PendingSignal;
        // The dialogue whose page waits for the player and the last answer given, counted as in the request, which finds them again; -1 for none.
        public readonly int DialogueIndex;
        public readonly int ChosenAnswerIndex;
        // The QTE the player has to do, counted in the same way, how many times the button was pressed, and the share of it that is done; -1 when there is none.
        public readonly int PromptIndex;
        public readonly int PromptPressCount;
        public readonly float PromptShare;
        // The nodes of each character of the cast, as its body stands now.
        public readonly List<Matrix[]> ListBodyPose;

        public SceneViewAnswer(States State, string Message)
        {
            this.State = State;
            this.Message = Message;
            ArrayCastByte = Array.Empty<byte>();
            NextScenePath = string.Empty;
            PendingSignal = string.Empty;
            TimelineIndex = -1;
            DialogueIndex = -1;
            ChosenAnswerIndex = -1;
            PromptIndex = -1;
            ListBodyPose = new List<Matrix[]>();
        }

        // ListCharacter: those of the cast, in the same order; empty when the game lends none. AskedScene: the one read from the request.
        public SceneViewAnswer(string PlaceName, byte[] ArrayCastByte, List<CinematicWorldCharacter> ListCharacter, CinematicPlayback Playback, CinematicScene AskedScene, bool IsPlaying)
        {
            State = States.Shown;
            Message = PlaceName;
            this.ArrayCastByte = ArrayCastByte;
            this.IsPlaying = IsPlaying;
            NextScenePath = Playback.PlayingScenePath;
            Frame = Playback.Frame;
            SceneRoutePart PlayedPart = Playback.PlayingRoute.GetRoutePart(Frame);
            TimelineIndex = AskedScene.GetAllTimelines().IndexOf(PlayedPart.Timeline);
            TimelineFrame = PlayedPart.GetTimelineFrame(Frame);
            PageFrame = Playback.PageFrame;
            WaitingForConfirm = Playback.WaitingForConfirm;
            ChoosingAnswer = Playback.ChoosingAnswer;
            PendingSignal = Playback.PendingSignal;
            DialogueIndex = -1;
            SceneDialoguePage WaitingPage = Playback.WaitingPage;
            if (WaitingPage != null)
            {
                List<SceneDialogue> ListDialogue = AskedScene.GetAllDialogues();
                for (int D = 0; D < ListDialogue.Count && DialogueIndex < 0; D++)
                {
                    PageIndex = ListDialogue[D].ListPage.IndexOf(WaitingPage);
                    if (PageIndex >= 0)
                    {
                        DialogueIndex = D;
                    }
                }
            }

            ChosenAnswerIndex = AskedScene.GetAllAnswers().IndexOf(Playback.ChosenAnswer);
            PromptIndex = -1;
            if (Playback.AskedPrompt != null)
            {
                PromptPressCount = Playback.PromptProgress.PressCount;
                PromptShare = Playback.PromptProgress.GetShare();
                // The played one is on another frame, but has the same answers.
                List<SceneButtonPrompt> ListPrompt = AskedScene.GetAllButtonPrompts();
                for (int P = 0; P < ListPrompt.Count; P++)
                {
                    if (ListPrompt[P].ListAnswer == Playback.AskedPrompt.ListAnswer)
                    {
                        PromptIndex = P;
                    }
                }
            }

            ListBodyPose = new List<Matrix[]>();
            foreach (CinematicWorldCharacter LentCharacter in ListCharacter)
            {
                IPosedModel Body = LentCharacter.Model;
                Matrix[] ArrayNodeTransform = new Matrix[Body.GetAttachedNodes(new List<string>()).Count];
                for (int N = 0; N < ArrayNodeTransform.Length; N++)
                {
                    ArrayNodeTransform[N] = Body.GetNodeModelTransform(N);
                }

                ListBodyPose.Add(ArrayNodeTransform);
            }
        }

        public SceneViewAnswer(BinaryReader BR)
        {
            State = Enum.GetValues<States>()[BR.ReadByte()];
            Message = BR.ReadString();
            ArrayCastByte = BR.ReadBytes(BR.ReadInt32());
            IsPlaying = BR.ReadBoolean();
            NextScenePath = BR.ReadString();
            Frame = BR.ReadInt32();
            TimelineIndex = BR.ReadInt32();
            TimelineFrame = BR.ReadInt32();
            PageIndex = BR.ReadInt32();
            PageFrame = BR.ReadInt32();
            WaitingForConfirm = BR.ReadBoolean();
            ChoosingAnswer = BR.ReadBoolean();
            PendingSignal = BR.ReadString();
            DialogueIndex = BR.ReadInt32();
            ChosenAnswerIndex = BR.ReadInt32();
            PromptIndex = BR.ReadInt32();
            PromptPressCount = BR.ReadInt32();
            PromptShare = BR.ReadSingle();
            ListBodyPose = new List<Matrix[]>();
            int BodyCount = BR.ReadInt32();
            for (int B = 0; B < BodyCount; B++)
            {
                Matrix[] ArrayNodeTransform = new Matrix[BR.ReadInt32()];
                for (int N = 0; N < ArrayNodeTransform.Length; N++)
                {
                    ArrayNodeTransform[N] = ReadTransform(BR);
                }

                ListBodyPose.Add(ArrayNodeTransform);
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(State));
            BW.Write(Message);
            BW.Write(ArrayCastByte.Length);
            BW.Write(ArrayCastByte);
            BW.Write(IsPlaying);
            BW.Write(NextScenePath);
            BW.Write(Frame);
            BW.Write(TimelineIndex);
            BW.Write(TimelineFrame);
            BW.Write(PageIndex);
            BW.Write(PageFrame);
            BW.Write(WaitingForConfirm);
            BW.Write(ChoosingAnswer);
            BW.Write(PendingSignal);
            BW.Write(DialogueIndex);
            BW.Write(ChosenAnswerIndex);
            BW.Write(PromptIndex);
            BW.Write(PromptPressCount);
            BW.Write(PromptShare);
            BW.Write(ListBodyPose.Count);
            foreach (Matrix[] ArrayNodeTransform in ListBodyPose)
            {
                BW.Write(ArrayNodeTransform.Length);
                foreach (Matrix NodeTransform in ArrayNodeTransform)
                {
                    WriteTransform(BW, NodeTransform);
                }
            }
        }

        // The last column of a node's transform is always 0, 0, 0, 1.
        private static Matrix ReadTransform(BinaryReader BR)
        {
            Matrix NodeTransform = Matrix.Identity;
            NodeTransform.Right = SceneViewRequest.ReadVector(BR);
            NodeTransform.Up = SceneViewRequest.ReadVector(BR);
            NodeTransform.Backward = SceneViewRequest.ReadVector(BR);
            NodeTransform.Translation = SceneViewRequest.ReadVector(BR);
            return NodeTransform;
        }

        private static void WriteTransform(BinaryWriter BW, Matrix NodeTransform)
        {
            SceneViewRequest.WriteVector(BW, NodeTransform.Right);
            SceneViewRequest.WriteVector(BW, NodeTransform.Up);
            SceneViewRequest.WriteVector(BW, NodeTransform.Backward);
            SceneViewRequest.WriteVector(BW, NodeTransform.Translation);
        }
    }
}
