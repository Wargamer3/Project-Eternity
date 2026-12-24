using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The floor's random stones and the one that flies (CAutoMapGen::random_stone, CPot BTsubo, CBPot BTsubo2):
    /// - At the floor's start, twelve stones (the map part obj01) go on flat places more than 320 from the way in, none within 40 of another.
    /// - Max or Monica lifts one within 30 of a hand (_CHECK_CATCH with one argument); the ridepod's legs kick one within 40 of keri_R.
    ///   Its collision goes; a lifted stone follows the hand (1 under it, turned as the character).
    /// - Let go or kicked, it flies from where it is at 10 a tick along the character's facing, 2.5 up, falling 0.5 a tick, carrying the
    ///   hit 壷 (radius 5). It breaks on the first wall, floor or monster it meets, or is dropped where it is after 150 ticks.
    /// - Broken, the dungeon's pieces (obj02: a box's 12 in d01, a rock's 10, or 9 in the sixth dungeon) scatter from their places in the
    ///   stone, at a quarter of that, plus the rebound off the wall or the hit's way; they fall 0.5 a tick, bounce at half speed, turn as they
    ///   roll, and fade over the last 30 of 60 ticks. The break sound is the battle bank's 57 (box), 58 or 59 (rocks).
    /// A broken stone's item drop (one time in three) is not ported: the floor has no items to pick up yet.
    /// </summary>
    public class ActionRandomStones
    {
        public enum PotStates { None, Hold, Fly }

        public enum BreakKinds { Box, Rock, LargeRock }

        public const int StoneCount = 12;
        public const float LiftRadius = 30f;
        public const float KickRadius = 40f;
        public const string StoneHitName = "壷";

        private const string StoneTemplateName = "obj01";
        private const string FragmentTemplateName = "obj02";
        private const float PutAreaRadius = 40f;
        private const float WayInDistance = 320f;
        private const int PlaceTries = 2000;
        private const int FlyTicksMaximum = 150;
        private const float ThrowSpeed = 10f;
        private const float ThrowLift = 2.5f;
        private const float FallSpeed = 0.5f;
        private const float HitRadius = 5f;
        private const float HeldDrop = 1f;
        private const float BrokenDepth = 1000f;
        private const int BreakTicks = 60;
        private const float FadeTicks = 30f;
        private const float FragmentScatter = 0.25f;
        private const float Rebound = 0.5f;
        private const float FragmentRoll = 0.0625f;
        private const float DrawDistance = 1300f;

        /// <summary>
        /// CheckHit only counts a move into a surface's back: one that starts on a surface and leaves it (a stone kicked off the floor, a piece
        /// rebounding) is clear. The floor's collision turns every triangle to face the move, so the move is looked at from this far along.
        /// </summary>
        private const float SurfaceSkin = 0.05f;
        private const int BoxBreakSound = 0x39;
        private const int RockBreakSound = 0x3A;
        private const int LargeRockBreakSound = 0x3B;
        private const int LargeRockDungeon = 5;

        /// <summary>
        /// The item a stone leaves one time in three (DngMain): from the third pickup on, 10 above where it ended, thrown back at 2. Gems 175 to
        /// 184 one time in ten, else ITEM_ID_MELEE_REPAIR, ITEM_ID_GUN_REPAIR, ITEM_ID_MAGIC_REPAIR, 268, 275 or ITEM_ID_RIDEPOD_FUEL.
        /// </summary>
        private const int DropRoll = 3;
        private const int DropStart = 2;
        private const float DropLift = 10f;
        private const float DropBack = -2f;
        private const int GemRoll = 10;
        private const int GemCount = 10;
        private const int FirstGemItem = 175;
        private const int CommonItem = 268;
        private const int DefaultItem = 275;
        private const int MeleeRepairItem = 0x126;
        private const int GunRepairItem = 0x12A;
        private const int MagicRepairItem = 0x160;
        private const int RidepodFuelItem = 0x17D;
        private const int FuelFirstFloor = 5;

        private static readonly Vector3[] ArrayBoxOffset = new Vector3[]
        {
            new Vector3(-5.2f, 9.2f, -5.2f), new Vector3(5.0f, 9.4f, 5.2f), new Vector3(-5.2f, 0.0f, 5.2f), new Vector3(-5.2f, 0.0f, -5.2f),
            new Vector3(5.2f, 5.0f, 0.0f), new Vector3(0.0f, 5.0f, -5.2f), new Vector3(5.6f, 5.0f, 3.0f), new Vector3(-3.0f, 5.6f, 2.2f),
            new Vector3(3.2f, 6.8f, 3.6f), new Vector3(-3.6f, 0.0f, -2.8f), new Vector3(-4.0f, 3.0f, 3.0f), new Vector3(5.6f, 5.0f, -3.2f),
        };

        private static readonly Vector3[] ArrayRockOffset = new Vector3[]
        {
            new Vector3(-4.4f, 11.2f, 4.2f), new Vector3(-3.7f, 10.8f, -2.4f), new Vector3(-4.6f, 4.8f, 4.0f), new Vector3(-2.2f, 2.0f, 2.0f),
            new Vector3(-4.6f, 3.8f, -2.6f), new Vector3(2.0f, 10.8f, 4.0f), new Vector3(2.8f, 11.0f, -3.0f), new Vector3(2.0f, 4.0f, 4.0f),
            new Vector3(3.2f, 4.8f, -3.2f), new Vector3(2.0f, 2.0f, -3.0f),
        };

        private static readonly Vector3[] ArrayLargeRockOffset = new Vector3[]
        {
            new Vector3(-4.364f, 12.022f, 0.022f), new Vector3(-0.844f, 12.524f, 3.802f), new Vector3(3.512f, 12.996f, 1.848f),
            new Vector3(2.762f, 12.198f, 3.038f), new Vector3(-2.33f, 11.232f, -3.3f), new Vector3(2.216f, 5.976f, 0.168f),
            new Vector3(-2.112f, 2.664f, -1.778f), new Vector3(1.562f, 1.33f, 0.492f), new Vector3(-1.768f, 4.292f, -1.794f),
        };

        public readonly ActionRandomStone[] ArrayStone;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly List<CharacterModel> ListStoneModel;
        private readonly List<Matrix> ListStoneModelLocal;
        private readonly List<DungeonCollisionMesh> ListStoneMesh;
        private readonly List<Matrix> ListStoneMeshLocal;
        private readonly List<CharacterModel> ListFragmentModel;
        private readonly List<Matrix> ListFragmentModelLocal;
        private readonly Vector3[] ArrayFragmentPosition;
        private readonly Vector3[] ArrayFragmentVelocity;
        private readonly Vector3[] ArrayFragmentRotation;
        private readonly string[] ArrayFragmentName;
        private DungeonCollision Collision;
        private BreakKinds BreakKind;

        public PotStates PotState;
        public ActionRandomStone PotStone;
        public Vector3 PotPosition;
        private Vector3 PotVelocity;
        private int FlyTicks;
        private ActionCollisionPrimitive PotPrimitive;
        private int BreakTimer;
        private Vector3 BreakPosition;
        private int FragmentCount;
        private int DungeonIndex;
        private int FloorIndex;
        private bool IsDropDue;
        private Vector3 DropPosition;
        private Vector3 DropVelocity;

        public ActionRandomStones()
        {
            ArrayStone = new ActionRandomStone[StoneCount];
            for (int S = 0; S < StoneCount; ++S)
            {
                ArrayStone[S] = new ActionRandomStone();
            }

            DicModelByPath = new Dictionary<string, CharacterModel>();
            ListStoneModel = new List<CharacterModel>();
            ListStoneModelLocal = new List<Matrix>();
            ListStoneMesh = new List<DungeonCollisionMesh>();
            ListStoneMeshLocal = new List<Matrix>();
            ListFragmentModel = new List<CharacterModel>();
            ListFragmentModelLocal = new List<Matrix>();
            ArrayFragmentPosition = new Vector3[ArrayBoxOffset.Length];
            ArrayFragmentVelocity = new Vector3[ArrayBoxOffset.Length];
            ArrayFragmentRotation = new Vector3[ArrayBoxOffset.Length];
            ArrayFragmentName = new string[ArrayBoxOffset.Length];
            Collision = null;
            BreakKind = BreakKinds.Box;
            PotState = PotStates.None;
            PotStone = null;
            PotPosition = Vector3.Zero;
            PotVelocity = Vector3.Zero;
            FlyTicks = 0;
            PotPrimitive = null;
            BreakTimer = 0;
            BreakPosition = Vector3.Zero;
            FragmentCount = 0;
            DungeonIndex = 0;
            FloorIndex = 0;
            IsDropDue = false;
            DropPosition = Vector3.Zero;
            DropVelocity = Vector3.Zero;
        }

        /// <summary>
        /// IndexToPartsPlace and CBPot::SetObject2 for a new floor: the stone and pieces parts of its map, their models loaded once, and the
        /// pieces of the dungeon (0 for d01: a box, 5: the large rock, others a rock). Every stone is out of play until placed.
        /// </summary>
        public void SetFloor(GraphicsDevice g, ContentManager Content, GridFloor Floor, int DungeonIndex, int FloorIndex)
        {
            this.DungeonIndex = DungeonIndex;
            this.FloorIndex = FloorIndex;
            Collision = Floor.Collision;
            ListStoneModel.Clear();
            ListStoneModelLocal.Clear();
            ListStoneMesh.Clear();
            ListStoneMeshLocal.Clear();
            ListFragmentModel.Clear();
            ListFragmentModelLocal.Clear();

            List<string> ListModelPath = new List<string>();
            Floor.GetPartPieces(StoneTemplateName, ListModelPath, ListStoneModelLocal, ListStoneMesh, ListStoneMeshLocal);
            foreach (string ModelPath in ListModelPath)
            {
                ListStoneModel.Add(LoadModel(g, Content, ModelPath));
            }

            ListModelPath.Clear();
            List<DungeonCollisionMesh> ListFragmentMesh = new List<DungeonCollisionMesh>();
            List<Matrix> ListFragmentMeshLocal = new List<Matrix>();
            Floor.GetPartPieces(FragmentTemplateName, ListModelPath, ListFragmentModelLocal, ListFragmentMesh, ListFragmentMeshLocal);
            foreach (string ModelPath in ListModelPath)
            {
                ListFragmentModel.Add(LoadModel(g, Content, ModelPath));
            }

            string FragmentPrefix = "rock";
            if (DungeonIndex == 0)
            {
                BreakKind = BreakKinds.Box;
                FragmentPrefix = "box";
                FragmentCount = ArrayBoxOffset.Length;
            }
            else if (DungeonIndex == LargeRockDungeon)
            {
                BreakKind = BreakKinds.LargeRock;
                FragmentCount = ArrayLargeRockOffset.Length;
            }
            else
            {
                BreakKind = BreakKinds.Rock;
                FragmentCount = ArrayRockOffset.Length;
            }

            for (int F = 0; F < FragmentCount; ++F)
            {
                ArrayFragmentName[F] = FragmentPrefix + (F + 1).ToString("00");
            }

            foreach (ActionRandomStone ActiveStone in ArrayStone)
            {
                Remove(ActiveStone);
            }

            ResetPot();
            PotPrimitive = null;
            BreakTimer = 0;
        }

        /// <summary>
        /// _CLEAR_RND_STONE: none stands on the floor any more.
        /// </summary>
        public void Clear()
        {
            foreach (ActionRandomStone ActiveStone in ArrayStone)
            {
                if (ActiveStone.ListCollisionTriangle != null)
                {
                    Collision.RemoveTriangles(ActiveStone.ListCollisionTriangle);
                }

                Remove(ActiveStone);
            }
        }

        private static void Remove(ActionRandomStone OldStone)
        {
            OldStone.Position = new Vector3(0f, -99999f, 0f);
            OldStone.Facing = 0f;
            OldStone.IsBroken = true;
            OldStone.ListCollisionTriangle = null;
        }

        private CharacterModel LoadModel(GraphicsDevice g, ContentManager Content, string ModelPath)
        {
            CharacterModel LoadedModel;
            if (!DicModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                LoadedModel = new CharacterModel(g, Content, ModelPath);
                LoadedModel.SetUnlit();
                DicModelByPath.Add(ModelPath, LoadedModel);
            }

            return LoadedModel;
        }

        /// <summary>
        /// The floor start's stones: a flat place (SearchMapFlatPosition) taken when no stone, treasure box, circle or geostone stands within 40 of it and it
        /// is more than 320 from the way in, until the twelve stand (or the places run out).
        /// </summary>
        public void Place(ActionMonsters Monsters, GridFloor Floor, Vector3 WayInPosition, ActionTreasureBoxes TreasureBoxes, ActionRandomCircles RandomCircles,
            ActionGeoStone GeoStone)
        {
            int StoneNumber = 0;
            for (int T = 0; T < PlaceTries && StoneNumber < StoneCount; ++T)
            {
                Vector3 PlacePosition;
                if (!Monsters.SearchFlatPosition(Floor, out PlacePosition))
                {
                    break;
                }

                if (Search(PlacePosition, PutAreaRadius) != null || Vector3.Distance(WayInPosition, PlacePosition) <= WayInDistance
                    || !TreasureBoxes.CheckArea(PlacePosition, PutAreaRadius) || !RandomCircles.CheckArea(PlacePosition, PutAreaRadius)
                    || !GeoStone.CheckArea(PlacePosition, PutAreaRadius))
                {
                    continue;
                }

                ActionRandomStone NewStone = ArrayStone[StoneNumber];
                NewStone.Position = PlacePosition;
                NewStone.Facing = 0f;
                NewStone.IsBroken = false;
                NewStone.ListCollisionTriangle = new List<CollisionTriangle>();
                for (int M = 0; M < ListStoneMesh.Count; ++M)
                {
                    NewStone.ListCollisionTriangle.AddRange(Collision.AddRemovableMesh(ListStoneMesh[M], ListStoneMeshLocal[M] * Matrix.CreateTranslation(PlacePosition)));
                }

                ++StoneNumber;
            }
        }

        /// <summary>
        /// SearchRandomStone: the first stone closer than Radius, or null.
        /// </summary>
        public ActionRandomStone Search(Vector3 Position, float Radius)
        {
            foreach (ActionRandomStone ActiveStone in ArrayStone)
            {
                if (Vector3.Distance(Position, ActiveStone.Position) < Radius)
                {
                    return ActiveStone;
                }
            }

            return null;
        }

        /// <summary>
        /// The stone's rnd_obj01-a piece hidden: it stops blocking (lifted or kicked).
        /// </summary>
        public void TakeUp(ActionRandomStone Stone)
        {
            if (Stone.ListCollisionTriangle != null && Collision != null)
            {
                Collision.RemoveTriangles(Stone.ListCollisionTriangle);
            }

            Stone.ListCollisionTriangle = null;
        }

        /// <summary>
        /// CPot::Hold: the stone becomes the one held (any stone flying before stays where it is).
        /// </summary>
        public void Hold(ActionRandomStone Stone)
        {
            ResetPot();
            PotVelocity = Vector3.Zero;
            PotStone = Stone;
            PotState = PotStates.Hold;
            PotPosition = Stone.Position;
        }

        /// <summary>
        /// CPot::Throw, then DngMain's hit 壷 for it: the held stone flies from where it is along Facing.
        /// </summary>
        public void Throw(float Facing, ActionHit StoneHit, ActionCollisionPrimitives Primitives)
        {
            if (PotStone == null)
            {
                return;
            }

            PotState = PotStates.Fly;
            FlyTicks = 0;
            PotPosition = PotStone.Position;
            PotVelocity = new Vector3(ThrowSpeed * (float)Math.Sin(Facing), ThrowLift, ThrowSpeed * (float)Math.Cos(Facing));

            if (PotPrimitive != null)
            {
                Primitives.Delete(PotPrimitive);
                PotPrimitive = null;
            }

            if (StoneHit != null)
            {
                PotPrimitive = Primitives.Create(StoneHit, ActionCollisionPrimitive.PlayerCharacterId);
                if (PotPrimitive != null)
                {
                    PotPrimitive.SetCoord(PotPosition, HitRadius);
                }
            }
        }

        /// <summary>
        /// DngMain's BTsubo.Step, its hit and BTsubo2.Step, once a tick. A stone that broke on a surface or flew its time out may leave an item.
        /// </summary>
        public void Step(ActionCollisionPrimitives Primitives, ActionSounds Sounds, string SoundBank, ActionPullItems PullItems)
        {
            IsDropDue = false;
            if (PotState == PotStates.Hold && PotStone != null)
            {
                PotPosition = PotStone.Position;
            }
            else if (PotState == PotStates.Fly && PotStone != null)
            {
                if (StepFlight(Sounds, SoundBank) && PotPrimitive != null)
                {
                    Primitives.Delete(PotPrimitive);
                    PotPrimitive = null;
                }
            }

            if (PotPrimitive != null)
            {
                PotPrimitive.SetCoord(PotPosition, HitRadius);
                if (PotPrimitive.HitNumber > 0)
                {
                    if (PotStone != null)
                    {
                        PlayBreakSound(Sounds, SoundBank);
                        Clash(PotPosition, PotPrimitive.HitVector);
                        BreakStone();
                    }

                    Primitives.Delete(PotPrimitive);
                    PotPrimitive = null;
                }
            }

            StepFragments();
            if (IsDropDue && PullItems != null)
            {
                DropItem(PullItems);
            }
        }

        /// <summary>
        /// DngMain after POT_STEP_BREAK or POT_STEP_TIMEOUT: one time in three an item 10 above where the stone ended, thrown back against its
        /// flight at 2. One in ten an attack gem (175 to 184); else a repair powder under 40 of 100 (for the gun or, past the first dungeon, the
        /// gun or the armband, 40 of 100), 268 under 80, 275 otherwise; ridepod fuel instead 20 of 100 times, from the fifth floor in the first
        /// dungeon.
        /// </summary>
        private void DropItem(ActionPullItems PullItems)
        {
            if (PullItems.GetRandomInteger(100) % DropRoll != 0)
            {
                return;
            }

            Vector3 Velocity = DropVelocity;
            if (Velocity.LengthSquared() > 0f)
            {
                Velocity.Normalize();
            }

            ActionPullItem DroppedItem = PullItems.SetItem(DropStart, DropPosition + new Vector3(0f, DropLift, 0f), Velocity * DropBack, ActionPullItem.Kinds.Item);
            if (DroppedItem == null)
            {
                return;
            }

            int ItemNumber;
            if (PullItems.GetRandomInteger(100) % GemRoll == 0)
            {
                ItemNumber = PullItems.GetRandomInteger(GemCount) + FirstGemItem;
            }
            else
            {
                int Roll = PullItems.GetRandomInteger(100);
                ItemNumber = DefaultItem;
                if (Roll < 80)
                {
                    ItemNumber = CommonItem;
                }

                if (Roll < 40)
                {
                    ItemNumber = MeleeRepairItem;
                    if (PullItems.GetRandomInteger(100) < 40)
                    {
                        ItemNumber = GunRepairItem;
                        if (DungeonIndex != 0 && PullItems.GetRandomInteger(100) >= 50)
                        {
                            ItemNumber = MagicRepairItem;
                        }
                    }
                }

                if (DungeonIndex == 0)
                {
                    if (FloorIndex >= FuelFirstFloor && PullItems.GetRandomInteger(100) < 20)
                    {
                        ItemNumber = RidepodFuelItem;
                    }
                }
                else if (PullItems.GetRandomInteger(100) < 20)
                {
                    ItemNumber = RidepodFuelItem;
                }
            }

            DroppedItem.ItemNumber = ItemNumber;
        }

        /// <summary>
        /// CPot::FlyStep: true once the flight ends (the stone broke on a surface, or 150 ticks passed and it stays where it is).
        /// </summary>
        private bool StepFlight(ActionSounds Sounds, string SoundBank)
        {
            ++FlyTicks;
            if (FlyTicks >= FlyTicksMaximum)
            {
                SetDrop(PotPosition);
                ResetPot();
                PotVelocity = Vector3.Zero;
                return true;
            }

            Vector3 HitPosition;
            Vector3 HitNormal;
            if (!GetMoveHit(PotPosition, PotVelocity, out HitPosition, out HitNormal))
            {
                PotPosition += PotVelocity;
                PotVelocity.Y -= FallSpeed;
                PotStone.Position = PotPosition;
                return false;
            }

            Vector3 Reflected = Reflect(PotVelocity, HitNormal) * Rebound;
            PotPosition = HitPosition;
            SetDrop(HitPosition);
            PlayBreakSound(Sounds, SoundBank);
            Clash(PotPosition, Reflected);
            BreakStone();
            return true;
        }

        /// <summary>
        /// CPot::Clear: the stone goes 1000 under where it broke and nothing is held.
        /// </summary>
        private void BreakStone()
        {
            PotStone.Position = new Vector3(PotStone.Position.X, PotStone.Position.Y - BrokenDepth, PotStone.Position.Z);
            PotStone.IsBroken = true;
            ResetPot();
        }

        private void SetDrop(Vector3 Position)
        {
            IsDropDue = true;
            DropPosition = Position;
            DropVelocity = PotVelocity;
        }

        private void ResetPot()
        {
            PotState = PotStates.None;
            PotStone = null;
            FlyTicks = 0;
        }

        private void PlayBreakSound(ActionSounds Sounds, string SoundBank)
        {
            if (Sounds == null)
            {
                return;
            }

            if (BreakKind == BreakKinds.Box)
            {
                Sounds.Play(SoundBank, BoxBreakSound);
            }
            else if (BreakKind == BreakKinds.Rock)
            {
                Sounds.Play(SoundBank, RockBreakSound);
            }
            else
            {
                Sounds.Play(SoundBank, LargeRockBreakSound);
            }
        }

        /// <summary>
        /// CBPot::Clash: the pieces start at their places in the stone around where it broke, a quarter of their offset plus Push a tick.
        /// </summary>
        private void Clash(Vector3 Position, Vector3 Push)
        {
            BreakTimer = BreakTicks;
            BreakPosition = Position;
            Vector3[] ArrayOffset = GetOffsets();
            for (int F = 0; F < FragmentCount; ++F)
            {
                ArrayFragmentPosition[F] = Position + ArrayOffset[F];
                ArrayFragmentVelocity[F] = ArrayOffset[F] * FragmentScatter + Push;
                ArrayFragmentRotation[F] = Vector3.Zero;
            }
        }

        private Vector3[] GetOffsets()
        {
            if (BreakKind == BreakKinds.Box)
            {
                return ArrayBoxOffset;
            }

            if (BreakKind == BreakKinds.Rock)
            {
                return ArrayRockOffset;
            }

            return ArrayLargeRockOffset;
        }

        /// <summary>
        /// CBPot::Step and CFragment::Step: each piece moves and falls, or rebounds at half speed off what it meets, and rolls by its move.
        /// </summary>
        private void StepFragments()
        {
            if (BreakTimer > 1)
            {
                --BreakTimer;
                for (int F = 0; F < FragmentCount; ++F)
                {
                    Vector3 Velocity = ArrayFragmentVelocity[F];
                    Vector3 HitPosition;
                    Vector3 HitNormal;
                    if (GetMoveHit(ArrayFragmentPosition[F], Velocity, out HitPosition, out HitNormal))
                    {
                        ArrayFragmentPosition[F] = HitPosition;
                        ArrayFragmentVelocity[F] = Reflect(Velocity, HitNormal) * Rebound;
                    }
                    else
                    {
                        ArrayFragmentPosition[F] += Velocity;
                        ArrayFragmentVelocity[F] = new Vector3(Velocity.X, Velocity.Y - FallSpeed, Velocity.Z);
                    }

                    Vector3 Rotation = ArrayFragmentRotation[F];
                    Rotation.X = MathHelper.WrapAngle(Rotation.X - FragmentRoll * Velocity.X);
                    Rotation.Z = MathHelper.WrapAngle(Rotation.Z - FragmentRoll * Velocity.Z);
                    ArrayFragmentRotation[F] = Rotation;
                }
            }
            else if (BreakTimer == 1)
            {
                BreakTimer = 0;
            }
        }

        /// <summary>
        /// CheckHit(..., nearest, 4) of a move: where it first meets the floor's collision, looked at from SurfaceSkin along it.
        /// </summary>
        private bool GetMoveHit(Vector3 Start, Vector3 Movement, out Vector3 HitPosition, out Vector3 HitNormal)
        {
            HitPosition = Start;
            HitNormal = Vector3.Up;
            float Length = Movement.Length();
            if (Collision == null || Length <= SurfaceSkin)
            {
                return false;
            }

            Vector3 Skin = Movement * (SurfaceSkin / Length);
            int PieceNumber;
            return Collision.GetSurfaceHit(Start + Skin, Movement - Skin, ActionCharacter.ShotCollisionMode, out HitPosition, out PieceNumber, out HitNormal);
        }

        /// <summary>
        /// CalcReflectionVector: the move bounced off a surface of that normal.
        /// </summary>
        private static Vector3 Reflect(Vector3 Incoming, Vector3 Surface)
        {
            Vector3 Normal = Surface;
            if (Normal.LengthSquared() > 0f)
            {
                Normal.Normalize();
            }

            Vector3 Away = -Incoming;
            float Dot = Vector3.Dot(Away, Normal);
            return 2f * Dot * Normal - Away;
        }

        /// <summary>
        /// The stones that stand or are held or fly within the draw distance, and the pieces of the last broken one, fading.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 ViewCenter)
        {
            foreach (ActionRandomStone ActiveStone in ArrayStone)
            {
                Vector3 Difference = ActiveStone.Position - ViewCenter;
                if (ActiveStone.IsBroken || Difference.X * Difference.X + Difference.Z * Difference.Z > DrawDistance * DrawDistance)
                {
                    continue;
                }

                Matrix StoneWorld = Matrix.CreateRotationY(ActiveStone.Facing) * Matrix.CreateTranslation(ActiveStone.Position);
                for (int M = 0; M < ListStoneModel.Count; ++M)
                {
                    ListStoneModel[M].Draw(g, gameTime, ModelEffect, View, Projection, ListStoneModelLocal[M] * StoneWorld, 1f);
                }
            }

            if (BreakTimer <= 1)
            {
                return;
            }

            float Fade = 1f;
            if (BreakTimer < FadeTicks)
            {
                Fade = BreakTimer / FadeTicks;
            }

            Matrix BreakWorld = Matrix.CreateTranslation(BreakPosition);
            for (int M = 0; M < ListFragmentModel.Count; ++M)
            {
                CharacterModel FragmentModel = ListFragmentModel[M];
                for (int F = 0; F < FragmentCount; ++F)
                {
                    Vector3 Rotation = ArrayFragmentRotation[F];
                    FragmentModel.SetNodeTransform(ArrayFragmentName[F], Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationZ(Rotation.Z)
                        * Matrix.CreateTranslation(ArrayFragmentPosition[F] - BreakPosition));
                }

                FragmentModel.ApplyNodeTransforms();

                FragmentModel.Draw(g, gameTime, ModelEffect, View, Projection, BreakWorld, Fade);
            }
        }

        public void Unload()
        {
            foreach (CharacterModel LoadedModel in DicModelByPath.Values)
            {
                LoadedModel.Dispose();
            }

            DicModelByPath.Clear();
        }
    }
}
