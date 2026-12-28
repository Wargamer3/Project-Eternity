using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class ActionPanelLifeCursor : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "LifeCursor";

        int Floor;
        bool Grid = true;
        bool HasWorld;
        float WorldX;
        float WorldY;
        Vector3 Aim;
        FurnitureItem Aimed;
        PlayerCharacter AimedPerson;
        PlayerCharacter PointerPerson;
        FurnitureItem PointerFurniture;
        string Hint = "Arrows move";
        string LandNote;
        bool Follow;
        float FollowHeight = -1f;
        float? PickedHeight;
        MouseState PreviousMouse;
        bool HasMouse;
        readonly List<InteractTarget> Reachable;
        readonly List<FurnitureItem> Marked;

        public Vector3 AimPoint
        {
            get
            {
                return Aim;
            }
        }

        public int AimFloor
        {
            get
            {
                return Floor;
            }
        }

        public bool AimGrid
        {
            get
            {
                return Grid;
            }
        }

        public ActionPanelLifeCursor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            Reachable = new List<InteractTarget>();
            Marked = new List<FurnitureItem>();
        }

        public override void OnSelect()
        {
            PickedHeight = null;
            PointerPerson = null;
            PointerFurniture = null;
            ClearPointerAim();
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.LifeSelection;
            }
            if (Who != null && Who.SharedMapContex != null)
            {
                MapInfo Home = Who.SharedMapContex.CurrentMapInfo;
                Vector3 Shift = ChunkOrigin.Shift(Home);
                WorldX = Who.Position.X + Shift.X;
                WorldY = Who.Position.Y + Shift.Z;
                HasWorld = true;
                Floor = FloorUnder(Home, Who.Position);
            }

            EnsureCamera();
            if (!HasWorld)
            {
                SeedWorld();
            }

            SettleWorld();
            if (Owner.Session != null && Owner.Session.Practice != null)
            {
                Owner.OpenPracticeMenu();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.TakeToolKeys(this))
            {
                return;
            }

            if (Owner.Session != null && Owner.Session.Practice != null)
            {
                if (!HasWorld)
                {
                    SeedWorld();
                }

                SettleWorld();
                Owner.Session.WatchFight(Owner.Session.Practice.Fighter);
                Owner.OpenPracticeMenu();
                Owner.EndKeys();
                return;
            }

            if (Owner.KeyPressed(Keys.B))
            {
                BuildingZone Zone = BuildingZones.At(CurrentInfo(), Aim.X, Aim.Y);
                int Funds;
                if (Owner.Session == null)
                {
                    Funds = 0;
                }
                else
                {
                    Funds = Owner.Session.Funds;
                }
                string Buyer;
                if (Owner.Session == null)
                {
                    Buyer = null;
                }
                else
                {
                    Buyer = Owner.Session.HouseholdId;
                }
                if (DungeonOrders.Buy(Owner.Session, Zone))
                {
                    LandNote = "Bought the land";
                }
                else
                {
                    LandNote = PlotSale.Offer(Zone, Buyer, Funds);
                }
            }

            if (Owner.KeyPressed(Keys.I))
            {
                InviteHome(Owner.Session.LifeSelection);
            }

            MoveAim(gameTime);
            if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                Confirm(Aim);
            }

            Owner.EndKeys();
        }

        public void MoveAim(GameTime gameTime)
        {
            if (!HasWorld)
            {
                SeedWorld();
            }

            if (Owner.KeyPressed(Keys.F))
            {
                Follow = !Follow;
            }

            bool Nudge = ActiveInputManager.InputUpHold() || ActiveInputManager.InputDownHold() || ActiveInputManager.InputLeftHold() || ActiveInputManager.InputRightHold();
            if (Nudge)
            {
                Follow = false;
                PickedHeight = null;
                PointerPerson = null;
                PointerFurniture = null;
            }

            float Step = MapCursor.Speed * (float)gameTime.ElapsedGameTime.TotalSeconds;
            float Along = 0f;
            float Across = 0f;
            if (ActiveInputManager.InputUpHold())
            {
                Along += 1f;
            }
            else if (ActiveInputManager.InputDownHold())
            {
                Along -= 1f;
            }

            if (ActiveInputManager.InputLeftHold())
            {
                Across -= 1f;
            }
            else if (ActiveInputManager.InputRightHold())
            {
                Across += 1f;
            }

            if (Along != 0f || Across != 0f)
            {
                LifeSimFreeCamera Life = Owner.Camera as LifeSimFreeCamera;
                float Yaw;
                if (Life == null)
                {
                    Yaw = 0f;
                }
                else
                {
                    Yaw = Life.Yaw;
                }
                Vector3 Direction = LifeSimFreeCamera.GroundDirection(new Vector2(Across, -Along), Yaw);
                WorldX += Direction.X * Step;
                WorldY += Direction.Z * Step;
            }

            if (Owner.KeyPressed(Keys.G))
            {
                Grid = !Grid;
            }
            else if (Owner.PreviousPressed())
            {
                Floor = BuildFloor.Shift(Floor, -1);
                PickedHeight = null;
                PointerPerson = null;
                PointerFurniture = null;
                ClearPointerAim();
            }
            else if (Owner.NextPressed())
            {
                Floor = BuildFloor.Shift(Floor, 1);
                PickedHeight = null;
                PointerPerson = null;
                PointerFurniture = null;
                ClearPointerAim();
            }

            int? SelectedConstructionFloor;

            if (Floor > 0)
            {
                SelectedConstructionFloor = Floor;
            }
            else
            {
                SelectedConstructionFloor = (int? )null;
            }

            if (ReadPointerTarget(SelectedConstructionFloor, true, out ChunkSurfaceHit Hit))
            {
                Follow = false;
                Owner.Cursor.Place(Hit.Chunk, Hit.LocalPosition);
                WorldX = Hit.WorldPosition.X;
                WorldY = Hit.WorldPosition.Z;
                PickedHeight = Hit.WorldPosition.Y;
            }

            if (PointerMiss)
            {
                Follow = false;
            }

            SettleWorld();
        }

        void InviteHome(PlayerCharacter Who)
        {
            PartyMember Asker = MapManager.Home.Party.Find(Owner.Session.PartyId);
            if (Asker == null || Asker.Body == null || Who == null || Who == Asker.Body)
            {
                return;
            }

            int Residents = 0;
            for (int R = 0; R < MapManager.Home.Party.Roster.Count; R++)
            {
                PartyMember Member = MapManager.Home.Party.Roster[R];
                if (Member.Resident || Member.InParty)
                {
                    Residents++;
                }
            }

            CharacterRelationship Bond = Asker.Body.RelationshipWith(Who);
            if (!Social.CanInvite(Bond.Status, MapManager.Home.Stations.Beds, Residents))
            {
                return;
            }

            string SelectedId;

            if (Who.PartyId.Length > 0)
            {
                SelectedId = Who.PartyId;
            }
            else
            {
                SelectedId = Who.Name;
            }

            MapManager.Home.Party.InviteHome(SelectedId, Who.Name);
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            PointerPerson = null;
            PointerFurniture = null;
            bool Found = base.PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
            float Limit;
            if (Found)
            {
                Limit = Hit.Distance;
            }
            else
            {
                Limit = Distance;
            }
            if (!ConstructionFloor.HasValue && MapCursor.TryPickPerson(MapManager.UpdatedMaps, Ray, Limit, out PlayerCharacter Person, out ChunkSurfaceHit PersonHit))
            {
                PointerPerson = Person;
                Hit = PersonHit;
                return true;
            }

            if (Found)
            {
                PointerFurniture = Hit.Furniture;
            }

            return Found;
        }

        public LifeSimMap AimMap()
        {
            return CurrentMap();
        }

        void EnsureCamera()
        {
            if (GameScreen.GraphicsDevice == null || Owner.Camera is LifeSimFreeCamera)
            {
                return;
            }

            Owner.Camera = new LifeSimFreeCamera(GameScreen.GraphicsDevice, Owner);
        }

        internal static int FloorUnder(MapInfo Home, Vector3 Local)
        {
            if (Home != null)
            {
                List<Structure> ListNearby = new List<Structure>();
                List<PieceGroup> ListGroups = new List<PieceGroup>();
                StructureWorld.Near(Home, Local.X, Local.Y, Local.X, Local.Y, ListNearby, ListGroups);
                foreach (PieceGroup ActiveGroup in ListGroups)
                {
                    Vector3 WithinGroup = Local - ActiveGroup.Shift;
                    foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                    {
                        if (ActiveBuilding.WalkTriangleCount() > 0)
                        {
                            float Height = ActiveBuilding.WalkHeightAt(WithinGroup.X, WithinGroup.Y);
                            if (System.Math.Abs(WithinGroup.Z - Height) <= NavMeshLimits.CellHeight + PhysicsManager.CharacterMargin)
                            {
                                return ActiveBuilding.Floor;
                            }
                        }
                        foreach (BoxVolume ActiveSurface in ActiveBuilding.FloorSurfaces())
                        {
                            float SurfaceHeight = ActiveSurface.Position.Z + ActiveSurface.Height;
                            if (System.Math.Abs(WithinGroup.Z - SurfaceHeight) <= NavMeshLimits.CellHeight + PhysicsManager.CharacterMargin
                                && ActiveSurface.FootprintContains(WithinGroup.X, WithinGroup.Y))
                            {
                                return ActiveSurface.Floor;
                            }
                        }
                    }
                }
            }

            int Story = BuildFloor.Index(Local.Z);
            if (Home == null || Home.Heights == null)
            {
                return Story;
            }

            float Feet = HeightField.Feet(Home, Local.X, Local.Y);
            float StoryHeight = BuildFloor.Surface(Story);
            float FromGround = Local.Z - Feet;
            if (FromGround < 0f)
            {
                FromGround = -FromGround;
            }

            float FromStory = Local.Z - StoryHeight;
            if (FromStory < 0f)
            {
                FromStory = -FromStory;
            }

            if (FromGround <= FromStory)
            {
                return 0;
            }

            return Story;
        }

    }
}
