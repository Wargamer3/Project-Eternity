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
        /// How much of a new motion each frame of a blend adds unless BlendStep is set (CommandMOTION_END sets 0.1 for every cfg character).
        /// </summary>
        private const float DefaultBlendStep = 0.1f;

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

        /// <summary>
        /// foot_sound_wait, and the distances a step is heard from (SndPlayFootSound).
        /// </summary>
        private const int FootStepWaitTicks = 5;
        private const float FootStepNear = 50f;
        private const float FootStepFar = 300f;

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

        /// <summary>
        /// What its place, turn and size count from without a Parent: a frame of a camera's pack (SetReference) or the matrix given to its first
        /// frame (SetTransMatrix), as the attract movie hangs its characters. The shadow does not follow it.
        /// </summary>
        public Matrix BaseWorld;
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
        /// motion_type.state.blend_step: how much of a new motion each frame of a blend adds.
        /// </summary>
        public float BlendStep;

        /// <summary>
        /// ambient_offset: added to the light's ambient colour, on the 0 to 255 scale, and the alpha (128 opaque) when not negative.
        /// </summary>
        public Vector3 AmbientOffset;
        public float AmbientAlpha;

        /// <summary>
        /// The texture animations a script or an action sequence turned on (TexAnimeOn), by number.
        /// </summary>
        public readonly List<int> ListTextureAnimation;
        private DungeonEventTextures Textures;

        /// <summary>
        /// The texture animations are the player's own, which go on when the character is gone.
        /// </summary>
        private bool IsTexturedAsPlayer;

        /// <summary>
        /// A scene of the scene editor gives its materials their pictures: its own stay out.
        /// </summary>
        public bool IsTexturedByScene;

        /// <summary>
        /// The point lights a script gave it (point_light); the first in range takes the scene's free fourth light while it is drawn.
        /// </summary>
        public readonly List<DungeonPointLight> ListPointLight;

        /// <summary>
        /// CCharacter's motion sets, each with the model that plays it: its own cfg's first, then those loaded onto it before, the last being
        /// the main character's own on a town map. ActiveSet is the one playing.
        /// </summary>
        private readonly List<DungeonEventModel> ListSetDefinition;
        private readonly List<CharacterModel> ListSetModel;
        private int ActiveSet;

        /// <summary>
        /// Whether its cloths stop at the height it stands at (_NPC_CLOTH_FLOOR), and the model whose cloths stepped last.
        /// </summary>
        public bool HasClothFloor;

        /// <summary>
        /// A scene of the scene editor poses it: the steps of its pose, in place of its own motion.
        /// </summary>
        public bool IsPosedByScene;
        public readonly List<EditedScenePose> ListScenePose;

        private CharacterModel ClothModel;

        /// <summary>
        /// foot_sound_id: the step sounds of the ground it stands on.
        /// </summary>
        public int FootSound;

        /// <summary>
        /// The frames its motion went through since its sounds were last played, none after a jump, and the pose an edited scene gave it then.
        /// </summary>
        private float SoundStart;
        private float SoundEnd;
        private int SoundWait;
        private int SceneSet;
        private int SceneMotion;
        private float SceneFrame;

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
            Textures = new DungeonEventTextures(Definition);
            IsTexturedAsPlayer = false;
            IsTexturedByScene = false;
            ListPointLight = new List<DungeonPointLight>();
            Scale = Vector3.One;
            BaseWorld = Matrix.Identity;
            Parent = null;
            ParentNode = string.Empty;
            IsPosedByScene = false;
            ListScenePose = new List<EditedScenePose>();
            ListSetDefinition = new List<DungeonEventModel>();
            ListSetModel = new List<CharacterModel>();
            ListSetDefinition.Add(Definition);
            ListSetModel.Add(Model);
            ActiveSet = 0;
            HasClothFloor = true;
            ClothModel = null;
            FootSound = 0;
            SoundStart = 0f;
            SoundEnd = 0f;
            SoundWait = 0;
            SceneSet = 0;
            SceneMotion = -1;
            SceneFrame = 0f;
            MotionSpeed = NoMotionSpeed;
            BlendStep = DefaultBlendStep;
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
                return ListSetDefinition[ActiveSet];
            }
        }

        /// <summary>
        /// The model posed and drawn: its own, or the main character's while one of its own motions plays. Both have the same frames.
        /// </summary>
        public CharacterModel ActiveModel
        {
            get
            {
                return ListSetModel[ActiveSet];
            }
        }

        /// <summary>
        /// The cfg whose SHADOW_MODEL is the character's shadow: the one whose motion plays, or, for a cfg of motions alone, the first of its
        /// others that has one (ReadInfo leaves the shadow_frame there). Null without any.
        /// </summary>
        public DungeonEventModel ShadowDefinition
        {
            get
            {
                if (ActiveDefinition.ShadowModelName.Length > 0)
                {
                    return ActiveDefinition;
                }

                foreach (DungeonEventModel SetDefinition in ListSetDefinition)
                {
                    if (SetDefinition.ShadowModelName.Length > 0)
                    {
                        return SetDefinition;
                    }
                }

                return null;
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
                    return Local * BaseWorld;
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
            int NewSet = FindMotionSet(NewMotion);
            NewMotion -= ListSetDefinition[NewSet].FirstMotion;

            if (NewSet != ActiveSet)
            {
                //The other model starts the motion at its first key: the two models do not blend.
                ActiveSet = NewSet;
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
        /// SetNowTime: the motion goes on from a frame of its choice.
        /// </summary>
        public void SetFrame(float NewFrame)
        {
            Frame = NewFrame;
            NextFrame = NewFrame;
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

            Textures.SetEnabled(Animation, IsEnabled);
        }

        /// <summary>
        /// Whether a texture animation plays, turned on by a script or by the cfg itself.
        /// </summary>
        public bool IsTextureAnimationPlaying(int Animation)
        {
            return Textures.IsEnabled(Animation);
        }

        /// <summary>
        /// TextureAnime, which the game calls each time it draws the character: a tick of its texture animations, its motion held or not.
        /// </summary>
        public void StepTextures()
        {
            if (IsDrawn && !IsModelHidden)
            {
                Textures.Step();
            }
        }

        /// <summary>
        /// Gives back the pictures its texture animations painted, once nothing draws it any more.
        /// </summary>
        public void ReleaseTextures()
        {
            if (!IsTexturedAsPlayer)
            {
                Textures.Release();
            }
        }

        /// <summary>
        /// The character stands for the player and plays its texture animations, where they are.
        /// </summary>
        public void UsePlayerTextures(DungeonEventTextures PlayerTextures)
        {
            Textures = PlayerTextures;
            IsTexturedAsPlayer = true;
        }

        /// <summary>
        /// ClearTexAnime.
        /// </summary>
        public void ClearTextureAnimations()
        {
            ListTextureAnimation.Clear();
            Textures.DisableAll();
        }

        /// <summary>
        /// One tick of the motion at its speed (CCharacter::Step, SetMotionEX): a changed motion blends in over ten ticks while time holds,
        /// then starts; a playing one loops back over its keys, or stops on its last frame when played once.
        /// </summary>
        public void Step()
        {
            StepTextures();
            SoundStart = Frame;
            SoundEnd = Frame;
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
            SoundEnd = Frame;
            if (Frame < ActiveMotion.End)
            {
                return;
            }

            if (PlaysOnce)
            {
                Frame = ActiveMotion.End;
                SoundEnd = Frame;
                _IsMotionDone = true;
            }
            else
            {
                Frame -= ActiveMotion.End - ActiveMotion.Start;
                SoundEnd = SoundStart;
            }
        }

        /// <summary>
        /// The end of CCharacter::Step: what its motion went through this tick is heard, its feet only on ground whose steps sound (foot_sound_enable), a
        /// foot line's after its wait. A motion that went a whole frame or more in a tick, or came round, sounds nothing.
        /// </summary>
        public void PlayMotionSounds(DungeonSounds Sounds, bool AreStepsHeard, int Ticks)
        {
            bool HasWaited = SoundWait == 0;
            if (SoundEnd > SoundStart && SoundEnd - SoundStart < Ticks)
            {
                foreach (DungeonMotionSound ActiveSound in ActiveDefinition.ListMotionSound)
                {
                    if (ActiveSound.Frame < SoundStart || ActiveSound.Frame >= SoundEnd)
                    {
                        continue;
                    }

                    if (ActiveSound.Kind == DungeonMotionSound.SoundKinds.SoundEffect)
                    {
                        Sounds.Play(ActiveSound.Number);
                        continue;
                    }

                    if (!AreStepsHeard || (ActiveSound.Kind == DungeonMotionSound.SoundKinds.FootLine && (!HasWaited || FootSound < 0)))
                    {
                        continue;
                    }

                    if (ActiveSound.Kind == DungeonMotionSound.SoundKinds.FootLine)
                    {
                        SoundWait = FootStepWaitTicks;
                    }

                    Sounds.PlayAt(DungeonPlayer.GetFootStepSound(FootSound, ActiveSound.Number), World.Translation, FootStepNear, FootStepFar);
                }
            }

            SoundStart = SoundEnd;
            SoundWait = Math.Max(0, SoundWait - Ticks);
        }

        /// <summary>
        /// What the pose of an edited scene went through since the last one, for PlayMotionSounds: the motion of its last step, blended in whole.
        /// </summary>
        public void ReadSceneFrames()
        {
            SoundStart = 0f;
            SoundEnd = 0f;
            int NewMotion = -1;
            float NewFrame = 0f;
            if (ListScenePose.Count > 0)
            {
                EditedScenePose LastPose = ListScenePose[ListScenePose.Count - 1];
                if (LastPose.Weight >= 1f && LastPose.Motion < ActiveDefinition.ListMotion.Count)
                {
                    NewMotion = LastPose.Motion;
                    NewFrame = ActiveDefinition.ListMotion[NewMotion].GetFrame(LastPose.Seconds);
                }
            }

            if (NewMotion >= 0 && NewMotion == SceneMotion && ActiveSet == SceneSet)
            {
                SoundStart = SceneFrame;
                SoundEnd = NewFrame;
            }

            SceneSet = ActiveSet;
            SceneMotion = NewMotion;
            SceneFrame = NewFrame;
        }

        /// <summary>
        /// ClothStep(0), after the character's motion and place of the tick: nothing while its motion holds. Wind is null without wind.
        /// </summary>
        public void StepCloths(DungeonWind Wind)
        {
            if (IsStopped || !TakeClothModel())
            {
                return;
            }

            Matrix CharacterWorld = World;
            Pose();
            ActiveModel.StepCloths(CharacterWorld, Wind, HasClothFloor, CharacterWorld.Translation.Y);
        }

        /// <summary>
        /// ClothStep(-1): the cloths at rest on the character.
        /// </summary>
        public void ClearCloths()
        {
            if (!TakeClothModel())
            {
                return;
            }

            Matrix CharacterWorld = World;
            Pose();
            ActiveModel.ClearCloths(CharacterWorld);
        }

        /// <summary>
        /// The game's character has one set of cloths whatever its motion: a model that comes in goes on from the one that leaves. The first
        /// starts over from rest, its model possibly left by another character. False when the character wears none.
        /// </summary>
        private bool TakeClothModel()
        {
            CharacterModel PosedModel = ActiveModel;
            if (PosedModel == null || !PosedModel.HasCloths)
            {
                return false;
            }

            if (ClothModel == null)
            {
                PosedModel.ForgetCloths();
            }
            else if (ClothModel != PosedModel)
            {
                PosedModel.TakeCloths(ClothModel);
            }

            ClothModel = PosedModel;
            return true;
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

            ListSetDefinition.Add(NewBaseDefinition);
            ListSetModel.Add(NewBaseModel);
            Textures.AddEarlierConfig(NewBaseDefinition);
        }

        /// <summary>
        /// Reads the pictures of its texture animations, shown or not, once.
        /// </summary>
        public void PrepareTextures(GraphicsDevice g)
        {
            if (ActiveModel != null)
            {
                Textures.Prepare(g, ActiveModel.ArrayMaterialName);
            }
        }

        /// <summary>
        /// Its cfgs of motions, its own first.
        /// </summary>
        public int SetCount
        {
            get
            {
                return ListSetModel.Count;
            }
        }

        public CharacterModel GetSetModel(int Set)
        {
            return ListSetModel[Set];
        }

        public int GetFirstMotion(int Set)
        {
            return ListSetDefinition[Set].FirstMotion;
        }

        /// <summary>
        /// The set whose model shows, chosen by an edited scene.
        /// </summary>
        public void ShowMotionSet(int Set)
        {
            ActiveSet = Set;
        }

        /// <summary>
        /// The sets a character already had under a cfg of motions loaded onto it (LoadPackData2 on the same CCharacter), as the moon ship's
        /// chamber loads motions 200 up, then its duel's 100 up onto Toan. One starting at the same number is replaced.
        /// </summary>
        public void KeepMotionSets(DungeonEventCharacter PreviousCharacter)
        {
            for (int S = 0; S < PreviousCharacter.ListSetDefinition.Count; ++S)
            {
                bool IsReplaced = false;
                foreach (DungeonEventModel ActiveDefinition in ListSetDefinition)
                {
                    if (ActiveDefinition.FirstMotion == PreviousCharacter.ListSetDefinition[S].FirstMotion)
                    {
                        IsReplaced = true;
                    }
                }

                if (IsReplaced)
                {
                    Textures.AddEarlierConfig(PreviousCharacter.ListSetDefinition[S]);
                }
                else
                {
                    SetBaseMotions(PreviousCharacter.ListSetDefinition[S], PreviousCharacter.ListSetModel[S]);
                }
            }
        }

        /// <summary>
        /// The keys of a motion by its number in any of its sets, or null.
        /// </summary>
        public MonsterMotion FindMotion(int MotionNumber)
        {
            DungeonEventModel SetDefinition = ListSetDefinition[FindMotionSet(MotionNumber)];
            int MotionIndex = MotionNumber - SetDefinition.FirstMotion;
            if (MotionIndex < 0 || MotionIndex >= SetDefinition.ListMotion.Count)
            {
                return null;
            }

            return SetDefinition.ListMotion[MotionIndex];
        }

        /// <summary>
        /// GetMotionParam: the set whose numbers cover the motion. For one none has, the last under its cfg's first number, else its own.
        /// </summary>
        private int FindMotionSet(int MotionNumber)
        {
            for (int S = 0; S < ListSetDefinition.Count; ++S)
            {
                int MotionIndex = MotionNumber - ListSetDefinition[S].FirstMotion;
                if (MotionIndex >= 0 && MotionIndex < ListSetDefinition[S].ListMotion.Count)
                {
                    return S;
                }
            }

            if (MotionNumber < Definition.FirstMotion)
            {
                return ListSetDefinition.Count - 1;
            }

            return 0;
        }

        /// <summary>
        /// Poses a model of the character, its own or its shadow (ShadowStep plays the shadow's motion of the same number), at the motion's frame.
        /// </summary>
        public void Pose(CharacterModel PosedModel)
        {
            if (IsPosedByScene && PosedModel != null)
            {
                PosedModel.PoseSequence(ListScenePose);
                return;
            }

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

            // Before the pose, which shrinks a hidden node that shares its material.
            DrawnModel.SetHiddenNodes(ListHiddenNode);
            Pose();
            Lighting = GetPointLighting(Lighting);
            DrawnModel.SetLighting(Lighting, Lighting.Ambient + AmbientOffset, CharacterWorld);
            Dictionary<int, Texture2D> DicTexture = null;
            if (!IsTexturedByScene)
            {
                DicTexture = Textures.GetTextures(g, DrawnModel.ArrayMaterialName);
            }

            if (DicTexture != null)
            {
                DrawnModel.SetMaterialTextures(DicTexture);
            }

            DrawnModel.Draw(g, gameTime, ModelEffect, View, Projection, CharacterWorld, Alpha);
            if (DicTexture != null)
            {
                DrawnModel.SetMaterialTextures(null);
            }

            DrawnModel.SetUnlit();
            DrawnModel.ShowAllNodes();
            foreach (string TurnedNode in DicNodeTurn.Keys)
            {
                DrawnModel.ClearNodeTurn(TurnedNode);
            }
        }

        /// <summary>
        /// CCharacter::Draw's lights: the scene's, with its first point light in range in the fourth when the scene leaves that one free.
        /// </summary>
        public DungeonLighting GetPointLighting(DungeonLighting Lighting)
        {
            if (ListPointLight.Count == 0 || Lighting.ArrayLightDirection[DungeonPointLight.LightSlot] != Vector3.Zero)
            {
                return Lighting;
            }

            foreach (DungeonPointLight ActiveLight in ListPointLight)
            {
                Vector3 Direction = ActiveLight.Position - Position;
                if (Direction.Length() > ActiveLight.OuterRange || Direction == Vector3.Zero)
                {
                    continue;
                }

                DungeonLighting PointLighting = new DungeonLighting();
                PointLighting.CopyFrom(Lighting);
                PointLighting.SetLight(DungeonPointLight.LightSlot + 1, Direction, ActiveLight.Color * ActiveLight.GetLevel(Position));
                return PointLighting;
            }

            return Lighting;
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
