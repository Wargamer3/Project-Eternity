using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelThirdPersonControlCharacter : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ThirdPersonControlCharacter";
        private const float EyeHeightMeters = 1.6f;
        private const float CrouchedEyeHeightMeters = 1.05f;
        private const float LyingEyeHeightMeters = .35f;
        private const float EyeRate = 12f;
        // As slow as the body gets down on its belly, and up from it.
        private const float LyingEyeRate = 3.5f;
        // From the head of the body to its eyes, behind a wall.
        private const float EyesOverHeadMeters = .07f;
        private const float ViewShiftRate = 5f;
        // Where the camera looks at a body that stands, and at one on its belly.
        private const float FramedHeightMeters = .85f;
        private const float LyingFramedHeightMeters = .4f;
        // The camera follows its character smoothly up to this far.
        private const float FarthestGlideMeters = 20f;

        private readonly ThirdPersonRig Rig;
        private readonly CameraBoom Boom;
        private Vector3 CameraOffset;
        private Vector3 TargetOffset;
        private Camera3D Camera;

        private readonly PlayerCharacter ControlledCharacter;
        private readonly List<MapInfo> ListVisisbleMap;

        private PlayerCharacter HoverCharacter;
        // Whether the arena's first-person look held the mouse at the middle of the window last frame.
        private bool MouseCaptured;
        // From the feet to the eyes the first person sees from, which follow the pose of the body. Zero while the camera is behind it.
        private Vector3 ShownEyeOffset;
        // How far the camera goes with a character that looks past the end of a wall or over it, or that climbs one.
        private Vector3 ShownViewShift;

        public ActionPanelThirdPersonControlCharacter(PlayerOverseer Owner, PlayerCharacter ControlledCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            Rig = new ThirdPersonRig();
            Boom = new CameraBoom(ControlledCharacter);
            this.ControlledCharacter = ControlledCharacter;

            Camera = new DefaultCamera(GameScreen.GraphicsDevice);
            ListVisisbleMap = new List<MapInfo>();
            Rig.Yaw = ThirdPersonRig.YawOf(ControlledCharacter.RotationMatrix);

            CameraOffset = new Vector3(0, -10f, 100f);
            TargetOffset = new Vector3(0, 5, 0);
        }

        public override void OnSelect()
        {
            ListVisisbleMap.Add(MapManager.RootMapContainer);
            Owner.Camera = Camera;
            FrameCharacter();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            UpdateControls(gameTime, Microsoft.Xna.Framework.Input.Keyboard.GetState());
        }

        internal void UpdateControls(GameTime gameTime, Microsoft.Xna.Framework.Input.KeyboardState Held)
        {
            if (Owner.Session != null)
            {
                ReadPlayKeys(Held);
                if (Owner.ActionHolder.HasMainPanel && Owner.ActionHolder.Last() != this)
                {
                    Owner.EndKeys(Held);
                    return;
                }
        
                Owner.Session.WatchFight(ControlledCharacter);
                if (Owner.Session.Fighting && Owner.Session.Controlled != null)
                {
                    List<Point> ListWalls = WallCells(ControlledCharacter);
                    LifeSimMap Map = CurrentMap();
                    MapInfo Stood;
                    if (ControlledCharacter.SharedMapContex == null)
                    {
                        Stood = null;
                    }
                    else
                    {
                        Stood = ControlledCharacter.SharedMapContex.CurrentMapInfo;
                    }
                    IList<PlayerCharacter> ListSeen;
                    if (Stood != null && Stood.People != null)
                    {
                        ListSeen = Stood.People;
                    }
                    else
 if (Map == null)
                        {
                            ListSeen = null;
                        }
                        else
                        {
                            ListSeen = Map.ListCharacter;
                        }
                    if (ListSeen != null)
                    {
                        float SelectedTile;

                        if (Map != null)
                        {
                            SelectedTile = Map.TileSize.X;
                        }
                        else
                        {
                            SelectedTile = 8f;
                        }

                        BattleSight.Apply(Owner.Session.Controlled, ListSeen, ListWalls, SelectedTile);
                        BattleSight.HideUndetected(Owner.Session.Controlled, ListSeen);
                    }
                }
            }
        
        
            HoverCharacter = null;
        
            CameraControl();
        
            if (MapManager.Arena != null && MapManager.Arena.Match.Fight.IsFighting(ControlledCharacter))
            {
                if (Owner.AttackPressed())
                {
                    MapManager.Arena.Match.Fight.StartSwing(ControlledCharacter);
                }

                ArenaFighter ControlledFighter = MapManager.Arena.Match.Fight.GetFighter(ControlledCharacter);
                for (int A = 0; A < ControlledFighter.ListAbility.Count; A++)
                {
                    if (Owner.AbilityPressed(A, Held))
                    {
                        MapManager.Arena.Match.UseAbility(ControlledFighter, A);
                    }
                }

                ControlledCharacter.Movement.Flight.Rising = Owner.JumpHeld(Held);
                if (MapManager.Arena.HasDeployables())
                {
                    if (Owner.NextDeployablePressed(Held))
                    {
                        MapManager.Arena.SelectNextDeployable(ControlledFighter);
                    }

                    if (Owner.DeployPressed(Held))
                    {
                        MapManager.Arena.Match.PlaceDeployable(ControlledFighter, MapManager.Arena.GetSelectedDeployable(ControlledFighter));
                    }
                }
            }

            if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Enter, Held) || ActiveInputManager.InputConfirmPressed())
            {
                OpenInteractions();
                Owner.EndKeys(Held);
                return;
            }
        
        
            if (ControlledCharacter.Orders.ListCurrentAIObjectiveStep.Count == 0 && (Owner.Session == null || !Owner.Session.Fighting))
            {
                Vector2 PlayerInput = Vector2.Zero;
        
                if (ActiveInputManager.InputRightHold())
                {
                    PlayerInput.X -= 1f;
                }
                else if (ActiveInputManager.InputLeftHold())
                {
                    PlayerInput.X += 1f;
                }
        
        
                if (ActiveInputManager.InputUpHold())
                {
                    PlayerInput.Y += 1f;
                }
                else if (ActiveInputManager.InputDownHold())
                {
                    PlayerInput.Y -= 1f;
                }
        
        
                float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
                Microsoft.Xna.Framework.Input.KeyboardState Keys = Held;
                bool Crouching = Owner.CrouchHeld(Keys);
                MoveWish Wish = new MoveWish();
                Wish.Stick = PlayerInput;
                Wish.Facing = BodyFacing.Travel;
                if (Owner.Session != null && Owner.Session.View == CameraStyle.Eyes || MouseHelper.InputRightButtonHold())
                {
                    Wish.Facing = BodyFacing.Camera;
                }
        
                GroundStep Step = Rig.Plan(Wish, ThirdPersonRig.YawOf(ControlledCharacter.RotationMatrix));
        
                float Strength = 0f;
                if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.B, Held))
                {
                    ControlledCharacter.Movement.OnBike = !ControlledCharacter.Movement.OnBike;
                }
        
        
                if (TownLife.Riding(ControlledCharacter))
                {
                    Step.Direction = Vector3.Zero;
                    Strength = 0f;
                }
                else if (ControlledCharacter.Movement.OnBike)
                {
                    if (Step.Direction != Vector3.Zero)
                    {
                        Strength = 1f;
                    }
                    else
                    {
                        Strength = 0f;
                    }
                }
                else if (Step.Direction != Vector3.Zero)
                {
                    bool ShiftHeld = Owner.RunHeld(Keys);
                    bool AltHeld = Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftAlt) || Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightAlt);
                    Strength = GroundLocomotion.InputStrength(Crouching, ShiftHeld, AltHeld);
                }
        
        
                float? Face;
                if (Step.FaceTravel && Step.Direction == Vector3.Zero)
                {
                    Face = (float? )null;
                }
                else
                {
                    Face = Step.BodyYaw;
                }

                GroundMoveWish GroundWish = new GroundMoveWish();
                GroundWish.Direction = Step.Direction;
                GroundWish.Crouches = Crouching;
                GroundWish.Runs = Owner.RunHeld(Keys);
                GroundWish.TakesCover = Owner.TakeCoverPressed(Held);
                GroundWish.Rolls = Owner.RollPressed(Held);
                GroundWish.LiesDown = Owner.LieDownPressed(Held);
                GroundWish.Rests = Owner.RestPressed(Held);
                GroundWish.OnlyCrouches = MapManager.Arena != null;
                if (!ControlledCharacter.Movement.GroundMoves.Follow(GroundWish, DeltaTime))
                {
                    ControlledCharacter.Movement.Move(Step.Direction, Strength, DeltaTime, Face);
                }

                // The camera doesn't go behind a body that has its back to a wall, or that climbs it.
                Rig.FollowMovement(ThirdPersonRig.YawOf(ControlledCharacter.RotationMatrix), Wish.Facing == BodyFacing.Travel && !ControlledCharacter.Movement.GroundMoves.Cover.IsTaken()
                    && !ControlledCharacter.Movement.GroundMoves.Climb.IsOnWall()
                    && ControlledCharacter.Movement.MovementSpeed.LengthSquared() > 0.0001f, MouseHelper.InputRightButtonHold(), DeltaTime);
            /*
                if (ActiveInputManager.InputCommand1Pressed())
                {
                    CharacterController.StanceManager.DesiredStance = Stance.Prone;
                }
                else if (ActiveInputManager.InputCommand2Pressed())
                {
                    CharacterController.StanceManager.DesiredStance = Stance.Crouching;
                }
                else
                {
                    CharacterController.StanceManager.DesiredStance = Stance.Standing;
                }

                //Jumping
                if (ActiveInputManager.InputSkipPressed())
                {
                    CharacterController.Jump();
                }
                */
            }
        
        
            CameraOffset = Boom.GetOffset(Rig);
            UpdateCamera(gameTime);
            Owner.EndKeys(Held);
        }

        void ReadPlayKeys(Microsoft.Xna.Framework.Input.KeyboardState Held)
        {
            if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.O, Held))
            {
                MapManager.PushScreen(new LifeSimOptionMenu());
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.F1, Held) || Owner.EditorPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.F1);
                if (Owner.Session.AdminOpen)
                {
                    AddToPanelListAndSelect(ActionPanelAdminMenu.Open(Owner, MapManager, ListActionMenuChoice));
                }
            }
            else if (Owner.BuildPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.Escape);
                if (Owner.Session.BuildOpen)
                {
                    AddToPanelListAndSelect(new ActionPanelBuildMenu(Owner, MapManager, ListActionMenuChoice));
                }
            }
            else if (Owner.PreviousPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.Q);
                if (Owner.Session.Controlled != null)
                {
                    ControlledCharacterField(Owner.Session.Controlled);
                }
            }
            else if (Owner.NextPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.E);
                if (Owner.Session.Controlled != null)
                {
                    ControlledCharacterField(Owner.Session.Controlled);
                }
            }
            else if (Owner.JumpPressed(Held))
            {
                Owner.Session.Jump();
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.V, Held))
            {
                // An arena body is never let go: V only moves the camera between the eyes and behind the body.
                if (MapManager.Arena != null)
                {
                    Owner.Session.ToggleFirstPerson();
                }
                else
                {
                    Owner.CyclePlayPanel(this);
                }
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.L, Held))
            {
                Owner.OpenControlledLog();
            }
            else if (Owner.SheetPressed(Held))
            {
                Owner.OpenControlledSheet();
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.M, Held))
            {
                AddToPanelListAndSelect(new ActionPanelCities(Owner, MapManager, ListActionMenuChoice));
            }
            else
            {
                Microsoft.Xna.Framework.Input.Keys[] ArrayNumbers = new Microsoft.Xna.Framework.Input.Keys[]
                {
                    Microsoft.Xna.Framework.Input.Keys.D1,
                    Microsoft.Xna.Framework.Input.Keys.D2,
                    Microsoft.Xna.Framework.Input.Keys.D3,
                    Microsoft.Xna.Framework.Input.Keys.D4,
                    Microsoft.Xna.Framework.Input.Keys.D5,
                    Microsoft.Xna.Framework.Input.Keys.D6,
                    Microsoft.Xna.Framework.Input.Keys.D7,
                    Microsoft.Xna.Framework.Input.Keys.D8,
                    Microsoft.Xna.Framework.Input.Keys.D9,
                };
                for (int N = 0; N < ArrayNumbers.Length; N++)
                {
                    if (Owner.KeyPressed(ArrayNumbers[N], Held) || Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.NumPad1 + N, Held))
                    {
                        Owner.Session.SelectSlot(N + 1);
                        if (Owner.Session.Controlled != null)
                        {
                            ControlledCharacterField(Owner.Session.Controlled);
                        }

                        break;
                    }
                }
            }
        }

        void OpenInteractions()
        {
            Owner.Session.PracticeNote = "";
            MapInfo Area;

            if (ControlledCharacter.SharedMapContex != null)
            {
                Area = ControlledCharacter.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Area = null;
            }
            MapInfo.PieceSelection Selection;

            if (Area != null)
            {
                Selection = Area.SelectPieces(ControlledCharacter.Position);
            }
            else
            {
                Selection = null;
            }
            int Floor = ActionPanelLifeCursor.FloorUnder(Area, ControlledCharacter.Position);
            MapInfo.PieceSelection Selection2 = Selection;

            IList<FurnitureItem> ListFurniture2 = null;

            if (Selection2 != null)
            {
                ListFurniture2 = Selection2.Furniture;
            }

            MapInfo Area2 = Area;

            List<PlayerCharacter> ListPeople2 = null;

            if (Area2 != null)
            {
                ListPeople2 = Area2.People;
            }

            List<InteractTarget> ListTargets = LifeOrder.Nearby(ControlledCharacter, ControlledCharacter.Position, Floor, ListFurniture2, ListPeople2, Area, Owner.Session);
            if (ListTargets.Count == 1)
            {
                AddToPanelListAndSelect(new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, ListTargets[0]));
            }
            else if (ListTargets.Count > 1)
            {
                AddToPanelListAndSelect(new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, ListTargets));
            }
            else
            {
                Owner.Session.PracticeNote = "No interactions nearby.";
            }
        }

        void ControlledCharacterField(PlayerCharacter Next)
        {
            // The panel keeps the character it was opened with until a switch replaces the panel.
            if (Next == ControlledCharacter)
            {
                return;
            }

            RemoveFromPanelList(this);
            Owner.ActiveControlledCharacter = Next;
            AddToPanelListAndSelect(new ActionPanelThirdPersonControlCharacter(Owner, Next, MapManager, ListActionMenuChoice));
        }

        LifeSimMap CurrentMap()
        {
            MapInfo Here;
            if (ControlledCharacter.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = ControlledCharacter.SharedMapContex.CurrentMapInfo;
            }
            if (Here == null || Here.MapMapContainer == null)
            {
                return null;
            }

            return Here.MapMapContainer.ActiveMap as LifeSimMap;
        }

        static List<Point> WallCells(PlayerCharacter Who)
        {
            List<Point> ListWalls = new List<Point>();
            LifeSimMap Map;
            if (Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null || Who.SharedMapContex.CurrentMapInfo.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Who.SharedMapContex.CurrentMapInfo.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map == null || Map.LayerManager.ListLayer.Count == 0)
            {
                return ListWalls;
            }

            for (int Y = 0; Y < Map.MapSize.Y; Y++)
            {
                for (int X = 0; X < Map.MapSize.X; X++)
                {
                    if (Map.LayerManager.ListLayer[0].ArrayTerrain[X, Y].TerrainTypeIndex == ProjectEternity.Core.Units.UnitStats.TerrainWallIndex)
                    {
                        ListWalls.Add(new Point(X, Y));
                    }
                }
            }

            return ListWalls;
        }

        private void UpdateCamera(GameTime gameTime)
        {
            double CameraFollowSpeed = 12;
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            PlayerCharacter Character = ControlledCharacter;
            Vector3 TarterPosition = new Vector3(Character.Position.X, Character.Position.Z, Character.Position.Y);
            LifeSimCharacterParams SharedMapContex2 = Character.SharedMapContex;

            MapInfo CurrentMapInfo2 = null;

            if (SharedMapContex2 != null)
            {
                CurrentMapInfo2 = SharedMapContex2.CurrentMapInfo;
            }

            // The view goes where a spell lets the character look from.
            SpellViewpoint LookedViewpoint = Character.ActiveSpells.GetLookedThroughViewpoint();
            if (LookedViewpoint != null)
            {
                Vector3 ViewpointPosition = LookedViewpoint.GetPosition();
                TarterPosition = new Vector3(ViewpointPosition.X, ViewpointPosition.Z, ViewpointPosition.Y);
                CurrentMapInfo2 = LookedViewpoint.GetFrame();
            }

            TarterPosition = ChunkOrigin.Camera(CurrentMapInfo2, TarterPosition);
            CameraStyle Style;
            if (Owner.Session == null)
            {
                Style = CameraStyle.Orbit;
            }
            else
            {
                Style = Owner.Session.View;
            }
            if (Style == CameraStyle.Eyes)
            {
                // First person: the camera stands at the eyes, without lag or a boom to pull in, and looks where the rig looks.
                Vector3 WantedEyeOffset = GetEyeOffset(Character);
                if (ShownEyeOffset == Vector3.Zero)
                {
                    ShownEyeOffset = WantedEyeOffset;
                }

                float Rate = EyeRate;
                if (Character.Animation.Crawl.IsGoingDown() || Character.Animation.Crawl.IsGettingUp() || Character.Animation.Rest.IsPassing())
                {
                    Rate = LyingEyeRate;
                }

                ShownEyeOffset += (WantedEyeOffset - ShownEyeOffset) * (1f - MathF.Exp(-Rate * DeltaTime));
                Vector3 EyePosition = TarterPosition + ShownEyeOffset;
                Camera.CameraPosition3D = EyePosition;
                Camera.LookAtTarget = EyePosition + Rig.GetLookDirection() * PracticeMath.UnitsPerMeter * 2f;
                WorldAnchor.Look(Camera);
                Camera.CameraRotation = Camera.View;
                return;
            }
            else if (Style == CameraStyle.TopDown)
            {
                // The overseer's fight camera owns the view during a turn-based fight.
                return;
            }

            ShownEyeOffset = Vector3.Zero;
            Vector3 WantedViewShift = Character.Movement.GroundMoves.Cover.GetViewShift() + Character.Movement.GroundMoves.Climb.GetViewShift();
            ShownViewShift += (new Vector3(WantedViewShift.X, WantedViewShift.Z, WantedViewShift.Y) - ShownViewShift) * (1f - MathF.Exp(-ViewShiftRate * DeltaTime));
            Vector3 CameraPosition = TarterPosition + CameraOffset + ShownViewShift;
            Vector3 TarterPositionFinal = TarterPosition + TargetOffset;
            // A body still being read is framed as if it stood there, or the view would start at the ground and climb once the body shows.
            bool HasBody = Character.Animation.BodyModel != null || Character.Animation.LoadingBody;
            if (Style == CameraStyle.Orbit && HasBody)
            {
                // Frame the standing roster model at waist height, including when switching back from first person.
                float FramedMeters = FramedHeightMeters;
                if (Character.Movement.CurrentPose == Pose.Crawl)
                {
                    FramedMeters = LyingFramedHeightMeters;
                }

                TarterPositionFinal.Y = TarterPosition.Y + FramedMeters * PracticeMath.UnitsPerMeter;
            }

            TarterPositionFinal += ShownViewShift;
            Boom.Follow(Rig, TarterPosition + ShownViewShift, TarterPositionFinal, DeltaTime);

            // A character taken elsewhere at once, as by a stair of a dungeon, is seen there at once: the view doesn't fly across the world behind it.
            bool IsElsewhere = Vector3.Distance(Camera.LookAtTarget, TarterPositionFinal) > FarthestGlideMeters * PracticeMath.UnitsPerMeter;
            if (Camera.CameraPosition3D == Vector3.Zero || IsElsewhere)
            {
                Camera.CameraPosition3D = CameraPosition;
                Camera.LookAtTarget = TarterPositionFinal;
            }
            else
            {
                float CameraTransition = 1.0f - (float)Math.Exp(-(float)CameraFollowSpeed * DeltaTime);
                Camera.CameraPosition3D = Vector3.Lerp(Camera.CameraPosition3D, CameraPosition, CameraTransition);
                Camera.LookAtTarget = Vector3.Lerp(Camera.LookAtTarget, TarterPositionFinal, CameraTransition);
            }

            Camera.CameraPosition3D = Boom.GetUnblockedPosition(MapManager.UpdatedMaps, Camera.LookAtTarget, Camera.CameraPosition3D);
            WorldAnchor.Look(Camera);
            Camera.CameraRotation = Camera.View;
        }

        // From the feet to the eyes. Behind a wall or on it, they are where the head is, which leans out past its end or over it.
        private static Vector3 GetEyeOffset(PlayerCharacter Character)
        {
            if (Character.Movement.GroundMoves.Cover.IsBesideWall() || Character.Movement.GroundMoves.Climb.IsOnWall())
            {
                Vector3 HeadOffset = Character.Animation.GetAbsoluteBonePosition("Head") - Character.Animation.GetAbsoluteFeet();
                return HeadOffset + new Vector3(0f, EyesOverHeadMeters * PracticeMath.UnitsPerMeter, 0f);
            }

            return new Vector3(0f, GetEyeHeight(Character), 0f);
        }

        // The height of the eyes above the feet, lower when crouched, scaled with the body.
        private static float GetEyeHeight(PlayerCharacter Character)
        {
            float EyeMeters = EyeHeightMeters;
            if (Character.Movement.CurrentPose == Pose.Crouch)
            {
                EyeMeters = CrouchedEyeHeightMeters;
            }
            else if (Character.Movement.CurrentPose == Pose.Crawl)
            {
                EyeMeters = LyingEyeHeightMeters;
            }

            if (Character.Animation.BodyScale > 0.01f)
            {
                EyeMeters *= Character.Animation.BodyScale;
            }

            return EyeMeters * PracticeMath.UnitsPerMeter;
        }

        internal void FrameCharacter()
        {
            Camera.CameraPosition3D = Vector3.Zero;
            CameraOffset = Boom.GetOffset(Rig);
            UpdateCamera(new GameTime());
        }

        private void CameraControl()
        {
            if (Owner.Session != null && Owner.Session.View == CameraStyle.Eyes)
            {
                LookThroughEyes();
                return;
            }

            MouseCaptured = false;
            if (MouseHelper.InputRightButtonHold())
            {
                float MouseX = MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X;
                float MouseY = MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y;
                Rig.Orbit(MouseX, MouseY);
            }

            int ScrollValue = MouseHelper.InputMouseWheelValue();
            if (ScrollValue != 0)
            {
                Rig.Zoom(ScrollValue / 120f);
            }
        }

        // In the arena the mouse always aims, held at the middle of the window; elsewhere the eyes turn only while the right button is held.
        private void LookThroughEyes()
        {
            if (MapManager.Arena == null || !MouseHelper.WindowActive)
            {
                MouseCaptured = false;
                if (MouseHelper.InputRightButtonHold())
                {
                    Rig.Look(MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X, MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y);
                }

                return;
            }

            int CenterX = GameScreen.GraphicsDevice.PresentationParameters.BackBufferWidth / 2;
            int CenterY = GameScreen.GraphicsDevice.PresentationParameters.BackBufferHeight / 2;
            Microsoft.Xna.Framework.Input.MouseState Pointer = Microsoft.Xna.Framework.Input.Mouse.GetState();

            // The first captured frame only brings the pointer to the middle, so where it was does not turn the eyes.
            if (MouseCaptured)
            {
                Rig.Look(Pointer.X - CenterX, Pointer.Y - CenterY);
            }

            Microsoft.Xna.Framework.Input.Mouse.SetPosition(CenterX, CenterY);
            MouseCaptured = true;
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelThirdPersonControlCharacter(Owner, ControlledCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            bool TopDown = Owner.Session != null && Owner.Session.View == CameraStyle.TopDown;
            WorldCursor Cursor = Owner.Cursor;
            MapInfo Here;
            if (Cursor != null && Cursor.CurrentMapInfo != null)
            {
                Here = Cursor.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            MapManager.DrawChunks(g, Owner.Camera, delegate (LifeSimMap Map)
            {
                Map.ShowCursor = false;
                if (Map.BuildPlacing)
                {
                    return;
                }

                Map.HideFloorsAbove = TopDown;
                if (ControlledCharacter == null)
                {
                    Map.ShownFloor = 0;
                }
                else
                {
                    Map.ShownFloor = BuildFloor.Index(ControlledCharacter.Position.Z);
                }
                Map.ShowCursor = Here != null && (object.ReferenceEquals(Map.Chunk, Here) || (Here.MapMapContainer != null && object.ReferenceEquals(Here.MapMapContainer.ActiveMap, Map)));
            }, null, Owner.Session);
            if (MapManager.Arena != null && ListActionMenuChoice.Last() == this)
            {
                MapManager.BeginOverlay(g);
                ArenaHud.Draw(g, MapManager.Arena, ControlledCharacter);
            }
            // A panel opened over this one, such as an encounter turn, writes its own lines at the same place.
            else if (Owner.Session != null && ListActionMenuChoice.Last() == this)
            {
                MapManager.BeginOverlay(g);
                string MovementHelp = "Enter interacts | Hold RMB + A/D strafe, S backpedal | Shift run | Shift+Alt forward sprint";
                TextHelper.DrawText(g, MovementHelp, new Vector2(40, 48), Color.LightGray);
                TextHelper.DrawText(g, Owner.Session.PracticeNote, new Vector2(40, 72), Color.Gold);
            }
        }

        public override string ToString()
        {
            return ControlledCharacter.Name;
        }
    }
}
