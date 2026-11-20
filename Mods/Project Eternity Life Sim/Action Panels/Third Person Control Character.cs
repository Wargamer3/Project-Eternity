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

        private readonly ThirdPersonRig Rig;
        private Vector3 CameraOffset;
        private Vector3 TargetOffset;
        private Camera3D Camera;

        private readonly PlayerCharacter ControlledCharacter;
        private readonly List<MapInfo> ListVisisbleMap;

        private PlayerCharacter HoverCharacter;

        public ActionPanelThirdPersonControlCharacter(PlayerOverseer Owner, PlayerCharacter ControlledCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            Rig = new ThirdPersonRig();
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

                        BattleSight.Apply(Owner.Session.Controlled, ListSeen, ListWalls, SelectedTile, Facing(ControlledCharacter));
                    }
                }
            }
        
        
            HoverCharacter = null;
        
            if (Owner.Session != null && Owner.Session.InDungeon)
            {
                if (OpenDungeonSpells())
                {
                    return;
                }
        
        
                CameraControl();
                float DX = 0f;
                float DY = 0f;
                if (ActiveInputManager.InputRightHold() || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Right) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.D))
                {
                    DX = 1f;
                }
                else if (ActiveInputManager.InputLeftHold() || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Left) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.A))
                {
                    DX = -1f;
                }
        
        
                if (ActiveInputManager.InputUpHold() || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Up) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.W))
                {
                    DY = -1f;
                }
                else if (ActiveInputManager.InputDownHold() || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Down) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.S))
                {
                    DY = 1f;
                }
        
        
                DungeonRun Run = MapManager.Home.Run();
                PartyMember Member = Run.Party.Find(Owner.Session.PartyId);
                PlayerCharacter Who;
                if (Member != null && Member.Body != null)
                {
                    Who = Member.Body;
                }
                else
                {
                    Who = ControlledCharacter;
                }
                if (Who.DungeonMind == null)
                {
                    Owner.Session.DungeonAimTarget = null;
                }
                else
                {
                    Owner.Session.DungeonAimTarget = DungeonCombatPresentation.AimEnemy(Who.DungeonMind, Camera);
                }
                ReadDungeonSpellHotkeys(Who, Held);
                bool Crouching = Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftControl) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightControl);
                bool ShiftHeld = Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
                bool AltHeld = Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftAlt) || Held.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightAlt);
                float Strength = GroundLocomotion.InputStrength(Crouching, ShiftHeld, AltHeld);
                if (Who != null && Crouching)
                {
                    Who.Movement.CurrentPose = Pose.Crouch;
                }
                else if (Who != null && Who.Movement.CurrentPose == Pose.Crouch)
                {
                    Who.Movement.CurrentPose = Pose.Stand;
                }
        
        
                if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.F, Held))
                {
                    DungeonSpawn Target = Run.Visit(Run.FloorOf[Owner.Session.PartyId]).Spawns.Find(ActiveSpawn => ActiveSpawn.Body != null && ActiveSpawn.Body == Owner.Session.DungeonAimTarget);
                    if (Target != null)
                    {
                        Run.OrderStrike(Owner.Session.PartyId, Target);
                    }
                    else
                    {
                        Owner.Session.PracticeNote = "No visible enemy in the camera's view.";
                        Who.Logs.AddLog(Owner.Session.PracticeNote);
                    }
                }
        
                bool Interact = Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Enter, Held) || ActiveInputManager.InputConfirmPressed();
                bool Hop = Owner.Session.Hop;
                Owner.Session.Hop = false;
                MoveWish Wish = new MoveWish
                {
                    Stick = new Vector2(-DX, -DY),
                    Facing = BodyFacing.Travel,
                };
                if (Owner.Session.View == CameraStyle.Eyes || MouseHelper.InputRightButtonHold())
                {
                    Wish.Facing = BodyFacing.Camera;
                }
        
                GroundStep Step = Rig.Plan(Wish, ThirdPersonRig.YawOf(Who.RotationMatrix));
                DungeonOrders.Step(MapManager, Owner.Session, Step.Direction.X, Step.Direction.Y, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), false, Interact, Who, Strength, Hop, Wish.Facing == BodyFacing.Camera, Step.BodyYaw);
                Rig.FollowMovement(ThirdPersonRig.YawOf(Who.RotationMatrix), Wish.Facing == BodyFacing.Travel
                    && Who.Movement.MovementSpeed.LengthSquared() > 0.0001f, MouseHelper.InputRightButtonHold(), gameTime.ElapsedGameTime.TotalSeconds);
                CameraOffset = Rig.Offset();
                UpdateCamera(gameTime);
                Owner.EndKeys(Held);
                return;
            }
        
        
            CameraControl();
        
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
                bool Crouching = Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftControl) || Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightControl);
                if (Crouching)
                {
                    ControlledCharacter.Movement.CurrentPose = Pose.Crouch;
                }
                else if (ControlledCharacter.Movement.CurrentPose == Pose.Crouch)
                {
                    ControlledCharacter.Movement.CurrentPose = Pose.Stand;
                }
        
        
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
                    bool ShiftHeld = Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift) || Keys.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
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
                ControlledCharacter.Movement.Move(Step.Direction, Strength, DeltaTime, Face);
                Rig.FollowMovement(ThirdPersonRig.YawOf(ControlledCharacter.RotationMatrix), Wish.Facing == BodyFacing.Travel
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
        
        
            CameraOffset = Rig.Offset();
            UpdateCamera(gameTime);
            Owner.EndKeys(Held);
        }

        void ReadDungeonSpellHotkeys(PlayerCharacter Character, Microsoft.Xna.Framework.Input.KeyboardState Held)
        {
            if (Character.DungeonMind == null)
            {
                return;
            }
        
            for (int C = 0; C < 10; C++)
            {
                Microsoft.Xna.Framework.Input.Keys Key;
                if (C == 9)
                {
                    Key = Microsoft.Xna.Framework.Input.Keys.D0;
                }
                else
                {
                    Key = Microsoft.Xna.Framework.Input.Keys.D1 + C;
                }
                if (!Owner.KeyPressed(Key, Held))
                {
                    continue;
                }
        
                if (C >= Character.Combat.CombatSpellLoadout.Count)
                {
                    Owner.Session.PracticeNote = "No spell assigned to this hotbar slot.";
                    Character.Logs.AddLog(Owner.Session.PracticeNote);
                }
                else
                {
                    DungeonCombatPresentation.QuickCast(Character.DungeonMind, Character.Combat.CombatSpellLoadout[C], Camera, out string Feedback);
                    Owner.Session.PracticeNote = Feedback;
                }
        
                break;
            }
        }

        void ReadPlayKeys(Microsoft.Xna.Framework.Input.KeyboardState Held)
        {
            if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.O, Held))
            {
                MapManager.PushScreen(new OptionMenu());
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.F1, Held))
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.F1);
                if (Owner.Session.AdminOpen)
                {
                    AddToPanelListAndSelect(new ActionPanelAdminMenu(Owner, MapManager, ListActionMenuChoice));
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
            else if (Owner.JumpPressed())
            {
                Owner.Session.Jump();
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.V, Held))
            {
                Owner.CyclePlayPanel(this);
            }
            else if (!Owner.Session.InDungeon && Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.M, Held))
            {
                AddToPanelListAndSelect(new ActionPanelCities(Owner, MapManager, ListActionMenuChoice));
            }
            else if (!Owner.Session.InDungeon)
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
                    if (Owner.KeyPressed(ArrayNumbers[N], Held))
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
            InteractionContext Context = new InteractionContext
            {
                Area = Area,
                Home = MapManager.Home,
                Session = Owner.Session,
                EnterDungeon = () => DungeonOrders.Enter(MapManager.Home, Owner.Session, ControlledCharacter, Area),
            };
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

            List<InteractTarget> ListTargets = LifeOrder.Nearby(ControlledCharacter, ControlledCharacter.Position, Floor, ListFurniture2, ListPeople2, Context);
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

        static Vector3 Facing(PlayerCharacter Who)
        {
            return new Vector3(Who.RotationMatrix.M31, Who.RotationMatrix.M33, 0f);
        }

        private void UpdateCamera(GameTime gameTime)
        {
            double CameraFollowSpeed = 12;
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            PlayerCharacter Character;
            if ((Owner.Session != null && Owner.Session.InDungeon == true))
            {
                PartyMember SelectedPartyMember = MapManager.Home.Run().Party.Find(Owner.Session.PartyId);

                PlayerCharacter Body2 = null;

                if (SelectedPartyMember != null)
                {
                    Body2 = SelectedPartyMember.Body;
                }

                PlayerCharacter Body3 = Body2;

                if (Body3 != null)
                {
                    Character = Body3;
                }
                else
                {
                    Character = ControlledCharacter;
                }
            }
            else
            {
                Character = ControlledCharacter;
            }
            Vector3 TarterPosition = new Vector3(Character.Position.X, Character.Position.Z, Character.Position.Y);
            if ((Owner.Session == null || Owner.Session.InDungeon != true))
            {
                LifeSimCharacterParams SharedMapContex2 = Character.SharedMapContex;

                MapInfo CurrentMapInfo2 = null;

                if (SharedMapContex2 != null)
                {
                    CurrentMapInfo2 = SharedMapContex2.CurrentMapInfo;
                }

                TarterPosition = ChunkOrigin.Camera(CurrentMapInfo2, TarterPosition);
            }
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
                CameraOffset = Rig.Offset(0f, 2f);
                TargetOffset = new Vector3(0f, 8f, 0f);
            }
            else if (Style == CameraStyle.TopDown)
            {
                Camera.CameraPosition3D = TarterPosition + new Vector3(0f, 80f, 40f);
                Camera.LookAtTarget = TarterPosition;
                WorldAnchor.Look(Camera);
                Camera.CameraRotation = Camera.View;
                return;
            }

            Vector3 CameraPosition = TarterPosition + CameraOffset;
            Vector3 TarterPositionFinal = TarterPosition + TargetOffset;

            if (Camera.CameraPosition3D == Vector3.Zero)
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

            WorldAnchor.Look(Camera);
            Camera.CameraRotation = Camera.View;
        }

        internal void FrameCharacter()
        {
            Camera.CameraPosition3D = Vector3.Zero;
            CameraOffset = Rig.Offset();
            UpdateCamera(new GameTime());
        }

        private void CameraControl()
        {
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
            if ((Owner.Session != null && Owner.Session.InDungeon == true))
            {
                MapManager.BeginOverlay(g);
                PlayerCharacter Character;

                PartyMember SelectedPartyMember2 = MapManager.Home.Run().Party.Find(Owner.Session.PartyId);

                if (SelectedPartyMember2 != null)
                {
                    Character = SelectedPartyMember2.Body;
                }
                else
                {
                    Character = null;
                }
                TextHelper.DrawText(g, "1-0 spells | C/Y list | F aimed attack | X/Enter interact | V view | Hold Tab / D-pad Up needs", new Vector2(40, 20), Color.LightGray);
                string MovementHelp = "WASD move | Shift run | Shift+Alt sprint | Hold RMB look/strafe | Space jump/parkour/release | Ctrl crouch | Wheel zoom";
                TextHelper.DrawText(g, MovementHelp, new Vector2(40, 48), Color.LightGray);
                PlayerCharacter Character2 = Character;

                string CastingStatus2 = null;

                if (Character2 != null)
                {
                    DungeonCharacterMind DungeonMind2 = Character2.DungeonMind;
                    string CastingStatus3 = null;
                    if (DungeonMind2 != null)
                    {
                        CastingStatus3 = DungeonMind2.CastingStatus;
                    }
                
                    CastingStatus2 = CastingStatus3;
                }

                string CastingStatus4 = CastingStatus2;

                string CastingStatusOrDefault;

                if (CastingStatus4 != null)
                {
                    CastingStatusOrDefault = CastingStatus4;
                }
                else
                {
                    CastingStatusOrDefault = "";
                }

                TextHelper.DrawText(g, CastingStatusOrDefault, new Vector2(40, 72), Color.Gold);
                TextHelper.DrawText(g, DungeonView.HealthText(Character), new Vector2(40, 96), Color.White);
                TextHelper.DrawText(g, Owner.Session.PracticeNote, new Vector2(40, 120), Color.Gold);
                PlayerCharacter Character3 = Character;

                string CombatResult2 = null;

                if (Character3 != null)
                {
                    DungeonCharacterMind DungeonMind3 = Character3.DungeonMind;
                    string CombatResult3 = null;
                    if (DungeonMind3 != null)
                    {
                        CombatResult3 = DungeonMind3.CombatResult;
                    }
                
                    CombatResult2 = CombatResult3;
                }

                string CombatResult4 = CombatResult2;

                string CombatResultOrDefault;

                if (CombatResult4 != null)
                {
                    CombatResultOrDefault = CombatResult4;
                }
                else
                {
                    CombatResultOrDefault = "";
                }

                TextHelper.DrawText(g, CombatResultOrDefault, new Vector2(40, 144), Color.White);
                DungeonCombatPresentation.DrawHotbar(g, Character);
                if (GameScreen.sprPixel != null)
                {
                    int X = g.GraphicsDevice.Viewport.Width / 2;
                    int Y = g.GraphicsDevice.Viewport.Height / 2;
                    g.Draw(GameScreen.sprPixel, new Rectangle(X - 5, Y, 11, 1), Color.White);
                    g.Draw(GameScreen.sprPixel, new Rectangle(X, Y - 5, 1, 11), Color.White);
                }
            }
            else if (Owner.Session != null)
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
