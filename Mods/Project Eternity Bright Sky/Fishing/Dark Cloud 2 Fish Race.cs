using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A race of the Finny Frenzy (gyorace.cpp): the player's fish against five of its class twice around the pool, seen by the camera nearest to it.
    /// </summary>
    public class DarkCloud2FishRace
    {
        public enum Modes { Ready, GateOpen, Race, Finish, End }

        private const int PlayerFish = 0;
        public const int LapCount = 2;

        private const int ReadyTicks = 75;
        private const int GateTicks = 15;
        private const int FinishTicks = 120;
        private const int FadeTicks = 30;
        private const float TimeStep = 0.1f;

        /// <summary>
        /// The 60ths of a second in a step of the race.
        /// </summary>
        private const float TimeUnit = 20f;

        /// <summary>
        /// The rivals of a heat: 18 a class, of which the last one never swims.
        /// </summary>
        private const int RivalsInHeat = 18;
        private const int DrawnRivals = 17;

        private const string GatePart = "p03_i03h05";
        private const string GatePiece = "i03h05_03-m";
        private const string LeftGateFrame = "saku1";
        private const string RightGateFrame = "saku2";
        private const float GateStep = 0.20943952f;

        private const int SplashCount = 96;
        private const int BattleSplashSparks = 32;
        private const float BattleSplashSpread = 150f;
        private const float SwimSplashSpread = 10f;
        private const float BattleSplashFall = -0.05f;
        private const float SwimSplashFall = -0.1f;
        private const float BattleSplashSize = 1.2f;
        private const float SwimSplashSize = 0.6f;
        private const float SplashRise = -0.5f;
        private static readonly Rectangle SplashCell = new Rectangle(425, 85, 42, 42);
        private const float ShakeForce = 0.05f;

        private const int SoundGate = 0;
        private const int SoundUnderWater = 2;
        private const int SoundFirstSwim = 3;
        private const int SoundFirstDive = 9;
        private const int LoopKeptTicks = 2;

        private static readonly Vector3 StartCameraPosition = new Vector3(225f, 38f, 168f);
        private static readonly Vector3 StartCameraTarget = new Vector3(222f, 0f, 0f);
        private const float CameraSlowness = 20f;
        private static readonly Vector3[] ArrayCameraPosition =
            {
                new Vector3(275f, 58f, -167f), new Vector3(255f, -18f, 267f), new Vector3(66f, 100f, -666f), new Vector3(-180f, -18f, 100f), new Vector3(-66f, 80f, 666f)
            };

        private readonly Random RaceRandom;
        private readonly GridFloor Floor;
        private readonly RoomWaterView Water;
        private readonly StoryEventFade Fade;
        private readonly ActionSounds Sounds;
        private readonly DarkCloud2RaceEntry Entry;

        /// <summary>
        /// The fish of the title's Free Race, null in the Finny Frenzy.
        /// </summary>
        private readonly DarkCloud2RaceRoster Roster;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly DarkCloud2RaceCommentary Commentary;
        public readonly DarkCloud2RaceSimulation Simulation;
        public readonly List<DarkCloud2RaceFish> ListFish;

        /// <summary>
        /// The fish's numbers, the first one's first.
        /// </summary>
        private readonly List<int> ListFishByPlace;
        public readonly ActionBattleEffects Splashes;

        public Modes Mode;
        private int ModeTicks;

        /// <summary>
        /// In steps of the simulation.
        /// </summary>
        private float RaceTime;
        private float GateAngle;
        private int CameraNumber;

        /// <summary>
        /// The fish the camera and the board follow: the player's, or the first one of a Free Race.
        /// </summary>
        public int Hero;
        public Vector3 CameraPosition;
        public Vector3 CameraTarget;

        public DarkCloud2FishRace(DarkCloud2RaceEntry Entry, DarkCloud2ItemTable ItemTable, DarkCloud2RivalFish Rivals, Random RaceRandom, GridFloor Floor,
            RoomWaterView Water, StoryEventFade Fade, StoryEventMessage Message, MenuMessageBank Lines, ActionSounds Sounds, List<string> ListLoadError)
        {
            this.Entry = Entry;
            Roster = Entry.Roster;
            this.ItemTable = ItemTable;
            this.RaceRandom = RaceRandom;
            this.Floor = Floor;
            this.Water = Water;
            this.Fade = Fade;
            this.Sounds = Sounds;
            Simulation = new DarkCloud2RaceSimulation(GetEntrants(Rivals));
            Commentary = new DarkCloud2RaceCommentary(Simulation, Message, Lines, Sounds);
            Splashes = new ActionBattleEffects(RaceRandom, SplashCount);
            ListFish = new List<DarkCloud2RaceFish>();
            ListFishByPlace = new List<int>();
            for (int F = 0; F < Simulation.ListEntrant.Count; ++F)
            {
                ListFish.Add(new DarkCloud2RaceFish(Simulation.ListEntrant[F], Simulation.GetStep(F, 0f), ListLoadError));
                ListFishByPlace.Add(F);
            }

            Mode = Modes.Ready;
            ModeTicks = ReadyTicks;
            RaceTime = 0f;
            GateAngle = 0f;
            CameraNumber = ArrayCameraPosition.Length;
            CameraPosition = StartCameraPosition;
            CameraTarget = StartCameraTarget;
            Hero = PlayerFish;
            Fade.FadeIn(FadeTicks, Vector3.Zero);
        }

        /// <summary>
        /// The title's Free Race, where no fish is the player's more than another.
        /// </summary>
        public bool IsFree
        {
            get
            {
                return Roster != null;
            }
        }

        public bool IsUnderWater
        {
            get
            {
                return CameraPosition.Y < 0f;
            }
        }

        private List<DarkCloud2RaceEntrant> GetEntrants(DarkCloud2RivalFish Rivals)
        {
            if (IsFree)
            {
                return GetFreeEntrants(Rivals);
            }

            return GetHeatEntrants(DarkCloud2Aquarium.GetFishName(Entry.FishSlot, ItemTable), Rivals);
        }

        /// <summary>
        /// sgInitGyoRace with OmakeFlag: the fish made ready, each in its lane, and rivals without any tactics in the lanes left.
        /// </summary>
        private List<DarkCloud2RaceEntrant> GetFreeEntrants(DarkCloud2RivalFish Rivals)
        {
            List<int> ListRivalNumber = new List<int>();
            List<DarkCloud2RaceEntrant> ListEntrant = new List<DarkCloud2RaceEntrant>();
            for (int L = 0; L < DarkCloud2RaceSimulation.LaneCount; ++L)
            {
                PartyBagSlot LaneSlot = Roster.GetEntrant(L);
                if (LaneSlot != null)
                {
                    ListEntrant.Add(new DarkCloud2RaceEntrant(LaneSlot, DarkCloud2Aquarium.GetFishName(LaneSlot, ItemTable), DarkCloud2RaceResult.NoRival, Entry.RaceClass,
                        Roster.ArrayTactics[L], L, LaneSlot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina]));
                    continue;
                }

                int RivalNumber = Entry.Heat * RivalsInHeat + RaceRandom.Next(DrawnRivals);
                while (ListRivalNumber.Contains(RivalNumber))
                {
                    RivalNumber = Entry.Heat * RivalsInHeat + RaceRandom.Next(DrawnRivals);
                }

                ListRivalNumber.Add(RivalNumber);
                PartyBagSlot RivalSlot = Rivals.GetRival(Entry.RaceClass, RivalNumber);
                ListEntrant.Add(new DarkCloud2RaceEntrant(RivalSlot, RivalSlot.Fish.Name, RivalNumber, Entry.RaceClass, DarkCloud2RaceRoster.NoTactics, L,
                    RivalSlot.Fish.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina]));
            }

            return ListEntrant;
        }

        /// <summary>
        /// sgInitGyoRace: the player's fish, tired by its races, and rivals of its class for the heat. From the second heat on, the ones that came through the
        /// last one with it take the first places.
        /// </summary>
        private List<DarkCloud2RaceEntrant> GetHeatEntrants(string HeroName, DarkCloud2RivalFish Rivals)
        {
            List<PartyBagSlot> ListSlot = new List<PartyBagSlot>();
            List<int> ListRivalNumber = new List<int>();
            List<int> ListRivalClass = new List<int>();
            ListSlot.Add(Entry.FishSlot);
            ListRivalNumber.Add(DarkCloud2RaceResult.NoRival);
            ListRivalClass.Add(Entry.RaceClass);
            if (Entry.Heat > 0)
            {
                for (int R = 0; R < Entry.Heat; ++R)
                {
                    DarkCloud2RaceResult KeptResult = Entry.ListResult[R];
                    if (KeptResult.RivalNumber != DarkCloud2RaceResult.NoRival)
                    {
                        ListSlot.Add(Rivals.GetRival(KeptResult.RaceClass, KeptResult.RivalNumber));
                        ListRivalNumber.Add(KeptResult.RivalNumber);
                        ListRivalClass.Add(KeptResult.RaceClass);
                    }
                }
            }

            while (ListSlot.Count < DarkCloud2RaceSimulation.LaneCount)
            {
                int RivalNumber = Entry.Heat * RivalsInHeat + RaceRandom.Next(DrawnRivals);
                if (!ListRivalNumber.Contains(RivalNumber))
                {
                    ListSlot.Add(Rivals.GetRival(Entry.RaceClass, RivalNumber));
                    ListRivalNumber.Add(RivalNumber);
                    ListRivalClass.Add(Entry.RaceClass);
                }
            }

            DarkCloud2Fish HeroFish = Entry.FishSlot.Fish;
            if (Entry.Heat == 0)
            {
                ++HeroFish.Fatigue;
            }

            int HeroStamina = HeroFish.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina];
            HeroStamina = (int)(HeroStamina - 0.1f * (HeroFish.Fatigue - 1) * HeroStamina);
            int FirstLane = RaceRandom.Next(DarkCloud2RaceSimulation.LaneCount);
            List<DarkCloud2RaceEntrant> ListEntrant = new List<DarkCloud2RaceEntrant>();
            ListEntrant.Add(new DarkCloud2RaceEntrant(Entry.FishSlot, HeroName, DarkCloud2RaceResult.NoRival, Entry.RaceClass, Entry.Tactics, FirstLane, HeroStamina));
            for (int S = 1; S < ListSlot.Count; ++S)
            {
                DarkCloud2Fish RivalFish = ListSlot[S].Fish;
                ListEntrant.Add(new DarkCloud2RaceEntrant(ListSlot[S], RivalFish.Name, ListRivalNumber[S], ListRivalClass[S],
                    RaceRandom.Next(DarkCloud2RaceSwimmer.TacticCount), (FirstLane + S) % DarkCloud2RaceSimulation.LaneCount,
                    RivalFish.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina]));
            }

            return ListEntrant;
        }

        /// <summary>
        /// sgLoopGyoRace, once a tick.
        /// </summary>
        public void Step()
        {
            switch (Mode)
            {
                case Modes.Ready:
                    --ModeTicks;
                    if (ModeTicks <= 0)
                    {
                        Mode = Modes.GateOpen;
                        ModeTicks = GateTicks;
                        Sounds.Play(DarkCloud2FishRaceContent.SoundBank, SoundGate);
                    }

                    break;

                case Modes.GateOpen:
                    GateAngle = Math.Min(MathHelper.PiOver2, GateAngle + GateStep);
                    Floor.TurnRoomFrame(GatePart, GatePiece, LeftGateFrame, new Vector3(0f, GateAngle, 0f));
                    Floor.TurnRoomFrame(GatePart, GatePiece, RightGateFrame, new Vector3(0f, -GateAngle, 0f));
                    --ModeTicks;
                    if (ModeTicks <= 0)
                    {
                        Mode = Modes.Race;
                    }

                    break;

                case Modes.Race:
                    StepRace();
                    StepCamera();
                    if (IsRaceOver())
                    {
                        Mode = Modes.Finish;
                        ModeTicks = FinishTicks;
                    }

                    break;

                case Modes.Finish:
                    StepRace();
                    StepCamera();
                    --ModeTicks;
                    if (ModeTicks == FadeTicks)
                    {
                        Fade.FadeOut(FadeTicks, Vector3.Zero);
                    }

                    if (ModeTicks <= 0)
                    {
                        Mode = Modes.End;
                        SetResults();
                    }

                    break;
            }

            foreach (DarkCloud2RaceFish ActiveFish in ListFish)
            {
                ActiveFish.StepMotion();
            }

            Splashes.Step();
            Commentary.Step(RaceTime, ListFishByPlace);
            Fade.Step();
            if (Mode == Modes.Race || Mode == Modes.Finish)
            {
                KeepSwimSounds();
            }
        }

        private bool IsRaceOver()
        {
            foreach (DarkCloud2RaceFish ActiveFish in ListFish)
            {
                if (ActiveFish.Step.State != DarkCloud2RaceStep.States.Goal)
                {
                    return false;
                }
            }

            return true;
        }

        private void StepRace()
        {
            RaceTime += TimeStep;
            for (int F = 0; F < ListFish.Count; ++F)
            {
                ListFish[F].Step = Simulation.GetStep(F, RaceTime);
            }

            UpdatePlaces();
            UpdateTimes();
            foreach (DarkCloud2RaceFish ActiveFish in ListFish)
            {
                Vector3 Move = ActiveFish.Move();
                AddSplash(ActiveFish, Move);
                Water.Shake(ActiveFish.Position, ShakeForce * (4f * (float)RaceRandom.NextDouble() - 2f));
            }
        }

        /// <summary>
        /// The places of the fish still in the race; the others keep the one they came in.
        /// </summary>
        private void UpdatePlaces()
        {
            for (int F = 0; F < ListFish.Count; ++F)
            {
                if (ListFish[F].Step.State == DarkCloud2RaceStep.States.Goal)
                {
                    ListFish[F].Place = Simulation.GetPlace(F);
                    continue;
                }

                ListFish[F].Place = 0;
                for (int O = 0; O < ListFish.Count; ++O)
                {
                    if (O != F && (ListFish[O].Step.State == DarkCloud2RaceStep.States.Goal || ListFish[O].Step.Position > ListFish[F].Step.Position
                        || (ListFish[O].Step.Position == ListFish[F].Step.Position && O < F)))
                    {
                        ++ListFish[F].Place;
                    }
                }
            }

            for (int F = 0; F < ListFish.Count; ++F)
            {
                ListFishByPlace[ListFish[F].Place] = F;
            }

            if (IsFree)
            {
                Hero = ListFishByPlace[0];
            }
        }

        private void UpdateTimes()
        {
            for (int F = 0; F < ListFish.Count; ++F)
            {
                float TotalTime = TimeUnit * RaceTime;
                if (ListFish[F].Step.State == DarkCloud2RaceStep.States.Goal)
                {
                    TotalTime = TimeUnit * Simulation.ArrayGoalTime[F];
                }

                ListFish[F].UpdateTimes(TimeUnit * RaceTime, TotalTime);
            }
        }

        private void AddSplash(DarkCloud2RaceFish SwimmingFish, Vector3 Move)
        {
            Vector3 Direction = Vector3.Zero;
            if (Move != Vector3.Zero)
            {
                Direction = -Vector3.Normalize(Move);
            }

            Direction.Y = SplashRise;
            if (SwimmingFish.Step.State == DarkCloud2RaceStep.States.Battle)
            {
                Splashes.SetSplash(SwimmingFish.Position, Direction, BattleSplashSpread, BattleSplashFall, BattleSplashSparks,
                    BattleSplashSize + (float)RaceRandom.NextDouble(), SplashCell);
            }
            else
            {
                Splashes.SetSplash(SwimmingFish.Position, Direction, SwimSplashSpread, SwimSplashFall, (int)Move.Length(),
                    SwimSplashSize + (float)RaceRandom.NextDouble(), SplashCell);
            }
        }

        /// <summary>
        /// AutoCam: the camera nearest to the player's fish, which turns after it.
        /// </summary>
        private void StepCamera()
        {
            Vector3 HeroPosition = ListFish[Hero].Position;
            int NearestCamera = 0;
            for (int C = 1; C < ArrayCameraPosition.Length; ++C)
            {
                if (Vector3.Distance(HeroPosition, ArrayCameraPosition[C]) < Vector3.Distance(HeroPosition, ArrayCameraPosition[NearestCamera]))
                {
                    NearestCamera = C;
                }
            }

            if (NearestCamera != CameraNumber)
            {
                CameraNumber = NearestCamera;
                CameraPosition = ArrayCameraPosition[NearestCamera];
                CameraTarget = HeroPosition;
            }
            else
            {
                CameraTarget += (HeroPosition - CameraTarget) / CameraSlowness;
            }
        }

        /// <summary>
        /// Each fish is heard in the water while the camera is under it, else at its surface.
        /// </summary>
        private void KeepSwimSounds()
        {
            int FirstSound = SoundFirstSwim;
            if (IsUnderWater)
            {
                FirstSound = SoundFirstDive;
                Sounds.KeepLoop(DarkCloud2FishRaceContent.SoundBank, SoundUnderWater, LoopKeptTicks, SoundUnderWater);
            }

            for (int F = 0; F < ListFish.Count; ++F)
            {
                Sounds.KeepLoop(DarkCloud2FishRaceContent.SoundBank, FirstSound + F, LoopKeptTicks, FirstSound + F, ListFish[F].Position);
            }
        }

        /// <summary>
        /// The places of all the fish, for the board of the results and the next heat.
        /// </summary>
        private void SetResults()
        {
            Entry.ListResult.Clear();
            for (int P = 0; P < Simulation.ListEntrant.Count; ++P)
            {
                for (int F = 0; F < Simulation.ListEntrant.Count; ++F)
                {
                    if (Simulation.GetPlace(F) == P)
                    {
                        DarkCloud2RaceEntrant Placed = Simulation.ListEntrant[F];
                        Entry.ListResult.Add(new DarkCloud2RaceResult(Placed.Name, TimeUnit * Simulation.ArrayGoalTime[F], Placed.RivalNumber, Entry.RaceClass));
                    }
                }
            }
        }
    }
}
