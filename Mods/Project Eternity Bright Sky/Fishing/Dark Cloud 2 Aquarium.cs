using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A tank of the aquarium and what lives in it (CAquarium in menu/menuaqua.cpp): the fish of the party's tank shown, the bait dropped into it, the
    /// bubbles, and what the fish do about each other. One Step is one frame, 30 a second.
    /// </summary>
    public class DarkCloud2Aquarium
    {
        private enum NextThoughts { None, Rest, Swim, FoodLook, FoodEat, Battle, BattleRest }

        /// <summary>
        /// The water's half width and depth, and the height of the ground.
        /// </summary>
        public const float HalfWidth = 31f;
        public const float HalfDepth = 18f;
        public const float GroundHeight = 19.6f;
        public const int PlaceCount = 6;
        public const int NoFish = -1;

        /// <summary>
        /// The messages of a full, changed and dead fish.
        /// </summary>
        public const int MessageNone = 0;
        public const int MessageDead = 308;
        public const int MessageFull = 310;
        public const int MessageFemale = 311;
        public const int MessageMale = 312;

        public const int EffectOpen = 0;
        public const int EffectEat = 1;
        public const int EffectBreed = 2;
        private const int EffectHit = 3;
        private const int EffectDead = 4;
        private const int SoundParameterUp = 0x1E;
        private const int HitSoundWait = 8;

        private const float OwnReach = 0.29f;
        private const float OtherReach = 0.26f;
        private const float WallMargin = 2.4f;
        private const int LoveGoal = 160;
        private const int DeadBubbleCount = 136;
        private const float RippleCalm = 0.1f;
        private const float RippleFood = 0.18f;
        private const float RippleLoss = 0.01f;

        /// <summary>
        /// ColChkPoint: the ornaments of each tank as spheres, W their radius.
        /// </summary>
        private static readonly Vector4[][] ArrayOrnament =
            {
                new Vector4[]
                {
                    new Vector4(18.63f, 25f, 0.39f, 5.8f), new Vector4(18.63f, 20f, 0.39f, 6f), new Vector4(13.5f, 20f, -4.09f, 6f),
                    new Vector4(-1.34f, 23f, -7.79f, 8f), new Vector4(-5.5f, 22.15f, -5.7f, 6f), new Vector4(-10.5f, 22f, -4.02f, 6f),
                    new Vector4(-14.66f, 21.5f, -3.36f, 6f), new Vector4(-18.66f, 21.5f, -2.36f, 6f), new Vector4(-22f, 21.5f, -4.36f, 5.6f)
                },
                new Vector4[]
                {
                    new Vector4(-23.63f, 40f, -12.8f, 6.4f), new Vector4(-23.63f, 33f, -12.8f, 6.4f), new Vector4(-23.63f, 26f, -12.8f, 6.4f),
                    new Vector4(11.5f, 22f, -13.3f, 4f), new Vector4(20.5f, 30f, -8.2f, 6f), new Vector4(26.5f, 29f, -3.2f, 6f),
                    new Vector4(23.5f, 23f, -5.5f, 6f)
                },
                new Vector4[]
                {
                    new Vector4(-1.94f, 23f, -7.09f, 8f), new Vector4(-10.5f, 25f, -7.79f, 6f), new Vector4(13.5f, 21f, -4.09f, 6f),
                    new Vector4(18.63f, 21f, 0.39f, 6f), new Vector4(24.33f, 21f, 3.39f, 6f), new Vector4(21.63f, 23f, -4.39f, 6f)
                }
            };

        /// <summary>
        /// aqua_bubble_generate_pos: where the three columns of bubbles of each tank rise from, and how many bubbles each has.
        /// </summary>
        private static readonly Vector3[][] ArrayBubbleOrigin =
            {
                new Vector3[] { new Vector3(18.63f, 23f, 3f), new Vector3(-26.23f, 20.5f, -14f), new Vector3(0f, 20.5f, 12f) },
                new Vector3[] { new Vector3(19.63f, 19f, 8f), new Vector3(-26.23f, 20f, 0f), new Vector3(-8f, 19f, -12f) },
                new Vector3[] { new Vector3(18.63f, 23f, 3f), new Vector3(-26.23f, 20.5f, -14f), new Vector3(0f, 20.5f, 12f) }
            };
        private static readonly int[] ArrayBubbleCount = { 224, 224, 24 };

        public readonly Random AquariumRandom;
        public readonly DarkCloud2AquariumFish[] ArrayFish;
        public readonly List<DarkCloud2AquariumBubbles> ListBubbles;

        /// <summary>
        /// The sounds since they were last played: of the system's bank and of the aquarium's.
        /// </summary>
        public readonly List<int> ListSound;
        public readonly List<int> ListEffectSound;
        private readonly List<string> ListLoadError;
        private readonly Dictionary<string, StoryEventPack> DicPackByPath;

        private PartyBag Bag;
        public int Tank;

        /// <summary>
        /// The bait in the water, or null.
        /// </summary>
        public DarkCloud2AquariumFood Food;

        /// <summary>
        /// While the tank is being left the fish neither fight nor love.
        /// </summary>
        public bool IsCalm;

        /// <summary>
        /// What the last Step brought, for the menu to clear: a message about a fish, the fish the worm changed, a fish lost, and the pair in love.
        /// </summary>
        public int MessageNumber;
        public string MessageName;
        public Vector3 MessagePosition;
        public int ElectricFish;
        public bool IsFishLost;
        public int LoveFirst;
        public int LoveSecond;
        public Vector3 LovePosition;

        /// <summary>
        /// How hard the surface is shaken.
        /// </summary>
        public float Ripple;
        private int HitWait;

        public DarkCloud2Aquarium(Random AquariumRandom, List<string> ListLoadError)
        {
            this.AquariumRandom = AquariumRandom;
            this.ListLoadError = ListLoadError;
            ArrayFish = new DarkCloud2AquariumFish[PlaceCount];
            ListBubbles = new List<DarkCloud2AquariumBubbles>();
            ListSound = new List<int>();
            ListEffectSound = new List<int>();
            DicPackByPath = new Dictionary<string, StoryEventPack>();
            Bag = null;
            Tank = DarkCloud2PartyFishing.TankFirst;
            Food = null;
            IsCalm = false;
            MessageNumber = MessageNone;
            MessageName = string.Empty;
            MessagePosition = Vector3.Zero;
            ElectricFish = NoFish;
            IsFishLost = false;
            LoveFirst = NoFish;
            LoveSecond = NoFish;
            LovePosition = Vector3.Zero;
            Ripple = RippleCalm;
            HitWait = 0;
        }

        private float GetRandom(float Range)
        {
            return (float)AquariumRandom.NextDouble() * Range;
        }

        /// <summary>
        /// local_aquarium_limmit_check: a point kept Radius from the glass, and from the ground and Height under the surface.
        /// </summary>
        public static Vector3 KeepInside(Vector3 Position, float Radius, bool IsHeightKept, float Height, out bool IsOnWall)
        {
            Vector3 Kept = Position;
            Kept.X = MathHelper.Clamp(Position.X, -HalfWidth + Radius, HalfWidth - Radius);
            if (IsHeightKept)
            {
                Kept.Y = MathHelper.Clamp(Position.Y, GroundHeight + Radius, DarkCloud2AquariumFood.WaterHeight - Radius - Height);
            }

            Kept.Z = MathHelper.Clamp(Position.Z, -HalfDepth + Radius, HalfDepth - Radius);
            IsOnWall = Kept != Position;
            return Kept;
        }

        /// <summary>
        /// GetName: the name given to a fish, or its kind's.
        /// </summary>
        public static string GetFishName(PartyBagSlot Slot, DarkCloud2ItemTable ItemTable)
        {
            if (Slot.Fish.Name != string.Empty)
            {
                return Slot.Fish.Name;
            }

            return ItemTable.GetInfo(Slot.ItemNumber).Name;
        }

        /// <summary>
        /// SettingAqua: the fish of one of the party's tanks, each somewhere in the water and up to something.
        /// </summary>
        public void Open(PartyBag NewBag, int NewTank)
        {
            Bag = NewBag;
            Tank = NewTank;
            Food = null;
            IsCalm = false;
            MessageNumber = MessageNone;
            ElectricFish = NoFish;
            IsFishLost = false;
            LoveFirst = NoFish;
            LoveSecond = NoFish;
            ListBubbles.Clear();
            for (int O = 0; O < ArrayBubbleCount.Length; ++O)
            {
                ListBubbles.Add(new DarkCloud2AquariumBubbles(ArrayBubbleOrigin[Tank][O], ArrayBubbleCount[O], false, AquariumRandom));
            }

            for (int F = 0; F < PlaceCount; ++F)
            {
                ArrayFish[F] = null;
            }

            PartyBagSlot[] ArraySlot = Bag.Fishing.ArrayTank[Tank];
            int FishCount = Bag.Fishing.GetFishCount(Tank);
            for (int F = 0; F < ArraySlot.Length; ++F)
            {
                if (ArraySlot[F].IsEmpty)
                {
                    continue;
                }

                ArraySlot[F].Fish.LimitStats(AquariumRandom);
                AddFish(F, ArraySlot[F]);
                StartFish(F, FishCount);
            }

            if (Tank == DarkCloud2PartyFishing.TankBreed)
            {
                PlacePair();
            }
        }

        private DarkCloud2AquariumFish AddFish(int Place, PartyBagSlot Slot)
        {
            string ScriptPath = DarkCloud2AquariumContent.GetFishScriptPath(DarkCloud2FishTable.GetKindOfItem(Slot.ItemNumber).FileName,
                Slot.Fish.HasFlag(DarkCloud2Fish.FlagElectric));
            StoryEventPack Pack;
            if (!DicPackByPath.TryGetValue(ScriptPath, out Pack))
            {
                Pack = new StoryEventPack();
                Pack.Read(ScriptPath, ListLoadError);
                DicPackByPath.Add(ScriptPath, Pack);
            }

            DarkCloud2AquariumFish NewFish = new DarkCloud2AquariumFish(Slot, new ActionMotion(Pack.ListMotion, Pack.ListMotionName), AquariumRandom);
            NewFish.Position = new Vector3(GetRandom(2f * HalfWidth) - HalfWidth, 20f + GetRandom(27f), GetRandom(2f * HalfDepth) - HalfDepth);
            ArrayFish[Place] = NewFish;
            return NewFish;
        }

        private void StartFish(int Place, int FishCount)
        {
            DarkCloud2AquariumFish StartedFish = ArrayFish[Place];
            if (FishCount == 1)
            {
                StartedFish.StartRest();
            }
            else if (Tank == DarkCloud2PartyFishing.TankSecond)
            {
                StartedFish.StartBattle(PickOther(Place));
            }
            else if (Tank == DarkCloud2PartyFishing.TankBreed)
            {
                StartedFish.Thought = DarkCloud2AquariumFish.Thoughts.LoveSearch;
            }
            else if (AquariumRandom.Next(3) != 0)
            {
                StartedFish.StartSwim();
            }
            else
            {
                StartedFish.StartRest();
            }
        }

        /// <summary>
        /// The pair starts on each side of the tank.
        /// </summary>
        private void PlacePair()
        {
            Vector3 Place = new Vector3(10f, 35f, 0f);
            for (int F = 0; F < DarkCloud2PartyFishing.ArrayTankSize[DarkCloud2PartyFishing.TankBreed]; ++F)
            {
                if (ArrayFish[F] != null)
                {
                    Place += new Vector3(GetRandom(6f), GetRandom(2f), 2f + GetRandom(6f));
                    if (F > 0)
                    {
                        Place.X -= 20f;
                    }

                    ArrayFish[F].Position = Place;
                }
            }
        }

        /// <summary>
        /// GetBattleTarget: another fish of the tank, sometimes nobody.
        /// </summary>
        private DarkCloud2AquariumFish PickOther(int Place)
        {
            for (int R = 0; R < 3; ++R)
            {
                for (int F = 0; F < PlaceCount; ++F)
                {
                    if (F != Place && ArrayFish[F] != null && AquariumRandom.Next(3) == 0)
                    {
                        return ArrayFish[F];
                    }
                }
            }

            return null;
        }

        public bool HasFish()
        {
            foreach (DarkCloud2AquariumFish ActiveFish in ArrayFish)
            {
                if (ActiveFish != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A fish that left the tank or died: nobody is after it any more. Its place in the party's tank is the caller's to clear.
        /// </summary>
        public void RemoveFish(int Place)
        {
            DarkCloud2AquariumFish RemovedFish = ArrayFish[Place];
            ArrayFish[Place] = null;
            foreach (DarkCloud2AquariumFish ActiveFish in ArrayFish)
            {
                if (ActiveFish != null && ActiveFish.Target == RemovedFish)
                {
                    ActiveFish.Target = null;
                }
            }
        }

        /// <summary>
        /// The white fade is full: the child is where the pair met, and one fish is left.
        /// </summary>
        public void Combine()
        {
            Vector3 Middle = (ArrayFish[LoveFirst].Position + ArrayFish[LoveSecond].Position) * 0.5f;
            PartyBagSlot[] ArraySlot = Bag.Fishing.ArrayTank[Tank];
            DarkCloud2AquariumBreeding.Combine(ArraySlot[LoveFirst], ArraySlot[LoveSecond], AquariumRandom);
            ArrayFish[LoveSecond] = null;
            DarkCloud2AquariumFish Child = AddFish(LoveFirst, ArraySlot[LoveFirst]);
            Child.Position = Middle;
            Child.StartRest();
        }

        /// <summary>
        /// The electric fish after its worm: the tank is loaded again with each fish where it was.
        /// </summary>
        public void ReloadFish()
        {
            Vector3[] ArrayPosition = new Vector3[PlaceCount];
            float[] ArrayYaw = new float[PlaceCount];
            for (int F = 0; F < PlaceCount; ++F)
            {
                if (ArrayFish[F] != null)
                {
                    ArrayPosition[F] = ArrayFish[F].Position;
                    ArrayYaw[F] = ArrayFish[F].Yaw;
                }
            }

            Open(Bag, Tank);
            for (int F = 0; F < PlaceCount; ++F)
            {
                if (ArrayFish[F] != null)
                {
                    ArrayFish[F].Position = ArrayPosition[F];
                    ArrayFish[F].Yaw = ArrayYaw[F];
                }
            }
        }

        public void Step(DarkCloud2ItemTable ItemTable)
        {
            Ripple = Math.Max(RippleCalm, Ripple - RippleLoss);
            if (Food != null)
            {
                Food.Step(ArrayOrnament[Tank]);
                if (Food.State == DarkCloud2AquariumFood.States.Enter)
                {
                    Ripple = RippleFood;
                }
            }

            for (int B = ListBubbles.Count - 1; B >= 0; --B)
            {
                if (!ListBubbles[B].Step())
                {
                    ListBubbles.RemoveAt(B);
                }
            }

            foreach (DarkCloud2AquariumFish ActiveFish in ArrayFish)
            {
                if (ActiveFish != null)
                {
                    ActiveFish.StepMark();
                }
            }

            HitWait = Math.Max(0, HitWait - 1);
            for (int F = 0; F < PlaceCount; ++F)
            {
                if (ArrayFish[F] != null)
                {
                    Think(F);
                    MoveFish(F);
                    ArrayFish[F].Motion.NormalDrive();
                    StepLife(F, ItemTable);
                }
            }
        }

        /// <summary>
        /// Thinking: what the fish does this frame, and what it does next.
        /// </summary>
        private void Think(int Place)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            NextThoughts Next = NextThoughts.None;
            if (Food != null && Food.State == DarkCloud2AquariumFood.States.Enter)
            {
                Next = NextThoughts.FoodLook;
                if (ActiveFish.Data.Timer < AquariumRandom.Next(300) + 1000)
                {
                    Next = NextThoughts.FoodEat;
                }
            }

            switch (ActiveFish.Thought)
            {
                case DarkCloud2AquariumFish.Thoughts.Rest:
                    ActiveFish.Move *= ActiveFish.Slowing;
                    --ActiveFish.ActionTimer;
                    if (ActiveFish.ActionTimer <= 0)
                    {
                        Next = NextThoughts.Swim;
                    }

                    ActiveFish.Data.AddHealth(1);
                    break;

                case DarkCloud2AquariumFish.Thoughts.Swim:
                    ActiveFish.SwimRound();
                    if (AquariumRandom.Next(200) < 2)
                    {
                        ActiveFish.Data.AddHealth(1);
                    }

                    ++ActiveFish.ThoughtTimer;
                    if (ActiveFish.HasSwumEnough())
                    {
                        Next = NextThoughts.Rest;
                        if (AquariumRandom.Next(101) < 90)
                        {
                            Next = NextThoughts.Swim;
                        }
                    }
                    break;

                case DarkCloud2AquariumFish.Thoughts.FoodLook:
                    if (Food != null)
                    {
                        ActiveFish.TargetPosition = Food.ShownPosition;
                    }

                    ActiveFish.Move *= ActiveFish.Slowing;
                    ActiveFish.TurnToTarget();
                    --ActiveFish.ActionTimer;
                    if (ActiveFish.ActionTimer <= 0)
                    {
                        ActiveFish.TargetPitch = 0f;
                        ActiveFish.Thought = DarkCloud2AquariumFish.Thoughts.Swim;
                    }
                    break;

                case DarkCloud2AquariumFish.Thoughts.FoodEat:
                    Next = GetFoodThought(ActiveFish, Next);
                    break;

                case DarkCloud2AquariumFish.Thoughts.Battle:
                    Next = GetBattleThought(ActiveFish, Next);
                    break;

                case DarkCloud2AquariumFish.Thoughts.BattleRest:
                    if (StepBattleRest(ActiveFish))
                    {
                        Next = NextThoughts.Battle;
                    }
                    break;

                case DarkCloud2AquariumFish.Thoughts.LoveSearch:
                    if (ActiveFish.Data.BreedFeedsLeft > 0)
                    {
                        Next = NextThoughts.Swim;
                        break;
                    }

                    DarkCloud2AquariumFish Mate = PickOther(Place);
                    if (Mate != null)
                    {
                        ActiveFish.StartLoveChase(Mate);
                    }
                    break;

                case DarkCloud2AquariumFish.Thoughts.LoveChase:
                    if (ActiveFish.Target == null)
                    {
                        Next = NextThoughts.Swim;
                        break;
                    }

                    ChaseMate(Place);
                    break;
            }

            StartNext(Place, Next);
        }

        private void StartNext(int Place, NextThoughts Next)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            switch (Next)
            {
                case NextThoughts.Rest:
                    ActiveFish.StartRest();
                    break;

                case NextThoughts.Swim:
                    ActiveFish.StartSwim();
                    break;

                case NextThoughts.FoodLook:
                    ActiveFish.StartFoodLook(Food.ShownPosition);
                    break;

                case NextThoughts.FoodEat:
                    ActiveFish.StartFoodEat(Food.ShownPosition);
                    break;

                case NextThoughts.Battle:
                    ActiveFish.HalfTurnFrames = 28f;
                    ActiveFish.Phase = DarkCloud2AquariumFish.Phases.Approach;
                    ActiveFish.StartBattle(PickOther(Place));
                    break;

                case NextThoughts.BattleRest:
                    ActiveFish.StartBattleRest();
                    break;
            }
        }

        private NextThoughts GetFoodThought(DarkCloud2AquariumFish ActiveFish, NextThoughts Next)
        {
            if (Food != null && Food.State == DarkCloud2AquariumFood.States.Sink)
            {
                ActiveFish.TargetPosition = Food.ShownPosition;
                ActiveFish.MoveToTarget(0.2f * (0.5f + 0.05f * ActiveFish.Data.ArrayStat[(int)DarkCloud2Fish.Stats.Boost]));
                ActiveFish.TurnToTarget();
                ActiveFish.HalfTurnFrames = 14f;
                ActiveFish.PitchStep = MathHelper.Pi / 60f;
                return Next;
            }

            ActiveFish.TargetPitch = 0f;
            if (AquariumRandom.Next(101) < 70)
            {
                return NextThoughts.Swim;
            }

            return NextThoughts.Rest;
        }

        /// <summary>
        /// The fight, until its time is over, or the fish is tired or weak: then at once for another one.
        /// </summary>
        private NextThoughts GetBattleThought(DarkCloud2AquariumFish ActiveFish, NextThoughts Next)
        {
            ActiveFish.Fight();
            if (ActiveFish.Thought != DarkCloud2AquariumFish.Thoughts.Battle)
            {
                return Next;
            }

            bool IsOver = ActiveFish.ThoughtTimer < 0;
            if (IsOver)
            {
                ActiveFish.HitCount = 0;
            }

            bool IsTired = !IsOver && ActiveFish.Fatigue >= ActiveFish.FatigueLimit;
            if (AquariumRandom.Next(100) < 15 && ActiveFish.Data.Health < AquariumRandom.Next(8) + 10)
            {
                IsTired = true;
            }

            if (!IsOver && !IsTired)
            {
                return Next;
            }

            if (IsTired)
            {
                ActiveFish.ThoughtTimer = 0;
            }

            ActiveFish.Phase = DarkCloud2AquariumFish.Phases.Approach;
            ActiveFish.ClearMark();
            return NextThoughts.BattleRest;
        }

        /// <summary>
        /// The rest between two fights: to a place of its own, then still. True when the fish goes back to it.
        /// </summary>
        private bool StepBattleRest(DarkCloud2AquariumFish ActiveFish)
        {
            bool IsRested = false;
            if (ActiveFish.Phase == DarkCloud2AquariumFish.Phases.RestMove)
            {
                float Distance = Vector3.Distance(ActiveFish.TargetPosition, ActiveFish.Position);
                ActiveFish.MoveToTarget(ActiveFish.GetMoveSpeed(0.12f));
                ActiveFish.TurnToTarget();
                ActiveFish.Data.AddHealth(1);
                ActiveFish.AddFatigue(-1);
                ActiveFish.ThoughtTimer = Math.Max(0, ActiveFish.ThoughtTimer - 1);
                if (Distance < 3.4f && !ActiveFish.IsOnFish)
                {
                    ActiveFish.Phase = DarkCloud2AquariumFish.Phases.Rest;
                    ActiveFish.Motion.StepRate = 0.5f;
                }
            }
            else if (ActiveFish.Phase == DarkCloud2AquariumFish.Phases.Rest)
            {
                ActiveFish.AddFatigue(-4);
                ActiveFish.Data.AddHealth(2);
                ActiveFish.Move = Vector3.Zero;
                IsRested = ActiveFish.Fatigue <= ActiveFish.FatigueLimit / 4;
            }
            else if (AquariumRandom.Next(300) < 8)
            {
                ActiveFish.Data.AddHealth(1);
            }

            --ActiveFish.ThoughtTimer;
            return IsRested || ActiveFish.ThoughtTimer <= 0;
        }

        /// <summary>
        /// One of a pair after the other; when it has been near it long enough the birth starts.
        /// </summary>
        private void ChaseMate(int Place)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            DarkCloud2AquariumFish Mate = ActiveFish.Target;
            ActiveFish.TargetPosition = Mate.Position;
            float Speed = 0.04f;
            if (Vector3.Distance(Mate.Position, ActiveFish.Position) > 12f)
            {
                Speed = 0.13f;
            }

            ActiveFish.MoveToTarget(ActiveFish.GetMoveSpeed(Speed));
            ActiveFish.TurnToTarget();
            --ActiveFish.ThoughtTimer;
            if (ActiveFish.ThoughtTimer < 0)
            {
                ActiveFish.Thought = DarkCloud2AquariumFish.Thoughts.LoveSearch;
                ActiveFish.ThoughtTimer = 0;
            }

            if (Mate.Data.BreedFeedsLeft > 0 || ActiveFish.Data.BreedFeedsLeft > 0)
            {
                ActiveFish.HitCount = 0;
            }

            if (LoveFirst == NoFish && ActiveFish.HitCount > LoveGoal && !IsCalm)
            {
                ActiveFish.ClearMark();
                LoveFirst = Place;
                LoveSecond = Array.IndexOf(ArrayFish, Mate);
                LovePosition = (ActiveFish.Position + Mate.Position) * 0.5f;
                ListEffectSound.Add(EffectBreed);
            }
        }

        /// <summary>
        /// ColCheck: the fish moves, pushed away from the others, the ornaments and the glass, and eats the bait it reaches.
        /// </summary>
        private void MoveFish(int Place)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            float Radius = OwnReach * ActiveFish.Radius;
            Vector3 Position = ActiveFish.Position + ActiveFish.Move;
            ActiveFish.IsOnTarget = false;
            ActiveFish.IsOnFish = false;
            ActiveFish.IsOnOrnament = false;
            foreach (DarkCloud2AquariumFish OtherFish in ArrayFish)
            {
                if (OtherFish == null || OtherFish == ActiveFish)
                {
                    continue;
                }

                float Reach = Radius + OtherReach * OtherFish.Radius;
                if (PushAway(ActiveFish, Position, OtherFish.Position, Reach))
                {
                    ActiveFish.IsOnFish = true;
                    TouchFish(ActiveFish, OtherFish);
                }
            }

            foreach (Vector4 ActiveOrnament in ArrayOrnament[Tank])
            {
                if (PushAway(ActiveFish, Position, new Vector3(ActiveOrnament.X, ActiveOrnament.Y, ActiveOrnament.Z), ActiveOrnament.W + Radius))
                {
                    ActiveFish.Move.Y *= 1.05f;
                    ActiveFish.IsOnOrnament = true;
                }
            }

            if (Food != null && Food.State == DarkCloud2AquariumFood.States.Sink && ActiveFish.Thought == DarkCloud2AquariumFish.Thoughts.FoodEat
                && Vector3.Distance(Position, Food.ShownPosition) < Radius)
            {
                EatFood(Place);
            }

            ActiveFish.Position = KeepInside(Position + ActiveFish.Move, Radius, true, WallMargin, out ActiveFish.IsOnWall);
            ActiveFish.Turn();
        }

        private static bool PushAway(DarkCloud2AquariumFish ActiveFish, Vector3 Position, Vector3 Center, float Reach)
        {
            Vector3 Away = Position - Center;
            float Distance = Away.Length();
            if (Distance >= Reach)
            {
                return false;
            }

            if (Distance > 0f)
            {
                Away /= Distance;
            }

            ActiveFish.Move = (ActiveFish.Move + Away * (Reach - Distance)) * 0.75f;
            return true;
        }

        private void TouchFish(DarkCloud2AquariumFish ActiveFish, DarkCloud2AquariumFish OtherFish)
        {
            if (!IsCalm && (ActiveFish.Thought == DarkCloud2AquariumFish.Thoughts.Battle || ActiveFish.Thought == DarkCloud2AquariumFish.Thoughts.LoveChase))
            {
                ActiveFish.AddFatigue(1);
                ++ActiveFish.HitCount;
            }

            if (ActiveFish.Thought != DarkCloud2AquariumFish.Thoughts.Battle)
            {
                return;
            }

            if (!IsCalm)
            {
                ActiveFish.Data.AddHealth(-1);
                if (AquariumRandom.Next(100) < 8)
                {
                    ActiveFish.HitCount += 6;
                }

                if (HitWait == 0)
                {
                    ListEffectSound.Add(EffectHit);
                    HitWait = HitSoundWait;
                }
            }

            if (ActiveFish.Target == OtherFish)
            {
                ActiveFish.IsOnTarget = true;
                if (ActiveFish.Phase == DarkCloud2AquariumFish.Phases.Approach)
                {
                    ActiveFish.Phase = DarkCloud2AquariumFish.Phases.SwingStart;
                }
            }
        }

        private void EatFood(int Place)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            ActiveFish.EatenItem = Food.Row.ItemNumber;
            Bag.RemoveItem(Food.Row.ItemNumber, 1);
            Food = null;
            foreach (DarkCloud2AquariumFish OtherFish in ArrayFish)
            {
                if (OtherFish != null)
                {
                    OtherFish.ClearMark();
                }
            }

            DarkCloud2AquariumFish.Marks NewMark = DarkCloud2AquariumFish.Marks.Note;
            if (AquariumRandom.Next(2) != 0)
            {
                NewMark = DarkCloud2AquariumFish.Marks.Heart;
            }

            ActiveFish.ShowMark(NewMark);
            if (ActiveFish.EatenItem == DarkCloud2AquariumFood.ItemElectricWorm)
            {
                ElectricFish = Place;
            }
        }

        /// <summary>
        /// ParamStep: what the fish learns, digests, or dies of.
        /// </summary>
        private void StepLife(int Place, DarkCloud2ItemTable ItemTable)
        {
            DarkCloud2AquariumFish ActiveFish = ArrayFish[Place];
            if (ActiveFish.LearnFight())
            {
                ListSound.Add(SoundParameterUp);
            }

            ActiveFish.StepFlash();
            if (ActiveFish.EatenItem != 0)
            {
                foreach (DarkCloud2AquariumFood.FoodRow ActiveRow in DarkCloud2AquariumFood.ArrayFood)
                {
                    if (ActiveRow.ItemNumber == ActiveFish.EatenItem)
                    {
                        FeedFish(ActiveFish, ActiveRow, ItemTable);
                        break;
                    }
                }
            }

            if (ActiveFish.Data.Health > 0)
            {
                return;
            }

            ListBubbles.Add(new DarkCloud2AquariumBubbles(ActiveFish.Position, DeadBubbleCount, true, AquariumRandom));
            ListEffectSound.Add(EffectDead);
            ShowMessage(MessageDead, ActiveFish, ItemTable);
            RemoveFish(Place);
            ActiveFish.Slot.Clear();
            IsFishLost = true;
        }

        private void FeedFish(DarkCloud2AquariumFish ActiveFish, DarkCloud2AquariumFood.FoodRow Row, DarkCloud2ItemTable ItemTable)
        {
            if (ActiveFish.Data.HasFlag(DarkCloud2Fish.FlagFeedLimitReached))
            {
                ShowMessage(MessageFull, ActiveFish, ItemTable);
            }

            DarkCloud2Fish.Sexes OldSex = ActiveFish.Data.Sex;
            ActiveFish.Digest(Row);
            ListEffectSound.Add(EffectEat);
            if (ActiveFish.Data.Sex == OldSex)
            {
                return;
            }

            if (ActiveFish.Data.Sex == DarkCloud2Fish.Sexes.Male)
            {
                ShowMessage(MessageMale, ActiveFish, ItemTable);
            }
            else
            {
                ShowMessage(MessageFemale, ActiveFish, ItemTable);
            }
        }

        private void ShowMessage(int NewMessageNumber, DarkCloud2AquariumFish ActiveFish, DarkCloud2ItemTable ItemTable)
        {
            MessageNumber = NewMessageNumber;
            MessageName = GetFishName(ActiveFish.Slot, ItemTable);
            MessagePosition = ActiveFish.Position;
        }
    }
}
