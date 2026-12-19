using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character an event script loads (NPCUnit, or the scene SceneData): its model, where it stands and how it is turned, the motion it
    /// plays, at the cfg's speed or the one an action sequence gives (motion_speed), the texture animations shown, and the colour added to its
    /// light and its alpha (ambient_offset, _SET_NPC_AMBIENT). Action sequences (DungeonActionSequence) move it and give it its motions. Scripts number motions from the cfg's KEY_START (FirstMotion), such as 300 for the motions an
    /// event pack adds to Toan; on a town map the main character keeps the numbers below that from its own model (SetBaseMotions). A motion loops
    /// from its first key to its last unless it plays once, in which case it holds its last frame. A new motion is blended into over ten frames (CCharacter::Step, SetMotionEX) unless it restarts.
    /// </summary>
    public class DungeonEventCharacter
    {
        /// <summary>
        /// How much of a new motion each frame of a blend adds (CommandMOTION_END sets 0.1 for every cfg character).
        /// </summary>
        private const float BlendStep = 0.1f;

        /// <summary>
        /// Motions 1 and 2 are blended into at the frame as far through them as the motion left was (NextMotionTime_GET_EX), two frames on.
        /// </summary>
        private const int FirstPhaseMatchedMotion = 1;
        private const int LastPhaseMatchedMotion = 2;
        private const float PhaseMatchedFrameShift = 2f;

        /// <summary>
        /// motion_speed and ambient_offset[3] when unset.
        /// </summary>
        public const float NoMotionSpeed = -1f;
        public const float ShadowDrop = 12.8f;
        public const float NoAmbientAlpha = -1f;
        public const float OpaqueAmbientAlpha = 128f;

        /// <summary>
        /// The action sequence lets a next motion go when it is less than its step and this from its end (CActionSeq::Play).
        /// </summary>
        private const float MotionEndMargin = 0.01f;
        private const float FrameRoundUp = 0.999f;

        public readonly DungeonEventModel Definition;
        public readonly CharacterModel Model;

        public Vector3 Position;

        /// <summary>
        /// Radians about X, then Y, then Z, as the game's frames turn.
        /// </summary>
        public Vector3 Rotation;

        /// <summary>
        /// _SET_NPC_SCALE.
        /// </summary>
        public Vector3 Scale;
        public bool IsDrawn;

        /// <summary>
        /// _INIT_BEE: every frame hidden (draw_on 0, which _END_BEE leaves so) and the swarm drawn on them while the script names the character.
        /// </summary>
        public bool IsModelHidden;
        public DungeonBeeSwarm BeeSwarm;

        /// <summary>
        /// EdEventInfo.npc_shadow_draw: on when loaded, _NPC_DRAW_SHADOW switches it. The shadow is drawn while the character is drawn too.
        /// </summary>
        public bool IsShadowDrawn;

        /// <summary>
        /// _SYNC_CHARA_CHARA: the character whose frame it hangs from (SetReference), its place and turn then counting from that frame, or null.
        /// </summary>
        public DungeonEventCharacter Parent;
        public string ParentNode;

        /// <summary>
        /// _NPC_STOP: the character's motion holds.
        /// </summary>
        public bool IsStopped;

        /// <summary>
        /// The frames _OBJ_DRAW hid, with what hangs from them.
        /// </summary>
        public readonly List<string> ListHiddenNode;

        /// <summary>
        /// The turns object animations put on its frames through handles (_HOBJ_CHARA, then _OBJ_ANIME on the turn, as SetRotType(2)), by
        /// frame name; set on its model while it is posed and drawn.
        /// </summary>
        public readonly Dictionary<string, Vector3> DicNodeTurn;

        /// <summary>
        /// The speed a frame its motions play at instead of the cfg's, when above 0 (SetMotionSpeed; -1 keeps the cfg's).
        /// </summary>
        public float MotionSpeed;

        /// <summary>
        /// ambient_offset: added to the light's ambient colour, on the 0 to 255 scale, and the alpha (128 opaque) when not negative.
        /// </summary>
        public Vector3 AmbientOffset;
        public float AmbientAlpha;

        /// <summary>
        /// The texture animations an action sequence turned on (TexAnimeOn), by number.
        /// </summary>
        public readonly List<int> ListTextureAnimation;

        /// <summary>
        /// The main character's own motions under those of the cfg loaded onto it, and the model that plays them (null when it has none).
        /// </summary>
        private DungeonEventModel BaseDefinition;
        private CharacterModel BaseModel;
        private bool IsBaseMotion;

        private int Motion;
        private float Frame;
        private bool PlaysOnce;
        private bool IsRestartPending;
        private bool _IsMotionDone;

        /// <summary>
        /// The motion the model last stepped (playing_no). While a blend runs, the pose goes from the motion left, held at a whole frame,
        /// toward the frame the new motion will start on.
        /// </summary>
        private int PlayingMotion;
        private bool IsBlending;
        private float Blend;
        private int BlendFromMotion;
        private float BlendFromFrame;
        private float NextFrame;

        public DungeonEventCharacter(DungeonEventModel Definition, CharacterModel Model)
        {
            this.Definition = Definition;
            this.Model = Model;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            IsDrawn = true;
            IsModelHidden = false;
            BeeSwarm = null;
            IsShadowDrawn = true;
            IsStopped = false;
            ListHiddenNode = new List<string>();
            DicNodeTurn = new Dictionary<string, Vector3>();
            ListTextureAnimation = new List<int>();
            Scale = Vector3.One;
            Parent = null;
            ParentNode = string.Empty;
            BaseDefinition = null;
            BaseModel = null;
            IsBaseMotion = false;
            MotionSpeed = NoMotionSpeed;
            AmbientOffset = Vector3.Zero;
            AmbientAlpha = NoAmbientAlpha;
            Motion = 0;
            Frame = GetMotionStart(0);
            PlaysOnce = false;
            IsRestartPending = false;
            _IsMotionDone = false;
            PlayingMotion = 0;
            IsBlending = false;
            Blend = 0f;
            BlendFromMotion = 0;
            BlendFromFrame = Frame;
            NextFrame = Frame;
        }

        /// <summary>
        /// The cfg whose motion plays: the character's own, or the main character's under it.
        /// </summary>
        public DungeonEventModel ActiveDefinition
        {
            get
            {
                if (IsBaseMotion)
                {
                    return BaseDefinition;
                }

                return Definition;
            }
        }

        /// <summary>
        /// The model posed and drawn: its own, or the main character's while one of its own motions plays. Both have the same frames.
        /// </summary>
        public CharacterModel ActiveModel
        {
            get
            {
                if (IsBaseMotion)
                {
                    return BaseModel;
                }

                return Model;
            }
        }

        /// <summary>
        /// A motion played once has reached its last frame.
        /// </summary>
        public bool IsMotionDone
        {
            get
            {
                return _IsMotionDone;
            }
        }

        public Matrix World
        {
            get
            {
                Matrix Local = Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
                if (Parent == null || Parent.ActiveModel == null)
                {
                    return Local;
                }

                Parent.Pose();
                return Local * Parent.GetNodeWorld(ParentNode);
            }
        }

        /// <summary>
        /// SetMotion: the next step blends into a new motion; the same motion only changes whether it loops, unless Restarts starts it again
        /// at its first key without a blend (flag 4).
        /// </summary>
        public void SetMotion(int NewMotion, bool NewPlaysOnce, bool Restarts)
        {
            bool NewIsBaseMotion = BaseDefinition != null && NewMotion < Definition.FirstMotion;
            if (NewIsBaseMotion)
            {
                NewMotion -= BaseDefinition.FirstMotion;
            }
            else
            {
                NewMotion -= Definition.FirstMotion;
            }

            if (NewIsBaseMotion != IsBaseMotion)
            {
                //The other model starts the motion at its first key: the two models do not blend.
                IsBaseMotion = NewIsBaseMotion;
                Motion = NewMotion;
                PlayingMotion = NewMotion;
                IsBlending = false;
                Frame = GetMotionStart(NewMotion);
                NextFrame = Frame;
                _IsMotionDone = false;
            }
            else if (NewMotion != Motion || Restarts)
            {
                Motion = NewMotion;
                _IsMotionDone = false;
            }

            if (Restarts)
            {
                IsRestartPending = true;
            }

            PlaysOnce = NewPlaysOnce;
        }

        /// <summary>
        /// motion_no: the number the scripts give the motion playing.
        /// </summary>
        public int PlayingMotionNumber
        {
            get
            {
                return Motion + ActiveDefinition.FirstMotion;
            }
        }

        /// <summary>
        /// GetNowTime: the motion's frame.
        /// </summary>
        public float CurrentFrame
        {
            get
            {
                return Frame;
            }
        }

        /// <summary>
        /// Whether the motion is past its start and less than its cfg step and 0.01 from its end (CActionSeq::Play, NTSC).
        /// </summary>
        public bool IsOneFrameFromEnd()
        {
            if (Motion < 0 || Motion >= ActiveDefinition.ListMotion.Count)
            {
                return false;
            }

            MonsterMotion ActiveMotion = ActiveDefinition.ListMotion[Motion];
            return Frame < ActiveMotion.End && Frame > ActiveMotion.Start && ActiveMotion.End - ActiveMotion.Speed - MotionEndMargin <= Frame;
        }

        /// <summary>
        /// The frame rounded up to a whole one, as the action sequence leaves a next motion (state.time = (int)(0.999 + time)).
        /// </summary>
        public void RoundFrameUp()
        {
            Frame = (int)(FrameRoundUp + Frame);
        }

        /// <summary>
        /// TexAnimeOn and TexAnimeOff.
        /// </summary>
        public void SetTextureAnimation(int Animation, bool IsEnabled)
        {
            ListTextureAnimation.Remove(Animation);
            if (IsEnabled)
            {
                ListTextureAnimation.Add(Animation);
            }
        }

        /// <summary>
        /// ClearTexAnime.
        /// </summary>
        public void ClearTextureAnimations()
        {
            ListTextureAnimation.Clear();
        }

        /// <summary>
        /// One tick of the motion at its speed (CCharacter::Step, SetMotionEX): a changed motion blends in over ten ticks while time holds,
        /// then starts; a playing one loops back over its keys, or stops on its last frame when played once.
        /// </summary>
        public void Step()
        {
            if (IsStopped || Motion < 0 || Motion >= ActiveDefinition.ListMotion.Count)
            {
                return;
            }

            MonsterMotion ActiveMotion = ActiveDefinition.ListMotion[Motion];
            if (Motion != PlayingMotion)
            {
                NextFrame = GetNextFrame();
            }

            float ActiveBlendStep = BlendStep;
            if (IsRestartPending)
            {
                IsRestartPending = false;
                ActiveBlendStep = 1f;
                Frame = ActiveMotion.Start;
                NextFrame = ActiveMotion.Start;
            }

            if (Motion != PlayingMotion || IsBlending)
            {
                if (!IsBlending)
                {
                    Blend = 0f;
                    BlendFromMotion = PlayingMotion;
                    BlendFromFrame = (float)Math.Floor(Frame);
                }

                IsBlending = true;
                Blend += ActiveBlendStep;
                PlayingMotion = Motion;

                if (Blend >= 1f)
                {
                    Frame = NextFrame;
                    Blend = 0f;
                    IsBlending = false;
                }

                return;
            }

            if (ActiveMotion.End <= ActiveMotion.Start || ActiveMotion.Speed <= 0f)
            {
                return;
            }

            float Speed = ActiveMotion.Speed;
            if (MotionSpeed > 0f)
            {
                Speed = MotionSpeed;
            }

            Frame += Speed;
            if (Frame < ActiveMotion.End)
            {
                return;
            }

            if (PlaysOnce)
            {
                Frame = ActiveMotion.End;
                _IsMotionDone = true;
            }
            else
            {
                Frame -= ActiveMotion.End - ActiveMotion.Start;
            }
        }

        /// <summary>
        /// CCharacter::DrawShadow: the shadow frame stands at the character's own place, turn and scale (not those of a frame it hangs from),
        /// its plane 12.8 below.
        /// </summary>
        public Matrix ShadowWorld
        {
            get
            {
                return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// Poses the model at the motion's frame, before its nodes are read or it is drawn.
        /// </summary>
        public void Pose()
        {
            CharacterModel PosedModel = ActiveModel;
            if (PosedModel != null)
            {
                foreach (KeyValuePair<string, Vector3> ActiveTurn in DicNodeTurn)
                {
                    PosedModel.SetNodeTurn(ActiveTurn.Key, ActiveTurn.Value);
                }
            }

            Pose(PosedModel);
        }

        /// <summary>
        /// The main character's own motions (CCharacter's first motion set, chara/c01d.chr on a town map): a cfg loaded onto it adds its keys
        /// from KEY_START as another set, and numbers under it still play the main character's, such as 5 and 6, the item get. Without
        /// its model those motions still run, unseen.
        /// </summary>
        public void SetBaseMotions(DungeonEventModel NewBaseDefinition, CharacterModel NewBaseModel)
        {
            if (NewBaseDefinition == null)
            {
                return;
            }

            BaseDefinition = NewBaseDefinition;
            BaseModel = NewBaseModel;
        }

        /// <summary>
        /// Poses a model of the character, its own or its shadow (ShadowStep plays the shadow's motion of the same number), at the motion's frame.
        /// </summary>
        public void Pose(CharacterModel PosedModel)
        {
            if (PosedModel == null || Motion < 0 || Motion >= ActiveDefinition.ListMotion.Count)
            {
                return;
            }

            if (IsBlending && BlendFromMotion >= 0 && BlendFromMotion < ActiveDefinition.ListMotion.Count)
            {
                PosedModel.PoseBlend(BlendFromMotion, ActiveDefinition.ListMotion[BlendFromMotion].GetSeconds(BlendFromFrame),
                    Motion, ActiveDefinition.ListMotion[Motion].GetSeconds(NextFrame), Blend);
                return;
            }

            float Seconds = ActiveDefinition.ListMotion[Motion].GetSeconds(Frame);
            float Duration = PosedModel.GetMotionDuration(Motion);
            if (Seconds > Duration)
            {
                Seconds = Duration;
            }

            PosedModel.Pose(Motion, Seconds, false);
        }

        /// <summary>
        /// The field of view its motion's camera keys give now (MOTION_KEY_CAMERA_FOV), in radians, or CharacterModel.NoFieldOfView.
        /// </summary>
        public float GetCameraFieldOfView()
        {
            CharacterModel PosedModel = ActiveModel;
            if (PosedModel == null || Motion < 0 || Motion >= ActiveDefinition.ListMotion.Count)
            {
                return CharacterModel.NoFieldOfView;
            }

            float MotionFrame = Frame;
            if (IsBlending)
            {
                MotionFrame = NextFrame;
            }

            return PosedModel.GetCameraFieldOfView(Motion, ActiveDefinition.ListMotion[Motion].GetSeconds(MotionFrame));
        }

        /// <summary>
        /// Whether its motion drives the event camera (SetMotionCamera with MOTION_KEY_CAMERA_POSITION and TARGET keys): the model has the camera
        /// frame the keys were exported to and its motion runs.
        /// </summary>
        public bool HasMotionCamera(string CameraNodeName)
        {
            CharacterModel PosedModel = ActiveModel;
            return PosedModel != null && !IsStopped && Motion >= 0 && Motion < ActiveDefinition.ListMotion.Count && PosedModel.HasNode(CameraNodeName);
        }

        /// <summary>
        /// The world matrix of a frame of the posed model; its own place for no frame or one the model lacks (SearchFrame failing).
        /// </summary>
        public Matrix GetNodeWorld(string NodeName)
        {
            CharacterModel PosedModel = ActiveModel;
            if (NodeName.Length == 0 || PosedModel == null || !PosedModel.HasNode(NodeName))
            {
                return World;
            }

            return PosedModel.GetNodeMatrix(NodeName) * World;
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            CharacterModel DrawnModel = ActiveModel;
            if (DrawnModel == null || !IsDrawn || IsModelHidden)
            {
                return;
            }

            Matrix CharacterWorld = World;
            float Alpha = 1f;
            if (AmbientAlpha >= 0f)
            {
                Alpha = Math.Min(AmbientAlpha / OpaqueAmbientAlpha, 1f);
            }

            if (Alpha <= 0f)
            {
                return;
            }

            Pose();
            DrawnModel.SetHiddenNodes(ListHiddenNode);
            DrawnModel.SetLighting(Lighting, Lighting.Ambient + AmbientOffset, CharacterWorld);
            DrawnModel.Draw(g, gameTime, ModelEffect, View, Projection, CharacterWorld, Alpha);
            DrawnModel.SetUnlit();
            DrawnModel.ShowAllNodes();
            foreach (string TurnedNode in DicNodeTurn.Keys)
            {
                DrawnModel.ClearNodeTurn(TurnedNode);
            }
        }

        /// <summary>
        /// The frame a changed motion starts on once blended into: its first key, or for motions 1 and 2 the frame as far through it as the
        /// motion left was, two frames on (CCharacter::Step, NextMotionTime_GET_EX).
        /// </summary>
        private float GetNextFrame()
        {
            MonsterMotion NewMotion = ActiveDefinition.ListMotion[Motion];
            bool IsPhaseMatched = Motion >= FirstPhaseMatchedMotion && Motion <= LastPhaseMatchedMotion;
            if (!IsPhaseMatched || PlayingMotion < 0 || PlayingMotion >= ActiveDefinition.ListMotion.Count)
            {
                return NewMotion.Start;
            }

            MonsterMotion LeftMotion = ActiveDefinition.ListMotion[PlayingMotion];
            float Progress = (Frame - LeftMotion.Start) / (LeftMotion.End - LeftMotion.Start);
            int PhaseFrame = (int)(NewMotion.Start + Progress * (NewMotion.End - NewMotion.Start));
            PhaseFrame = Math.Max(Math.Min(PhaseFrame, NewMotion.End), NewMotion.Start);
            return PhaseFrame + PhaseMatchedFrameShift;
        }

        private float GetMotionStart(int StartedMotion)
        {
            if (StartedMotion < 0 || StartedMotion >= ActiveDefinition.ListMotion.Count)
            {
                return 0f;
            }

            return ActiveDefinition.ListMotion[StartedMotion].Start;
        }
    }
}
