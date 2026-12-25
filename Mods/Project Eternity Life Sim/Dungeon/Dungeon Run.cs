using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DungeonPersonKind { Monster, Explorer, Captive, }

    public class DungeonSpawn
    {
        public int X;
        public int Y;
        public DungeonPersonKind Kind;
        public string Name;
        public string Model;
        public int HP = 12;
        public int Purse;
        public string Drop;
        public bool Paid;
        public bool Freed;
        // Whether it carries a key of the floor.
        public bool HoldsKey;
        public LifeSkill Trade;
        public PlayerCharacter Body;
    }

    public partial class DungeonRun
    {
        public int GenerationVersion = DungeonGenerator.Version;
        internal Guid EntranceId;
        // What every generated floor is like. Each room of a drawn one has its own.
        public DungeonTheme Theme;
        public int Seed = 1;
        readonly Dictionary<int, PreparedFloor> Prepared;
        const int GeneratedFloorCount = 8;
        public int FloorCount = GeneratedFloorCount;
        public int Width = 32;
        public int Height = 32;
        public int Wing;
        // The floors when they are drawn by hand. Null for those the seed gives. SetDrawing changes them.
        public DungeonDrawing Drawing;
        public readonly Dictionary<int, DungeonFloor> Floors;
        public DungeonParty Party;
        public readonly Dictionary<string, int> FloorOf;
        public readonly Dictionary<string, int> CellX;
        public readonly Dictionary<string, int> CellY;
        public readonly Dictionary<string, float> PosX;
        public readonly Dictionary<string, float> PosY;
        public readonly Dictionary<string, float> Facing;
        public readonly Dictionary<string, float> Altitude;
        public readonly Dictionary<string, float> Lift;
        sealed class PreparedFloor
        {
            public DungeonTheme Theme;
            public int Seed, Width, Height, Count, Version, X, Y;
            public System.Threading.Tasks.Task<DungeonFloor> Job;
        }
        public bool IsPrepared(int Index)
        {
            return Prepared.TryGetValue(Index, out PreparedFloor P) && P.Job.IsCompletedSuccessfully;
        }

        public DungeonFloor Visit(int Index)
        {
            if (Index < 0 || Index >= FloorCount)
            {
                return null;
            }

            DungeonFloor Floor;
            if (Floors.TryGetValue(Index, out Floor) && Floor.Cells != null)
            {
                Floor.EntranceId = EntranceId;
                PrepareNext(Floor);
                return Floor;
            }

            if (Drawing != null)
            {
                Floor = new DungeonDrawnBuilder(Drawing.ListFloor[Index], Index, Seed).Build(Wing);
                Floor.EntranceId = EntranceId;
                Floors[Index] = Floor;
                return Floor;
            }

            int LinkX = -1;
            int LinkY = -1;
            if (Index > 0)
            {
                DungeonFloor Below = Visit(Index - 1);
                LinkX = Below.DownX;
                LinkY = Below.DownY;
            }

            if (Prepared.TryGetValue(Index, out PreparedFloor Pending) && Pending.Theme == Theme && Pending.Seed == Seed && Pending.Width == Width && Pending.Height == Height
                && Pending.Count == FloorCount && Pending.Version == GenerationVersion && Pending.X == LinkX && Pending.Y == LinkY)
            {
                Prepared.Remove(Index); Floor = Pending.Job.GetAwaiter().GetResult();
            }
            else
            {
                Prepared.Remove(Index);
                if (GenerationVersion == 0)
                {
                    Floor = LegacyDungeonGenerator.Build(Seed, Index, FloorCount, Width, Height, LinkX, LinkY);
                }
                else
                {
                    Floor = DungeonGenerator.Build(Theme, Seed, Index, FloorCount, Width, Height, LinkX, LinkY);
                }
            }
            Floor.EntranceId = EntranceId;
            GiveThemes(Floor);
            Floor.ChooseRoomKinds();
            DungeonDress.Fill(Floor, Seed + Index * 13, Wing);
            if (GenerationVersion != 0)
            {
                new DungeonFountainRooms(Floor, Floor.VisualSeed).SetFountains();
                new DungeonLocksmith(Floor, Floor.VisualSeed).Close();
            }

            Floors[Index] = Floor;
            PrepareNext(Floor);
            return Floor;
        }

        void PrepareNext(DungeonFloor Floor)
        {
            int Next = Floor.Index + 1;
            if (Drawing != null || GenerationVersion == 0 || Next >= FloorCount || Floors.ContainsKey(Next) || Prepared.Count > 0 || Floor.DownX < 0)
            {
                return;
            }
        
            PreparedFloor P = new PreparedFloor
            { Theme = Theme, Seed = Seed, Width = Width, Height = Height, Count = FloorCount, Version = GenerationVersion, X = Floor.DownX, Y = Floor.DownY };
            // Worker owns only a CPU layout snapshot. Characters, loot and GPU resources stay on the main thread.
            P.Job = System.Threading.Tasks.Task.Run(() => DungeonGenerator.Build(P.Theme, P.Seed, Next, P.Count, P.Width, P.Height, P.X, P.Y));
            Prepared[Next] = P;
        }

        public HashSet<int> AwakeFloors()
        {
            HashSet<int> Awake = new HashSet<int>();
            for (int R = 0; R < Party.Roster.Count; R++)
            {
                PartyMember Who = Party.Roster[R];
                int Floor;
                if (Who.Seat < 0 || !FloorOf.TryGetValue(Who.Id, out Floor))
                {
                    continue;
                }

                if (Floor >= 0)
                {
                    Awake.Add(Floor);
                }
            }

            return Awake;
        }

        // Each room is built like the whole dungeon, or like it was drawn.
        public void GiveThemes(DungeonFloor Floor)
        {
            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                Floor.RoomDetails[R].Theme = Theme;
                if (Drawing != null)
                {
                    Floor.RoomDetails[R].Theme = Drawing.ListFloor[Floor.Index].ListRoom[R].Theme;
                }
            }
        }

        // The dungeon becomes the drawn one, or for null the one its seed gives. The floors that are still drawn the same stay as people left them.
        public void SetDrawing(DungeonDrawing NewDrawing)
        {
            foreach (int FloorIndex in new List<int>(Floors.Keys))
            {
                if (Drawing == null || NewDrawing == null || !NewDrawing.HasSameFloor(Drawing, FloorIndex))
                {
                    Floors.Remove(FloorIndex);
                }
            }

            Prepared.Clear();
            Drawing = NewDrawing;
            FloorCount = GeneratedFloorCount;
            if (Drawing != null)
            {
                FloorCount = Drawing.ListFloor.Count;
            }
        }

        // The seed says what the dungeon is like.
        public void ChooseLayout(int NewSeed)
        {
            ChooseLayout(DungeonTheme.GetTheme(NewSeed), NewSeed);
        }

        // The theme says how large the floors are.
        public void ChooseLayout(DungeonTheme NewTheme, int NewSeed)
        {
            Theme = NewTheme;
            Seed = NewSeed;
            Width = Theme.Architect.FloorWidth;
            Height = Theme.Architect.FloorHeight;
        }

        internal void Regenerate(DungeonTheme NewTheme, int NewSeed)
        {
            List<string> ListOccupants = new List<string>(FloorOf.Keys);
            ReleaseCharacters();
            Prepared.Clear();
            Floors.Clear();
            ChooseLayout(NewTheme, NewSeed);
            GenerationVersion = DungeonGenerator.Version;
            DungeonFloor Entrance = Visit(0);
            foreach (string Id in ListOccupants)
            {
                Place(Id, 0, Entrance.EntryX, Entrance.EntryY);
            }
        }

        // Whether a floor is still this dungeon's, and not one a regeneration replaced.
        public bool HoldsFloor(DungeonFloor Floor)
        {
            DungeonFloor Held;
            return Floors.TryGetValue(Floor.Index, out Held) && Held == Floor;
        }

        // Puts a party member on a cell of a floor, with the followers who stood on the member's floor, as the editor's test placement.
        public void MoveParty(string LeadId, int FloorIndex, int X, int Y)
        {
            int FromFloor;
            if (!FloorOf.TryGetValue(LeadId, out FromFloor))
            {
                return;
            }
            Place(LeadId, FloorIndex, X, Y);
            BringFollowers(LeadId, FromFloor, FloorIndex, CellX[LeadId], CellY[LeadId]);
        }

        internal void ReleaseCharacters()
        {
            foreach (DungeonCharacterMind PartyMind in Minds.Values)
            {
                PartyMind.Leave();
            }
            Minds.Clear();
            foreach (DungeonCharacterMind CreatureMind in MonsterMinds.Values)
            {
                CreatureMind.Leave();
            }
            MonsterMinds.Clear();
            FloorOf.Clear();
            CellX.Clear();
            CellY.Clear();
            PosX.Clear();
            PosY.Clear();
            Altitude.Clear();
            Facing.Clear();
            Lift.Clear();
            RescuedMembers.Clear();
        }

        public bool Enter(string Id)
        {
            PartyMember Who = Party.Find(Id);
            if (Who == null)
            {
                return false;
            }
            RescuedMembers.Remove(Id);

            DungeonFloor Ground = Visit(0);
            int X = Ground.EntryX;
            int Y = Ground.EntryY;
            DungeonCell Beside = Landing(Ground, X, Y);
            if (Beside != null)
            {
                X = Beside.X;
                Y = Beside.Y;
            }

            Place(Id, 0, X, Y);
            if (Who == Party.Lead())
            {
                BringFollowers(Who.Id, -1, 0, X, Y);
            }

            return true;
        }

        public bool Climb(string Id)
        {
            int FloorIndex;
            int X;
            int Y;
            if (!FloorOf.TryGetValue(Id, out FloorIndex) || !CellX.TryGetValue(Id, out X) || !CellY.TryGetValue(Id, out Y))
            {
                return false;
            }

            DungeonFloor Floor = Visit(FloorIndex);
            DungeonCell Cell;
            if (Floor == null)
            {
                Cell = null;
            }
            else
            {
                Cell = Floor.At(X, Y);
            }
            if (Cell == null)
            {
                return false;
            }

            PartyMember Who = Party.Find(Id);
            bool Lead = Who != null && Who == Party.Lead();
            if (Cell.Role == DungeonRole.StairUp && Floor.Index == 0 && Floor.EntryLeaves)
            {
                LeaveWithParty(Id);
                return true;
            }

            if (Cell.Role == DungeonRole.StairDown && Floor.DownX == X && Floor.DownY == Y)
            {
                DungeonFloor Next = Visit(Floor.Index + 1);
                if (Next == null)
                {
                    return false;
                }

                Place(Id, Next.Index, Next.UpX, Next.UpY);
                if (Lead)
                {
                    BringFollowers(Id, FloorIndex, Next.Index, Next.UpX, Next.UpY);
                }

                return true;
            }

            if (Cell.Role == DungeonRole.StairUp && Floor.Index > 0)
            {
                DungeonFloor Previous = Visit(Floor.Index - 1);
                Place(Id, Previous.Index, Previous.DownX, Previous.DownY);
                if (Lead)
                {
                    BringFollowers(Id, FloorIndex, Previous.Index, Previous.DownX, Previous.DownY);
                }

                return true;
            }

            return false;
        }

        public bool OrderMove(string Id, int X, int Y)
        {
            int FloorIndex;
            int FromX;
            int FromY;
            if (!FloorOf.TryGetValue(Id, out FloorIndex) || !CellX.TryGetValue(Id, out FromX) || !CellY.TryGetValue(Id, out FromY))
            {
                return false;
            }

            DungeonFloor Floor = Visit(FloorIndex);
            if (Floor == null || !Floor.Reaches(FromX, FromY, X, Y))
            {
                return false;
            }

            PlayerCharacter Body;

            PartyMember SelectedPartyMember = Party.Find(Id);

            if (SelectedPartyMember != null)
            {
                Body = SelectedPartyMember.Body;
            }
            else
            {
                Body = null;
            }
            Vector3 Destination = new Vector3((X + 0.5f) * DungeonView.Cell, (Y + 0.5f) * DungeonView.Cell, 0f);
            Destination.Z = GroundAt(Floor, Destination.X, Destination.Y);
            if (!BodySpaceFree(Floor, Body, Destination))
            {
                if (Body != null)
                {
                    Body.Logs.AddLog("Could not move: the dungeon destination is occupied.");
                }
                return false;
            }

            Place(Id, FloorIndex, X, Y);
            return true;
        }

        public void Nudge(string Id, float WishX, float WishY, float Seconds)
        {
            Settle(Id);
            int FloorIndex;
            if (!FloorOf.TryGetValue(Id, out FloorIndex) || !PosX.ContainsKey(Id))
            {
                return;
            }

            float Length = (float)Math.Sqrt(WishX * WishX + WishY * WishY);
            if (Length > 1f)
            {
                WishX /= Length;
                WishY /= Length;
            }

            if (Length > 0.01f)
            {
                Facing[Id] = (float)Math.Atan2(WishX, WishY);
            }

            if (Seconds < 0f)
            {
                Seconds = 0f;
            }

            DungeonFloor Floor = Visit(FloorIndex);
            float Speed = 90f;
            float NextX = PosX[Id] + WishX * Speed * Seconds;
            float NextY = PosY[Id] + WishY * Speed * Seconds;
            if (Fits(Floor, NextX, PosY[Id]))
            {
                PosX[Id] = NextX;
            }

            if (Fits(Floor, PosX[Id], NextY))
            {
                PosY[Id] = NextY;
            }

            CellX[Id] = (int)Math.Floor(PosX[Id] / DungeonView.Cell);
            CellY[Id] = (int)Math.Floor(PosY[Id] / DungeonView.Cell);
        }

        public void Stride(string Id, PlayerCharacter Who, float WishX, float WishY, float Strength, float Seconds, bool Jump, float MaximumDistance = float.PositiveInfinity, bool HoldFacing = false,
            float FacingYaw = 0f)
        {
            if (Who != null && Who.Combat.Incapacitated)
            {
                return;
            }

            if (Who == null)
            {
                Nudge(Id, WishX, WishY, Seconds);
                return;
            }

            Settle(Id);
            int FloorIndex;
            if (!FloorOf.TryGetValue(Id, out FloorIndex) || !PosX.ContainsKey(Id))
            {
                return;
            }

            DungeonFloor Floor = Visit(FloorIndex);
            float Z;
            if (Altitude.TryGetValue(Id, out float Height))
            {
                Z = Height;
            }
            else
            {
                Z = GroundAt(Floor, PosX[Id], PosY[Id]);
            }
            float Up;
            if (Lift.TryGetValue(Id, out float Velocity))
            {
                Up = Velocity;
            }
            else
            {
                Up = 0f;
            }
            MoveCharacter(Floor, Who, new Vector3(PosX[Id], PosY[Id], Z), ref Up, WishX, WishY, Strength, Seconds, Jump, MaximumDistance, HoldFacing, FacingYaw);
            PosX[Id] = Who.Position.X;
            PosY[Id] = Who.Position.Y;
            CellX[Id] = (int)Math.Floor(PosX[Id] / DungeonView.Cell);
            CellY[Id] = (int)Math.Floor(PosY[Id] / DungeonView.Cell);
            Facing[Id] = (float)Math.Atan2(-Who.RotationMatrix.M13, Who.RotationMatrix.M33);
            Altitude[Id] = Who.Position.Z;
            Lift[Id] = Up;
        }

        internal void MoveCharacter(DungeonFloor Floor, PlayerCharacter Who, Vector3 Position, ref float Up, float WishX, float WishY, float Strength, float Seconds, bool Jump, float MaximumDistance,
            bool HoldFacing = false, float FacingYaw = 0f)
        {
            if (Who.Combat.Incapacitated)
            {
                return;
            }

            if (Seconds < 0f)
            {
                Seconds = 0f;
            }

            float Length = (float)Math.Sqrt(WishX * WishX + WishY * WishY);
            Vector3 Wish = Vector3.Zero;
            if (Length > 1f)
            {
                Wish = new Vector3(WishX / Length, WishY / Length, 0f);
            }
            else if (Length > 0.01f)
            {
                Wish = new Vector3(WishX, WishY, 0f);
            }

            float Z = Position.Z;
            Who.Position = Position;
            System.Numerics.Vector3 BraceVelocity = new System.Numerics.Vector3(Who.Movement.MovementSpeed.X, 0f, Who.Movement.MovementSpeed.Y);
            System.Numerics.Vector3 BraceWish = new System.Numerics.Vector3(Wish.X, 0f, Wish.Y) * Strength * Who.Movement.BaseMoveSpeed;
            Who.Movement.WallBrace.ObserveDungeon(Floor, Who, BraceVelocity, BraceWish, Seconds);
            Who.Movement.DungeonPose = true;
            Who.Movement.ExternalSpeed = Vector3.Zero;
            bool IgnoredSolids = Who.Movement.IgnoreTownSolids;
            Who.Movement.IgnoreTownSolids = true;
            try
            {
                float UsedStrength = Strength * Who.Movement.WallBrace.MovementScale;
                if (Wish == Vector3.Zero)
                {
                    UsedStrength = 0f;
                }
                if (HoldFacing)
                {
                    Who.Movement.Move(Wish, UsedStrength, Seconds, FacingYaw, MaximumDistance);
                }
                else
                {
                    Who.Movement.Move(Wish, UsedStrength, Seconds, null, MaximumDistance);
                }
            }
            finally
            {
                Who.Movement.IgnoreTownSolids = IgnoredSolids;
            }

            float NextX = Who.Position.X;
            float NextY = Who.Position.Y;
            Who.Position = Position;
            bool WallAir = Who.Movement.CurrentPose == Pose.MidAir;
            System.Numerics.Vector3 AirVelocity = new System.Numerics.Vector3(Who.Movement.MovementSpeed.X, Up, Who.Movement.MovementSpeed.Y);
            if (Who.Movement.WallRun.Advance(Who, null, Floor, AirVelocity, BraceWish, WallAir, Jump && WallAir, Seconds, out System.Numerics.Vector3 WallVelocity))
            {
                Vector2 Delta = new Vector2(WallVelocity.X, WallVelocity.Z) * Seconds;
                if (Delta.Length() > MaximumDistance && Delta.LengthSquared() > 0f)
                {
                    Delta = Vector2.Normalize(Delta) * MaximumDistance;
                }
                NextX = Position.X + Delta.X;
                NextY = Position.Y + Delta.Y;
                Who.Movement.MovementSpeed = new Vector3(WallVelocity.X, WallVelocity.Z, 0f);
                Up = WallVelocity.Y;
            }

            if (!ClearMove(Floor, Position.X, Position.Y, NextX, Position.Y))
            {
                NextX = Position.X;
                Who.Movement.MovementSpeed = new Vector3(0f, Who.Movement.MovementSpeed.Y, 0f);
            }

            if (!ClearMove(Floor, NextX, Position.Y, NextX, NextY))
            {
                NextY = Position.Y;
                Who.Movement.MovementSpeed = new Vector3(Who.Movement.MovementSpeed.X, 0f, 0f);
            }

            float Ground = GroundAt(Floor, NextX, NextY);

            bool Air = Who.Movement.CurrentPose == Pose.MidAir;
            bool Supported = Z <= Ground + 2f && Up <= 4f;
            if (!JumpMotion.UsesGroundBody(Who))
            {
                Who.Movement.Jumping.Reset();
            }
            if (Jump && !Air && Supported && Who.Movement.Body.CanJump && JumpMotion.UsesGroundBody(Who) && Who.Movement.Jumping.Phase != JumpPhases.Preparing)
            {
                Who.Movement.Jumping.BeginJump(Who, new Vector2(Who.Movement.MovementSpeed.X, Who.Movement.MovementSpeed.Y).Length());
            }
            if (Who.Movement.Jumping.AdvanceLaunch(Seconds) && Supported)
            {
                Up = CharacterMotion.JumpVelocity;
                Air = true;
                Who.Movement.CurrentPose = Pose.MidAir;
            }

            if (!Air && Z > Ground + 10f)
            {
                Air = true;
                Up = 0f;
                Who.Movement.CurrentPose = Pose.MidAir;
            }

            if (Air)
            {
                Up -= CharacterMotion.Gravity * Seconds;
                Z += Up * Seconds;
                if (Z <= Ground)
                {
                    Z = Ground;
                    Up = 0f;
                    Who.Movement.CurrentPose = Pose.Stand;
                }
            }
            else
            {
                Z = Ground;
                Up = 0f;
            }

            Vector3 NextPosition = new Vector3(NextX, NextY, Z);
            float Fraction = BodyMoveFraction(Floor, Who, Position, NextPosition);
            Who.Position = Vector3.Lerp(Position, NextPosition, Fraction);
            if (Fraction < 1f)
            {
                Who.Movement.MovementSpeed = Vector3.Zero;
            }

            Who.Movement.Jumping.Observe(Who, Who.Movement.CurrentPose != Pose.MidAir, Up, Seconds);
            // Shared distance-driven locomotion adapts its feet to the stair surface.

            Who.Movement.DungeonPose = true;
        }

        internal IEnumerable<KeyValuePair<PlayerCharacter, Vector3>> FloorBodies(DungeonFloor Floor)
        {
            foreach (PartyMember ActiveMember in Party.Roster)
            {
                if (ActiveMember.Body == null || !FloorOf.TryGetValue(ActiveMember.Id, out int Index) || Index != Floor.Index || !PosX.TryGetValue(ActiveMember.Id, out float X)
                    || !PosY.TryGetValue(ActiveMember.Id, out float Y))
                {
                    continue;
                }

                float Z;
                if (Altitude.TryGetValue(ActiveMember.Id, out float Height))
                {
                    Z = Height;
                }
                else
                {
                    Z = GroundAt(Floor, X, Y);
                }
                yield return new KeyValuePair<PlayerCharacter, Vector3>(ActiveMember.Body, new Vector3(X, Y, Z));
            }

            foreach (DungeonSpawn ActiveSpawn in Floor.Spawns)
            {
                if (ActiveSpawn.Body != null)
                {
                    yield return new KeyValuePair<PlayerCharacter, Vector3>(ActiveSpawn.Body, ActiveSpawn.Body.Position);
                }
            }
        }

        public float BodyMoveFraction(DungeonFloor Floor, PlayerCharacter Who, Vector3 From, Vector3 To)
        {
            const float Separation = PhysicsManager.CharacterRadius * 2f;
            Vector3 Delta = To - From;
            float LengthSquared = Delta.X * Delta.X + Delta.Y * Delta.Y;
            float Fraction = 1f;
            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in FloorBodies(Floor))
            {
                if (ActiveBody.Key == Who || ActiveBody.Key.CurrentHP <= 0 || ActiveBody.Key.Combat.Dead)
                {
                    continue;
                }

                Vector3 Offset = From - ActiveBody.Value;
                float Start = 0f;
                float End = Fraction;
                if (Math.Abs(Delta.Z) < 0.0001f)
                {
                    if (Math.Abs(Offset.Z) >= PhysicsManager.CharacterLength)
                    {
                        continue;
                    }
                }
                else
                {
                    float Low = (-PhysicsManager.CharacterLength - Offset.Z) / Delta.Z;
                    float High = (PhysicsManager.CharacterLength - Offset.Z) / Delta.Z;
                    Start = Math.Max(Start, Math.Min(Low, High));
                    End = Math.Min(End, Math.Max(Low, High));
                    if (Start >= End)
                    {
                        continue;
                    }
                }

                float DistanceSquared = Offset.X * Offset.X + Offset.Y * Offset.Y;
                float Dot = Offset.X * Delta.X + Offset.Y * Delta.Y;
                if (DistanceSquared < Separation * Separation && Start == 0f && Dot >= 0f)
                {
                    // Permit escape from pre-existing overlap, but never movement deeper into it.
                    continue;
                }

                if (LengthSquared <= 0.0001f)
                {
                    if (DistanceSquared < Separation * Separation)
                    {
                        Fraction = Math.Min(Fraction, Start);
                    }

                    continue;
                }

                float Discriminant = Dot * Dot - LengthSquared * (DistanceSquared - Separation * Separation);
                if (Discriminant <= 0f)
                {
                    continue;
                }

                float Root = (float)Math.Sqrt(Discriminant);
                float Contact = Math.Max(Start, (-Dot - Root) / LengthSquared);
                float Exit = Math.Min(End, (-Dot + Root) / LengthSquared);
                if (Contact < Exit)
                {
                    Fraction = Math.Min(Fraction, Math.Max(0f, Contact - 0.001f / (float)Math.Sqrt(LengthSquared)));
                }
            }

            return Fraction;
        }

        internal bool BodySpaceFree(DungeonFloor Floor, PlayerCharacter Who, Vector3 Position)
        {
            const float Separation = PhysicsManager.CharacterRadius * 2f;
            foreach (KeyValuePair<PlayerCharacter, Vector3> ActiveBody in FloorBodies(Floor))
            {
                if (ActiveBody.Key == Who || ActiveBody.Key.CurrentHP <= 0 || ActiveBody.Key.Combat.Dead || Math.Abs(ActiveBody.Value.Z - Position.Z) >= PhysicsManager.CharacterLength)
                {
                    continue;
                }

                Vector2 Offset = new Vector2(Position.X - ActiveBody.Value.X, Position.Y - ActiveBody.Value.Y);
                if (Offset.LengthSquared() < Separation * Separation)
                {
                    return false;
                }
            }

            return true;
        }

        static void PoseCharacter(PlayerCharacter Who, DungeonFloor Floor, GameTime Time)
        {
            Who.Animation.PlayClipForBodyState(Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            if (Who.Animation.BodyModel != null)
            {
                MapInfo Here;
                if (Who.SharedMapContex == null)
                {
                    Here = null;
                }
                else
                {
                    Here = Who.SharedMapContex.CurrentMapInfo;
                }
                if (Who.Animation.BodySprings != null)
                {
                    Who.Animation.BodySprings.World = Who.Rendering.GetBodyWorld(ChunkOrigin.Shift(Here));
                    Who.Animation.BodySprings.Seconds = (float)Time.ElapsedGameTime.TotalSeconds;
                }

                DungeonFloor Under = Floor;
                Who.Movement.Locomotion.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Movement.Sneak.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds), ChunkOrigin.Shift(Here), (float X, float Y) => DungeonContact(Under, X, Y));
                Who.Movement.Jumping.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Movement.WallRun.PoseBody(Who);
                Who.Movement.OneHandedMovement.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Movement.TwoHandedMovement.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Movement.ShieldMovement.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Animation.SecondWeapon.PoseBody(Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                Who.Movement.TraversalEquipment.PoseBody(Who, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
                FootPlant.Apply(Who, ChunkOrigin.Shift(Here), (X, Y) => DungeonContact(Under, X, Y));
                Who.Movement.WallBrace.PoseBody(Who);
                if (Who.Animation.BodySprings != null)
                {
                    Who.Animation.BodySprings.Pose(Who.Animation.BodyModel);
                }

                Who.Animation.PoseFace(Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            }
        }

        static GroundContact DungeonContact(DungeonFloor Floor, float X, float Y)
        {
            const float Step = 0.25f;
            float Height = GroundAt(Floor, X, Y);
            float SlopeX = (GroundAt(Floor, X + Step, Y) - Height) / Step;
            float SlopeY = (GroundAt(Floor, X, Y + Step) - Height) / Step;
            // A discontinuous riser is not a surface to tilt the sole against.
            if (MathF.Abs(SlopeX) > 1.5f)
            {
                SlopeX = 0f;
            }
        
            if (MathF.Abs(SlopeY) > 1.5f)
            {
                SlopeY = 0f;
            }
        
            return new GroundContact(Height, SlopeX, SlopeY);
        }

        public static float GroundAt(DungeonFloor Floor, float X, float Y)
        {
            if (Floor == null)
            {
                return 0f;
            }

            int CellX = (int)Math.Floor(X / DungeonView.Cell);
            int CellY = (int)Math.Floor(Y / DungeonView.Cell);
            DungeonCell Cell = Floor.At(CellX, CellY);
            if (Cell == null || !Cell.Walkable())
            {
                return 0f;
            }

            float Base = Cell.Height * DungeonView.Rise;
            int DX;
            int DY;
            float Rise;
            float Angle;
            if (Cell.Role != DungeonRole.Step || !StairAim(Floor, Cell, true, out DX, out DY, out Rise, out Angle) || Rise <= 0f)
            {
                return Base;
            }

            float LocalX = (X - CellX * DungeonView.Cell) / DungeonView.Cell;
            float LocalY = (Y - CellY * DungeonView.Cell) / DungeonView.Cell;
            float Along;
            if (DX != 0)
            {
                Along = LocalX;
            }
            else
            {
                Along = LocalY;
            }
            if (DX < 0 || DY < 0)
            {
                Along = 1f - Along;
            }

            if (Along < 0f)
            {
                Along = 0f;
            }
            else if (Along > 1f)
            {
                Along = 1f;
            }

            return Base + Along * Rise;
        }

        public static bool StairAim(DungeonFloor Floor, DungeonCell Cell, bool Upward, out int DX, out int DY, out float Rise, out float Angle)
        {
            DX = 0;
            DY = 0;
            Rise = 0f;
            Angle = 0f;
            if (Floor == null || Cell == null)
            {
                return false;
            }

            int[] ArrayStepX = new int[] { 1, -1, 0, 0 };
            int[] ArrayStepY = new int[] { 0, 0, 1, -1 };
            float[] ArrayStepAngle = new float[] { -MathHelper.PiOver2, MathHelper.PiOver2, 0f, MathHelper.Pi };
            int Best = -1;
            int BestRise;
            if (Upward)
            {
                BestRise = 0;
            }
            else
            {
                BestRise = -1;
            }
            for (int S = 0; S < 4; S++)
            {
                DungeonCell Next = Floor.At(Cell.X + ArrayStepX[S], Cell.Y + ArrayStepY[S]);
                if (Next == null || !Next.Walkable())
                {
                    continue;
                }

                int Delta = Next.Height - Cell.Height;
                if (Upward)
                {
                    if (Delta > BestRise)
                    {
                        Best = S;
                        BestRise = Delta;
                    }
                }
                else if (Best < 0)
                {
                    Best = S;
                    BestRise = Delta;
                }
            }

            if (Best < 0)
            {
                return false;
            }

            DX = ArrayStepX[Best];
            DY = ArrayStepY[Best];
            Rise = BestRise * DungeonView.Rise;
            float AngleAdjustment;

            if (Upward)
            {
                AngleAdjustment = MathHelper.Pi;
            }
            else
            {
                AngleAdjustment = 0f;
            }

            Angle = ArrayStepAngle[Best] + (AngleAdjustment);
            return true;
        }

        public void Settle(string Id)
        {
            if (string.IsNullOrEmpty(Id) || PosX.ContainsKey(Id))
            {
                return;
            }

            int X;
            int Y;
            if (!CellX.TryGetValue(Id, out X) || !CellY.TryGetValue(Id, out Y))
            {
                return;
            }

            PosX[Id] = (X + 0.5f) * DungeonView.Cell;
            PosY[Id] = (Y + 0.5f) * DungeonView.Cell;
        }

        static bool Fits(DungeonFloor Floor, float X, float Y)
        {
            float Reach = PhysicsManager.CharacterRadius;
            return DungeonObjects.Fits(Floor, X, Y) && Open(Floor, X - Reach, Y - Reach) && Open(Floor, X + Reach, Y - Reach) && Open(Floor, X - Reach, Y + Reach) && Open(Floor, X + Reach, Y + Reach);
        }

        internal static bool ClearMove(DungeonFloor Floor, float FromX, float FromY, float ToX, float ToY)
        {
            int Samples = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(ToX - FromX), Math.Abs(ToY - FromY)) / 4f));
            DungeonCell Previous = Floor.At((int)(FromX / DungeonView.Cell), (int)(FromY / DungeonView.Cell));
            for (int I = 1; I <= Samples; I++)
            {
                float X = MathHelper.Lerp(FromX, ToX, I / (float)Samples);
                float Y = MathHelper.Lerp(FromY, ToY, I / (float)Samples);
                DungeonCell Next = Floor.At((int)Math.Floor(X / DungeonView.Cell), (int)Math.Floor(Y / DungeonView.Cell));
                if (!Fits(Floor, X, Y) || !DungeonFloor.CanCross(Previous, Next))
                {
                    return false;
                }

                Previous = Next;
            }

            return true;
        }

        static bool Open(DungeonFloor Floor, float X, float Y)
        {
            if (Floor == null)
            {
                return false;
            }

            DungeonCell Cell = Floor.At((int)Math.Floor(X / DungeonView.Cell), (int)Math.Floor(Y / DungeonView.Cell));
            return Cell != null && Cell.Walkable();
        }

        static DungeonCell Landing(DungeonFloor Floor, int X, int Y)
        {
            int[] ArrayDX = new int[] { 1, -1, 0, 0 };
            int[] ArrayDY = new int[] { 0, 0, 1, -1 };
            for (int D = 0; D < 4; D++)
            {
                DungeonCell Next = Floor.At(X + ArrayDX[D], Y + ArrayDY[D]);
                if (Next != null && Next.Walkable() && Next.Role != DungeonRole.StairUp && Next.Role != DungeonRole.StairDown)
                {
                    return Next;
                }
            }

            return null;
        }

        // Takes a member out of the dungeon, with the followers on its floor when it leads the party.
        public void LeaveWithParty(string Id)
        {
            int FloorIndex = FloorOf[Id];
            LeaveDungeon(Id);
            PartyMember LeavingMember = Party.Find(Id);
            if (LeavingMember != null && LeavingMember == Party.Lead())
            {
                BringFollowers(Id, FloorIndex, -1, 0, 0);
            }
        }

        void BringFollowers(string LeadId, int FromFloor, int ToFloor, int X, int Y)
        {
            for (int R = 0; R < Party.Roster.Count; R++)
            {
                PartyMember Who = Party.Roster[R];
                int Floor;
                if (!Who.InParty || Who.Seat >= 0 || Who.Id == LeadId || Who.Resident)
                {
                    continue;
                }

                if (Who.Body != null && Who.Body.DungeonMind != null && Who.Body.DungeonMind.Run != this)
                {
                    continue;
                }
                if (FromFloor >= 0 && (!FloorOf.TryGetValue(Who.Id, out Floor) || Floor != FromFloor))
                {
                    continue;
                }

                if (ToFloor < 0)
                {
                    LeaveDungeon(Who.Id);
                }
                else
                {
                    Place(Who.Id, ToFloor, X, Y);
                }
            }
        }

        void Place(string Id, int Floor, int X, int Y)
        {
            DungeonFloor SelectedDungeonFloorBeforeSelection = Visit(Floor);

            PartyMember SelectedPartyMember3 = Party.Find(Id);

            PlayerCharacter Body3 = null;

            if (SelectedPartyMember3 != null)
            {
                Body3 = SelectedPartyMember3.Body;
            }

            Point Arrival = FreeArrival(SelectedDungeonFloorBeforeSelection, Body3, X, Y);
            X = Arrival.X;
            Y = Arrival.Y;
            DetachMind(Id);
            FloorOf[Id] = Floor;
            CellX[Id] = X;
            CellY[Id] = Y;
            PosX[Id] = (X + 0.5f) * DungeonView.Cell;
            PosY[Id] = (Y + 0.5f) * DungeonView.Cell;
            Altitude.Remove(Id);
            Lift.Remove(Id);
            AttachMind(Id);
        }

        Point FreeArrival(DungeonFloor Floor, PlayerCharacter Who, int X, int Y)
        {
            Point Start = new Point(X, Y);
            Queue<Point> Pending = new Queue<Point>();
            HashSet<Point> Seen = new HashSet<Point> { Start };
            Pending.Enqueue(Start);
            Point[] ArrayOffsets = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            while (Pending.Count > 0)
            {
                Point Current = Pending.Dequeue();
                Vector3 Position = new Vector3((Current.X + 0.5f) * DungeonView.Cell, (Current.Y + 0.5f) * DungeonView.Cell, 0f);
                Position.Z = GroundAt(Floor, Position.X, Position.Y);
                if (Fits(Floor, Position.X, Position.Y) && BodySpaceFree(Floor, Who, Position))
                {
                    return Current;
                }

                foreach (Point ActiveOffset in ArrayOffsets)
                {
                    Point Next = new Point(Current.X + ActiveOffset.X, Current.Y + ActiveOffset.Y);
                    if (Seen.Add(Next) && DungeonObjects.CanCross(Floor, Floor.At(Current.X, Current.Y), Floor.At(Next.X, Next.Y)))
                    {
                        Pending.Enqueue(Next);
                    }
                }
            }

            throw new InvalidOperationException("No unoccupied dungeon arrival is reachable from the destination.");
        }

        void LeaveDungeon(string Id)
        {
            if (FloorOf.ContainsKey(Id))
            {
                PartyMember SelectedPartyMember4 = Party.Find(Id);

                if (SelectedPartyMember4 != null)
                {
                    PlayerCharacter Body4 = SelectedPartyMember4.Body;
                    if (Body4 != null)
                    {
                        Body4.AI.ApplyDungeonHygieneCost();
                    }
                }
            }
        
            DetachMind(Id);
            FloorOf.Remove(Id);
            CellX.Remove(Id);
            CellY.Remove(Id);
            PosX.Remove(Id);
            PosY.Remove(Id);
            Facing.Remove(Id);
            Altitude.Remove(Id);
            Lift.Remove(Id);
            PartyMember Body = Party.Find(Id);
            if (Body != null && Body.Body != null)
            {
                Body.Body.Movement.DungeonPose = false;
            }
        
        
            if (FloorOf.Count == 0)
            {
                DungeonPay.CashOut(LifeSync.Home);
            }
        }
    }

}
