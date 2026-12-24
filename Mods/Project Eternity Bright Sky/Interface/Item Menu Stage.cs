using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the lens of the item menu shows (MenuItemCharaDraw): the member of the party whose page is open, with its weapons in its hands, or the
    /// weapon whose status is read, turning. The camera comes closer to the hand the cursor is on (MenuEquipCameraSetEnv).
    /// </summary>
    public class ItemMenuStage
    {
        private const string StandMotion = "立ち";
        private const float MenuProjection = 800f;
        private const float RestSpeed = 5f;
        private const float EquipmentSpeed = 7f;
        private const float TurnStep = 0.01308997f;
        private const float WeaponRange = 4.2f;
        private const float RidepodPartRange = 6.2f;
        private const int WeaponWait = 7;
        private const int MemberWait = 14;
        private const float MemberFadeStep = 0.25f;
        private static readonly Vector3 RestCamera = new Vector3(0f, 0f, 100f);
        private static readonly Vector3 RestReference = new Vector3(0f, 0f, -100f);
        public static readonly Vector3 WeaponPosition = new Vector3(-16f, 7.5f, -10f);
        private static readonly Vector3 RidepodPartPosition = new Vector3(-16.7f, 7.1f, -10f);
        private static readonly Vector3 RodPosition = new Vector3(-16f, 3f, -10f);
        private static readonly Vector3[] ArrayHumanPosition = { new Vector3(-15f, -14f, -40f), new Vector3(-16f, -14f, -42f) };
        private static readonly Vector3 MonsterPosition = new Vector3(-34f, -18f, -120f);
        private static readonly Vector3 RidepodPosition = new Vector3(-44f, 0f, -180f);

        /// <summary>
        /// How high the ridepod stands by its legs.
        /// </summary>
        private static readonly float[] ArrayRidepodHeight = { -20f, -20f, -22f, -29f, -24f, -21f, -21f, -21f, -26f, -26f, -20f };

        /// <summary>
        /// test00 to test11 of item.cfg: what the camera looks at from the frame of each hand, by character then hand, and ttest00 to ttest11: where it
        /// stands from there.
        /// </summary>
        private static readonly Vector3[] ArrayHandReference = { new Vector3(14.5f, -2f, 4f), new Vector3(9.9f, -1.3f, 7.4f), new Vector3(9f, -3f, 3f),
            new Vector3(9.2f, 0f, 0f) };

        private static readonly Vector3[] ArrayHandCamera = { new Vector3(-48f, 8f, 85f), new Vector3(10f, 7f, 64f), new Vector3(14f, 8f, 98f),
            new Vector3(6.6f, 4f, 54f) };

        private const int HandCount = 2;
        public const int NoHand = -1;

        private readonly StoryEventCharacter[] ArrayHuman;
        private int MemberNumber;
        private ActionPartyMember Member;
        private ActionCharacter Machine;
        private int Hand;
        private Vector3 Camera;
        private Vector3 Reference;
        private float CameraSpeed;
        private float Turn;
        private int Frames;
        private int WeaponFrames;
        private OwnedWeapon ShownWeapon;

        /// <summary>
        /// The size of the build-up's light, from the weapon's place.
        /// </summary>
        public const float BuildUpScale = 1.5f;

        /// <summary>
        /// SpectolFrameCalc: a Synth Sphere fused shakes the weapon, with a second image of it further, both less and less.
        /// </summary>
        private const float ShakeStart = 1.8f;
        private const float ShakeShare = 0.25f;
        private const float ShakeDecay = 0.98f;
        private const float GhostOpacity = 0.8f;
        private readonly Random ShakeRandom;
        private float ShakeReach;
        private float ShakeOpacity;
        private bool IsShaken;
        private Vector3 ShakeTint;

        /// <summary>
        /// The colour an item used gives the member, or the weapon read.
        /// </summary>
        public readonly ActionPalette MemberPalette;
        public readonly ActionPalette WeaponPalette;

        /// <summary>
        /// The member fades with its panel when the page is left.
        /// </summary>
        private const float LeaveStep = 0.1875f;
        private float LeaveOpacity;

        /// <summary>
        /// ArrayHuman holds the menus' Max and Monica.
        /// </summary>
        public ItemMenuStage(StoryEventCharacter[] ArrayHuman)
        {
            this.ArrayHuman = ArrayHuman;
            MemberNumber = 0;
            Member = null;
            Machine = null;
            Hand = NoHand;
            Camera = RestCamera;
            Reference = RestReference;
            CameraSpeed = RestSpeed;
            Turn = 0f;
            Frames = 0;
            WeaponFrames = 0;
            ShownWeapon = null;
            ShakeRandom = new Random();
            ShakeReach = ShakeStart;
            ShakeOpacity = GhostOpacity;
            IsShaken = false;
            ShakeTint = Vector3.One;
            LeaveOpacity = 1f;
            MemberPalette = new ActionPalette();
            WeaponPalette = new ActionPalette();
            foreach (StoryEventCharacter ActiveHuman in ArrayHuman)
            {
                Stand(ActiveHuman);
            }
        }

        private static void Stand(StoryEventCharacter Human)
        {
            if (Human != null)
            {
                Human.SetMotion(StandMotion, 0, StoryEventObject.OwnStep);
                Human.SetLight(false, new Vector3(CharacterModel.FullIntensity));
            }
        }

        /// <summary>
        /// Max or Monica in other clothes.
        /// </summary>
        public void SetHuman(int CharacterNumber, StoryEventCharacter NewHuman)
        {
            ArrayHuman[CharacterNumber] = NewHuman;
            Stand(NewHuman);
        }

        /// <summary>
        /// The page of a member of the party; Machine is the ridepod or the monster form standing for it, null for Max and Monica.
        /// </summary>
        public void SetMember(ActionPartyMember NewMember, ActionCharacter NewMachine)
        {
            Member = NewMember;
            MemberNumber = NewMember.Character.Number;
            Machine = NewMachine;
            Hand = NoHand;
            Camera = RestCamera;
            Reference = RestReference;
            CameraSpeed = RestSpeed;
            Turn = 0f;
            Frames = 0;
            ShownWeapon = null;
            LeaveOpacity = 1f;
            MemberPalette.Stop();
            WeaponPalette.Stop();
        }

        /// <summary>
        /// The page is left: its member fades.
        /// </summary>
        public void StepLeave()
        {
            LeaveOpacity = Math.Max(0f, LeaveOpacity - LeaveStep);
        }

        /// <summary>
        /// The weapon takes a Synth Sphere, in its changing colours (Tint, 1 for its own).
        /// </summary>
        public void Shake(Vector3 Tint)
        {
            IsShaken = true;
            ShakeTint = Tint;
            ShakeReach *= ShakeDecay;
            ShakeOpacity *= ShakeDecay;
        }

        public void StopShake()
        {
            IsShaken = false;
            ShakeTint = Vector3.One;
            ShakeReach = ShakeStart;
            ShakeOpacity = GhostOpacity;
        }

        private float GetShake()
        {
            return (float)Math.Sin(ShakeRandom.NextDouble() * MathHelper.TwoPi);
        }

        /// <summary>
        /// Where the weapon read, or the weapon in the member's hand (0 or 1), is in the menus' space.
        /// </summary>
        public Vector2 GetWeaponPlace(int HandNumber)
        {
            Vector3 Place = WeaponPosition;
            Matrix View = GetRestView();
            if (ShownWeapon == null)
            {
                View = GetView();
                Place = GetMemberPosition();
                if (GetHuman() != null)
                {
                    Place = GetHandWorld(HandNumber).Translation;
                }
            }

            Vector3 Screen = BrightSky2Interface.ProjectToScreen(Place, View, GetProjection());
            return new Vector2(Screen.X, Screen.Y * BrightSky2Interface.MenuHeight / BrightSky2Interface.ScreenHeight);
        }

        /// <summary>
        /// The ridepod changed a part.
        /// </summary>
        public void SetMachine(ActionCharacter NewMachine)
        {
            Machine = NewMachine;
        }

        /// <summary>
        /// The weapon whose status is read, or null for the member.
        /// </summary>
        public void ShowWeapon(OwnedWeapon NewWeapon)
        {
            if (ShownWeapon == NewWeapon)
            {
                return;
            }

            ShownWeapon = NewWeapon;
            Turn = 0f;
            WeaponFrames = 0;
            if (NewWeapon == null)
            {
                Frames = MemberWait;
            }
        }

        private StoryEventCharacter GetHuman()
        {
            if (Machine != null || MemberNumber >= ArrayHuman.Length)
            {
                return null;
            }

            return ArrayHuman[MemberNumber];
        }

        /// <summary>
        /// What the member is seen through.
        /// </summary>
        public Matrix GetView()
        {
            return Matrix.CreateLookAt(Camera, Reference, Vector3.Up);
        }

        /// <summary>
        /// What the weapon read is seen through.
        /// </summary>
        public static Matrix GetRestView()
        {
            return Matrix.CreateLookAt(RestCamera, RestReference, Vector3.Up);
        }

        private Matrix GetHandWorld(int HandNumber)
        {
            string FrameName = Member.Character.MainWeaponFrame;
            if (HandNumber > 0)
            {
                FrameName = Member.Character.SubWeaponFrame;
            }

            return GetHuman().GetNodeWorld(FrameName);
        }

        /// <summary>
        /// A frame of the menu; NewHand is the weapon the cursor is on, or NoHand.
        /// </summary>
        public void StepFrame(int NewHand)
        {
            ++Frames;
            ++WeaponFrames;
            Turn += TurnStep;
            Vector3 CameraGoal = RestCamera;
            Vector3 ReferenceGoal = RestReference;
            Hand = NewHand;
            if (Hand != NoHand && ShownWeapon == null && GetHuman() != null)
            {
                int View = MemberNumber * HandCount + Hand;
                ReferenceGoal = GetHandWorld(Hand).Translation + ArrayHandReference[View];
                CameraGoal = ReferenceGoal + ArrayHandCamera[View];
                CameraSpeed = EquipmentSpeed;
            }
            else if (Hand == NoHand && CameraSpeed == EquipmentSpeed && (Camera - RestCamera).LengthSquared() < 1f)
            {
                CameraSpeed = RestSpeed;
            }

            Camera += (CameraGoal - Camera) / CameraSpeed;
            Reference += (ReferenceGoal - Reference) / CameraSpeed;
        }

        /// <summary>
        /// A tick of the member's motion.
        /// </summary>
        public void StepMember(ActionSounds Sounds)
        {
            MemberPalette.Step();
            WeaponPalette.Step();
            if (Machine != null)
            {
                Machine.StepMotion();
                return;
            }

            StoryEventCharacter Human = GetHuman();
            if (Human != null)
            {
                Human.Step(Sounds);
            }
        }

        /// <summary>
        /// Where the member stands in the lens, with its feet there.
        /// </summary>
        public Vector3 GetMemberPosition()
        {
            if (MemberNumber == ActionCharacter.CharacterRidepod)
            {
                float Height = ArrayRidepodHeight[0];
                if (Member.HeldLegs != null)
                {
                    Height = ArrayRidepodHeight[MathHelper.Clamp(Member.HeldLegs.Definition.PartOffset, 0, ArrayRidepodHeight.Length - 1)];
                }

                return new Vector3(RidepodPosition.X, Height, RidepodPosition.Z);
            }

            if (MemberNumber == ActionCharacter.CharacterMonster)
            {
                return MonsterPosition;
            }

            return ArrayHumanPosition[MemberNumber];
        }

        public static Matrix GetProjection()
        {
            return Matrix.CreatePerspective(BrightSky2Interface.ModelFrameWidth / MenuProjection, BrightSky2Interface.ModelFrameHeight / MenuProjection, 1f, 1000f);
        }

        private static void Prepare(GraphicsDevice g)
        {
            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
        }

        private static void DrawModel(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, CharacterModel Model, Vector3 ModelColor, Matrix View, Matrix World,
            float Opacity)
        {
            if (Model == null)
            {
                return;
            }

            Model.SetColor(ModelColor);
            Model.SetUnlit();
            Model.Draw(g, gameTime, ModelEffect, View, GetProjection(), World, Opacity);
        }

        /// <summary>
        /// The member with its weapons' models, null for none.
        /// </summary>
        public void DrawMember(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting, CharacterModel MainWeaponModel,
            CharacterModel SubWeaponModel)
        {
            float Opacity = MathHelper.Clamp((Frames - MemberWait) * MemberFadeStep, 0f, 1f) * LeaveOpacity;
            if (Opacity <= 0f || Member == null || ShownWeapon != null)
            {
                return;
            }

            Prepare(g);
            Matrix View = GetView();
            Vector3 FullColor = new Vector3(CharacterModel.FullIntensity);
            Vector3 MemberColor = MemberPalette.GetAmbient(FullColor);
            if (Machine != null)
            {
                Machine.Position = GetMemberPosition();
                Machine.Facing = Turn;
                Machine.PoseModel(Member.Model);
                DrawModel(g, gameTime, ModelEffect, Member.Model, MemberColor, View, Machine.World, Opacity);
                foreach (ActionCharacterPart ActivePart in Machine.ListPart)
                {
                    DrawModel(g, gameTime, ModelEffect, ActivePart.Model, MemberColor, View, ActivePart.World, Opacity);
                }

                return;
            }

            StoryEventCharacter Human = GetHuman();
            if (Human == null)
            {
                return;
            }

            Human.SetPosition(GetMemberPosition());
            Human.SetRotation(Vector3.Zero);
            Human.SetOpacity(Opacity);
            Human.SetLight(false, MemberColor);
            Human.Draw(g, gameTime, ModelEffect, View, GetProjection(), Lighting);
            DrawModel(g, gameTime, ModelEffect, MainWeaponModel, FullColor, View, GetHandWorld(0), Opacity);
            DrawModel(g, gameTime, ModelEffect, SubWeaponModel, FullColor, View, GetHandWorld(1), Opacity);
        }

        /// <summary>
        /// WeaponBuildCheck: the weapon whose status is read, scaled by MenuAdjustPolygonScale so its box's half diagonal is that of its range's cube.
        /// </summary>
        public void DrawWeapon(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, CharacterModel WeaponModel)
        {
            if (WeaponModel == null || WeaponFrames < WeaponWait || LeaveOpacity < 1f)
            {
                return;
            }

            Vector3 Position = WeaponPosition;
            float Range = WeaponRange;
            if (DarkCloud2FishingRod.IsRod(ShownWeapon))
            {
                Position = RodPosition;
            }
            else if (ShownWeapon.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                Position = RidepodPartPosition;
                Range = RidepodPartRange;
            }

            BoundingBox WeaponBox = WeaponModel.RestBox;
            float BoxDistance = ((WeaponBox.Max - WeaponBox.Min) * 0.5f).Length();
            float Scale = 1f;
            if (BoxDistance > 0f)
            {
                Scale = new Vector3(Range).Length() / BoxDistance;
            }

            Prepare(g);
            Matrix View = GetRestView();
            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Turn);
            if (!IsShaken)
            {
                DrawModel(g, gameTime, ModelEffect, WeaponModel, WeaponPalette.GetAmbient(new Vector3(CharacterModel.FullIntensity)), View,
                    World * Matrix.CreateTranslation(Position), 1f);
                return;
            }

            Vector3 Near = new Vector3(GetShake(), GetShake(), GetShake()) * (ShakeReach * ShakeShare);
            Vector3 Far = new Vector3(GetShake(), GetShake(), GetShake()) * ShakeReach;
            WeaponModel.SetUnlit();
            WeaponModel.SetColor(ShakeTint * CharacterModel.FullIntensity);
            WeaponModel.Draw(g, gameTime, ModelEffect, View, GetProjection(), World * Matrix.CreateTranslation(Position + Near), 1f);
            WeaponModel.Draw(g, gameTime, ModelEffect, View, GetProjection(), World * Matrix.CreateTranslation(Position + Far), ShakeOpacity);
        }

        /// <summary>
        /// An effect's model, over the weapon.
        /// </summary>
        public void DrawEffect(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, CharacterModel EffectModel, float Scale)
        {
            Prepare(g);
            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateTranslation(WeaponPosition);
            DrawModel(g, gameTime, ModelEffect, EffectModel, new Vector3(CharacterModel.FullIntensity), GetRestView(), World, 1f);
        }
    }
}
