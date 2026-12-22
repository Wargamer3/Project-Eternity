using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character of the opening: the event character its cfg makes, its shadow's model, its face when it has one, and the script's object it
    /// answers to. The attract movie loads cfgs of motions onto one, each with a shadow of its own.
    /// </summary>
    public class OpeningActor
    {
        public readonly DungeonEventCharacter Character;
        public readonly OpeningObject Owner;
        public OpeningFace Face;

        /// <summary>
        /// Its cfgs, its own first, with the shadow each plays its motions on; null for one without.
        /// </summary>
        private readonly List<DungeonEventModel> ListShadowDefinition;
        private readonly List<CharacterModel> ListShadowModel;
        private readonly List<ShadowMesh> ListShadowMesh;
        private int ActiveShadow;

        public OpeningActor(DungeonEventCharacter Character, OpeningObject Owner, CharacterModel ShadowModel, ShadowMesh ShadowMesh)
        {
            this.Character = Character;
            this.Owner = Owner;
            Face = null;
            ListShadowDefinition = new List<DungeonEventModel>();
            ListShadowModel = new List<CharacterModel>();
            ListShadowMesh = new List<ShadowMesh>();
            ListShadowDefinition.Add(Character.Definition);
            ListShadowModel.Add(ShadowModel);
            ListShadowMesh.Add(ShadowMesh);
            ActiveShadow = 0;
        }

        /// <summary>
        /// The shadow of the motion playing, as the last PoseShadow chose it.
        /// </summary>
        public CharacterModel ShadowModel
        {
            get
            {
                return ListShadowModel[ActiveShadow];
            }
        }

        public ShadowMesh ShadowMesh
        {
            get
            {
                return ListShadowMesh[ActiveShadow];
            }
        }

        public float Frame
        {
            get
            {
                return Character.CurrentFrame;
            }
        }

        /// <summary>
        /// The motion's frame as the footsteps' windows read it, whole.
        /// </summary>
        public int WholeFrame
        {
            get
            {
                return (int)Character.CurrentFrame;
            }
        }

        /// <summary>
        /// A cfg of motions loaded onto the character (LoadPackData2), with the shadow that plays them, or null.
        /// </summary>
        public void AddMotionSet(DungeonEventModel SetDefinition, CharacterModel SetModel, CharacterModel SetShadowModel, ShadowMesh SetShadowMesh)
        {
            Character.SetBaseMotions(SetDefinition, SetModel);
            ListShadowDefinition.Add(SetDefinition);
            ListShadowModel.Add(SetShadowModel);
            ListShadowMesh.Add(SetShadowMesh);
        }

        /// <summary>
        /// ShadowStep: the shadow of the cfg whose motion plays takes its pose; under one without a shadow, the last keeps the pose it had.
        /// </summary>
        public void PoseShadow()
        {
            int SetIndex = ListShadowDefinition.IndexOf(Character.ActiveDefinition);
            if (SetIndex < 0 || ListShadowModel[SetIndex] == null)
            {
                return;
            }

            ActiveShadow = SetIndex;
            Character.Pose(ListShadowModel[SetIndex]);
        }

        /// <summary>
        /// SetReference and SetTransMatrix: the character hangs from a frame with its turn and size, its own place left at 0.
        /// </summary>
        public void Hang(Matrix FrameWorld)
        {
            Character.Position = Vector3.Zero;
            Character.Rotation = Vector3.Zero;
            Character.BaseWorld = FrameWorld;
        }

        /// <summary>
        /// The scenes' MotionProcess: the script's motion, or the one to follow once it ends, blended in at the object's own step.
        /// RestartsWhole: a motion with a step of 1 starts at its first key at once.
        /// </summary>
        public void StepMotion(bool RestartsWhole)
        {
            MonsterMotion ActiveMotion = Character.FindMotion(Owner.Motion);
            if (Owner.NextMotion != OpeningObject.NoMotion && ActiveMotion != null && Character.CurrentFrame > ActiveMotion.End - 1)
            {
                Owner.Motion = Owner.NextMotion;
                Owner.NextMotion = OpeningObject.NoMotion;
            }

            Character.BlendStep = Owner.BlendStep;
            bool IsRestarted = RestartsWhole && Owner.BlendStep == 1f && Owner.Motion != Character.PlayingMotionNumber;
            Character.SetMotion(Owner.Motion, false, IsRestarted);
        }

        /// <summary>
        /// The character stands on a frame of the camera's pack, turned about Y as it is.
        /// </summary>
        public void Follow(Matrix FrameWorld, float ExtraTurn)
        {
            Character.Position = FrameWorld.Translation;
            Character.Rotation = new Vector3(0f, GetHeading(FrameWorld) + ExtraTurn, 0f);
        }

        public static float GetHeading(Matrix FrameWorld)
        {
            return (float)Math.Atan2(FrameWorld.M31, FrameWorld.M33);
        }

        public void Step(GraphicsDevice g, float FrameStep, Random Randomizer)
        {
            if (Face != null)
            {
                Face.Step(g, Owner, FrameStep, Randomizer);
            }

            Character.Step();
        }

        /// <summary>
        /// ClothStep: the cloths of the tick; above 0, SettlingSteps ticks more from rest before it.
        /// </summary>
        public void StepCloths(DungeonWind Wind, int SettlingSteps)
        {
            if (SettlingSteps > 0)
            {
                Character.ClearCloths();
                for (int S = 0; S < SettlingSteps; ++S)
                {
                    Character.StepCloths(Wind);
                }
            }

            Character.StepCloths(Wind);
        }
    }
}
