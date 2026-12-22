using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the people of Jurak Mall, of the Starlight Temple or of the Luna Lab (npc_place4.cfg and place.cfg): their number among the characters of its script, where they stand
    /// or walk, and where the party talks to them from.
    /// </summary>
    public class FuturePerson
    {
        /// <summary>
        /// NPC_INFO's shown and hidden frames: the researchers of one pack wear their helmet or not.
        /// </summary>
        private enum Heads { Own, Bare, Helmet }

        /// <summary>
        /// The number of the first of them, over those of the scenes' own characters.
        /// </summary>
        public const int FirstNumber = 200;

        private const string StandMotion = "立ち";
        private const string SitMotion = "座り";
        private const string WalkMotion = "歩き";
        private const string MoonManPack = "chara/p03_07a.chr";
        private const string MoonWomanPack = "chara/p03_08a.chr";
        private const string ResearcherPack = "chara/p03_11a.chr";
        private const string PhoneResearcherPack = "chara/p03_34a.chr";
        private const string ThirdResearcherPack = "chara/p03_35a.chr";
        private const string FourthResearcherPack = "chara/p03_36a.chr";

        /// <summary>
        /// The frames of a researcher's pack: the bare face, and the helmet with its lamp.
        /// </summary>
        private const string FaceNode = "face1";
        private const string HelmetNode = "met";
        private const string LampNode = "ramp";

        /// <summary>
        /// The Great Sage Crest, who is there once the moon crystal is.
        /// </summary>
        public const int CrestNumber = 205;

        /// <summary>
        /// CVillagerMngr::Step: how fast they walk, how near a place of their way counts as reached, and how much of a turn they take a tick.
        /// </summary>
        private const float WalkSpeed = 0.8f;
        private const float ReachDistance = 10f;
        private const float TurnShare = 8f;
        private const float StepHeight = 15f;

        public readonly int Number;
        public readonly string PackPath;
        public readonly Vector3 StartPosition;
        public readonly float StartFacing;

        /// <summary>
        /// TALK_OFFSET: how far in front of them the party talks to them, over a counter.
        /// </summary>
        private readonly float TalkReach;

        /// <summary>
        /// The places they walk to one after the other, empty for those who stay, and how long they wait at each.
        /// </summary>
        private readonly Vector3[] ArrayWay;
        private readonly int[] ArrayWaitTicks;
        private readonly string StayMotion;
        private readonly Heads Head;
        private int WayIndex;
        private int WaitTicksLeft;

        private FuturePerson(int Number, string PackPath, Vector3 StartPosition, float StartFacing, float TalkReach, string StayMotion, Vector3[] ArrayWay,
            int[] ArrayWaitTicks)
        {
            this.Number = Number;
            this.PackPath = PackPath;
            this.StartPosition = StartPosition;
            this.StartFacing = StartFacing;
            this.TalkReach = TalkReach;
            this.ArrayWay = ArrayWay;
            this.StayMotion = StayMotion;
            this.ArrayWaitTicks = ArrayWaitTicks;
            Head = Heads.Own;
            WayIndex = 0;
            WaitTicksLeft = 0;
        }

        /// <summary>
        /// Someone who stays where they are.
        /// </summary>
        private FuturePerson(int Number, string PackPath, Vector3 StartPosition, float StartFacing, float TalkReach, string StayMotion)
            : this(Number, PackPath, StartPosition, StartFacing, TalkReach, StayMotion, Array.Empty<Vector3>(), Array.Empty<int>())
        {
        }

        /// <summary>
        /// Someone of the Luna Lab, who walks when there is a way.
        /// </summary>
        private FuturePerson(int Number, string PackPath, Vector3 StartPosition, float StartFacing, Heads Head, Vector3[] ArrayWay, int[] ArrayWaitTicks)
            : this(Number, PackPath, StartPosition, StartFacing, 0f, StandMotion, ArrayWay, ArrayWaitTicks)
        {
            this.Head = Head;
        }

        private FuturePerson(int Number, string PackPath, Vector3 StartPosition, float StartFacing, Heads Head)
            : this(Number, PackPath, StartPosition, StartFacing, Head, Array.Empty<Vector3>(), Array.Empty<int>())
        {
        }

        /// <summary>
        /// The people of a map, none for a map without any.
        /// </summary>
        public static FuturePerson[] CreatePeople(int MapNumber)
        {
            switch (MapNumber)
            {
                case TownRoom.MallMap:
                    return CreateMallPeople();

                case TownRoom.TempleMap:
                    return CreateTemplePeople();

                case TownRoom.BistroMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(200, "chara/p00_19a.chr", new Vector3(0f, 0f, 130f), 3.14f, 50f, StandMotion),
                        new FuturePerson(207, "chara/p03_37a.chr", new Vector3(-69f, 0f, -6.3f), -2.52f, 0f, SitMotion),
                        new FuturePerson(208, "chara/p01_20a.chr", new Vector3(75.1f, 0f, -25.5f), 0.57f, 0f, SitMotion)
                    };

                case TownRoom.TempleItemsMap:
                    return CreateItemsPeople();

                case TownRoom.TempleWeaponsMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(204, MoonManPack, new Vector3(3.9f, 1.4f, -103.3f), 0.08f, 50f, StandMotion),
                        new FuturePerson(211, MoonManPack, new Vector3(-219.6f, -20.6f, -83.7f), 0.61f, 0f, StandMotion),
                        new FuturePerson(212, MoonWomanPack, new Vector3(247.8f, -20.6f, -13.2f), 1.62f, 0f, StandMotion)
                    };

                case TownRoom.LabMap:
                    return CreateLabPeople();

                case TownRoom.CentralLabMap:
                    return CreateCentralLabPeople();

                case TownRoom.FirstLabMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(301, "chara/p00_31a.chr", new Vector3(-106.1f, 0f, 50.3f), -1.02f, Heads.Own),
                        new FuturePerson(302, PhoneResearcherPack, new Vector3(213.3f, 20f, 147.8f), -1.65f, Heads.Own),
                        new FuturePerson(318, ResearcherPack, new Vector3(147.3f, 20f, -16.6f), -1.47f, Heads.Bare),
                        new FuturePerson(319, ResearcherPack, new Vector3(357.8f, 21.4f, -66.7f), -0.33f, Heads.Helmet),
                        new FuturePerson(320, ResearcherPack, new Vector3(-101.5f, 0f, 20.4f), 1.92f, Heads.Helmet)
                    };

                case TownRoom.SecondLabMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(303, "chara/p00_32a.chr", new Vector3(102f, 0f, 49.8f), 1.24f, Heads.Own),
                        new FuturePerson(304, PhoneResearcherPack, new Vector3(-83.8f, 0f, 104.6f), 1.51f, Heads.Own),
                        new FuturePerson(321, ResearcherPack, new Vector3(-249f, 20f, 33.9f), -1.57f, Heads.Bare),
                        new FuturePerson(322, ResearcherPack, new Vector3(-294.1f, 21.4f, 23.6f), 1.48f, Heads.Helmet),
                        new FuturePerson(323, ResearcherPack, new Vector3(32.4f, 1.4f, 197f), -1.17f, Heads.Helmet)
                    };

                case TownRoom.ThirdLabMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(305, ThirdResearcherPack, new Vector3(-90.8f, 0f, 90.2f), -1.33f, Heads.Own),
                        new FuturePerson(324, ResearcherPack, new Vector3(102.2f, 69.1f, -150.4f), 0.79f, Heads.Bare),
                        new FuturePerson(325, ResearcherPack, new Vector3(-176.1f, 1.4f, 157.5f), 3.14f, Heads.Helmet),
                        new FuturePerson(326, ResearcherPack, new Vector3(158.6f, 20f, -250.6f), -2.3f, Heads.Helmet)
                    };

                case TownRoom.FourthLabMap:
                    return new FuturePerson[]
                    {
                        new FuturePerson(306, FourthResearcherPack, new Vector3(-48.8f, 0f, 114.9f), 1.59f, Heads.Own),
                        new FuturePerson(327, ResearcherPack, new Vector3(106.3f, 0f, 3.4f), -1.65f, Heads.Bare),
                        new FuturePerson(328, ResearcherPack, new Vector3(97.5f, 0f, -43.5f), -1.54f, Heads.Helmet),
                        new FuturePerson(329, ResearcherPack, new Vector3(90.4f, 0f, 59.4f), -1.95f, Heads.Helmet)
                    };

                default:
                    return Array.Empty<FuturePerson>();
            }
        }

        private static FuturePerson[] CreateMallPeople()
        {
            Vector3[] ArrayRound =
            {
                new Vector3(121.8f, -6.8f, 882.9f), new Vector3(-142.5f, 13.6f, 1193.9f), new Vector3(-15.9f, 23.7f, 1477.3f), new Vector3(142.8f, 19.4f, 1282.4f),
                new Vector3(200.8f, -0.7f, 609.9f), new Vector3(376.8f, -4.7f, 910.5f)
            };
            return new FuturePerson[]
            {
                new FuturePerson(100, "chara/p03_01a.chr", new Vector3(-98.7f, -2.7f, 936.7f), 0.62f, 0f, StandMotion),
                new FuturePerson(101, "chara/p03_02a.chr", new Vector3(-291.7f, 282f, 240.6f), 0f, 40f, StandMotion),
                new FuturePerson(102, "chara/p03_03a.chr", new Vector3(100f, 2f, 300f), 0.6f, 0f, StandMotion),
                new FuturePerson(103, "chara/p03_04a.chr", new Vector3(30f, 210f, 250f), 0f, 20f, StandMotion),
                new FuturePerson(104, "chara/p03_02a.chr", new Vector3(254f, 268.6f, 976.5f), 0.54f, 0f, StandMotion),
                new FuturePerson(105, "chara/p03_03a.chr", new Vector3(376.8f, -4.7f, 910.5f), -1.56f, 0f, StandMotion, ArrayRound, new int[] { 0, 30, 0, 0, 0, 30 })
            };
        }

        /// <summary>
        /// The moon people of the temple: two on the lower prayer site, the Great Sage Crest and Kelme at the crystal, one in the hills, one who walks around.
        /// </summary>
        private static FuturePerson[] CreateTemplePeople()
        {
            Vector3[] ArrayRound =
            {
                new Vector3(-274.1f, 107.6f, 354.9f), new Vector3(-350.6f, 107.6f, 272.2f), new Vector3(-354.4f, 107.6f, -273.2f), new Vector3(-283.7f, 107.6f, -346.3f),
                new Vector3(287.2f, 107.6f, -347.4f), new Vector3(343f, 107.6f, -273.2f), new Vector3(344f, 107.6f, 278.4f), new Vector3(276.5f, 107.6f, 350.8f)
            };
            return new FuturePerson[]
            {
                new FuturePerson(202, MoonWomanPack, new Vector3(-695.5f, 149.8f, -651.7f), -2.47f, 0f, StandMotion),
                new FuturePerson(203, MoonManPack, new Vector3(-32.1f, 167.9f, 12.1f), -2.4f, 0f, StandMotion),
                new FuturePerson(CrestNumber, "chara/p00_16a.chr", new Vector3(-215.9f, 453.8f, -214.7f), 0.78f, 0f, StandMotion),
                new FuturePerson(206, MoonWomanPack, new Vector3(-266.4f, 453.8f, -168.3f), 0.73f, 0f, StandMotion),
                new FuturePerson(213, MoonManPack, new Vector3(835.8f, 214.5f, 872.1f), 0.93f, 0f, StandMotion),
                new FuturePerson(214, MoonWomanPack, new Vector3(276.5f, 107.6f, 350.8f), -1.56f, 0f, StandMotion, ArrayRound, new int[ArrayRound.Length])
            };
        }

        private static FuturePerson[] CreateItemsPeople()
        {
            Vector3[] ArrayRound =
            {
                new Vector3(223f, 20f, -93.5f), new Vector3(232.4f, 20f, 39.7f), new Vector3(-184.5f, 23.2f, 40.7f), new Vector3(-263f, 20f, 2.7f),
                new Vector3(-188.2f, 19.9f, -71.6f), new Vector3(-1.3f, 0.2f, -60f)
            };
            return new FuturePerson[]
            {
                new FuturePerson(201, MoonManPack, new Vector3(0f, 0f, -160f), 0f, 40f, StandMotion),
                new FuturePerson(209, MoonManPack, new Vector3(-213.7f, 20f, -105.1f), -2.54f, 0f, StandMotion),
                new FuturePerson(210, MoonWomanPack, new Vector3(-1.3f, 0.2f, -60f), 1.94f, 0f, StandMotion, ArrayRound, new int[] { 120, 0, 0, 120, 0, 0 })
            };
        }

        /// <summary>
        /// Outside the laboratories: one at the time gate, two at the runway, and one before each of the four.
        /// </summary>
        private static FuturePerson[] CreateLabPeople()
        {
            return new FuturePerson[]
            {
                new FuturePerson(300, ResearcherPack, new Vector3(98f, 270f, 1501.3f), 0.04f, Heads.Bare),
                new FuturePerson(307, PhoneResearcherPack, new Vector3(108.4f, 360f, -514.8f), 0.01f, Heads.Own),
                new FuturePerson(308, ThirdResearcherPack, new Vector3(7.8f, 360f, -2138.3f), -3.11f, Heads.Own),
                new FuturePerson(311, FourthResearcherPack, new Vector3(945.6f, 190f, -162f), -2.48f, Heads.Own),
                new FuturePerson(312, ResearcherPack, new Vector3(-1041.2f, 190f, -2129f), 0.78f, Heads.Bare),
                new FuturePerson(313, ResearcherPack, new Vector3(892.5f, 190f, -1985.1f), -2.41f, Heads.Helmet),
                new FuturePerson(314, PhoneResearcherPack, new Vector3(-915.6f, 190f, -440.6f), -2.65f, Heads.Own)
            };
        }

        private static FuturePerson[] CreateCentralLabPeople()
        {
            Vector3[] ArrayRound =
            {
                new Vector3(22f, 0f, 590.1f), new Vector3(-35.6f, 0f, 1217.8f), new Vector3(-71.9f, 0f, 558.8f), new Vector3(-424.6f, 0f, 228.5f),
                new Vector3(41.2f, 0f, 517.5f), new Vector3(420.5f, 0f, 348.7f)
            };
            return new FuturePerson[]
            {
                new FuturePerson(309, ResearcherPack, new Vector3(-150.5f, 14.7f, 314.8f), 2.76f, Heads.Helmet),
                new FuturePerson(310, FourthResearcherPack, new Vector3(-90f, 0f, -606f), 0.15f, Heads.Own),
                new FuturePerson(315, PhoneResearcherPack, new Vector3(-39.7f, 311.3f, 791.7f), -3.13f, Heads.Own),
                new FuturePerson(316, ThirdResearcherPack, new Vector3(-129.4f, 14.7f, 288.1f), -0.64f, Heads.Own),
                new FuturePerson(317, ResearcherPack, new Vector3(420.5f, 0f, 348.7f), -0.83f, Heads.Bare, ArrayRound, new int[] { 0, 120, 0, 0, 0, 0 })
            };
        }

        /// <summary>
        /// The person comes into the scene.
        /// </summary>
        public void Load(StoryEventScene Scene)
        {
            Scene.LoadPack(Number, PackPath);
            StoryEventObject Person = Scene.GetCharacter(Number);
            if (Person == null)
            {
                return;
            }

            Person.SetPosition(StartPosition);
            Person.SetRotation(new Vector3(0f, StartFacing, 0f));
            Person.SetMotion(StayMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
            if (Head != Heads.Own)
            {
                Person.SetNodeShown(FaceNode, Head == Heads.Bare);
                Person.SetNodeShown(HelmetNode, Head == Heads.Helmet);
                Person.SetNodeShown(LampNode, Head == Heads.Helmet);
            }
        }

        /// <summary>
        /// Where the party stands to talk to them.
        /// </summary>
        public Vector3 GetTalkPlace(StoryEventObject Person)
        {
            float Facing = Person.GetRotation().Y;
            return Person.GetPosition() + new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing)) * TalkReach;
        }

        /// <summary>
        /// One tick of the way they walk, or of their turn back to where they look once a talk is over.
        /// </summary>
        public void Step(StoryEventObject Person, DungeonCollision Collision)
        {
            if (ArrayWay.Length == 0)
            {
                Turn(Person, StartFacing);
                SetMotion(Person, StayMotion);
                return;
            }

            if (WaitTicksLeft > 0)
            {
                --WaitTicksLeft;
                SetMotion(Person, StandMotion);
                return;
            }

            Vector3 Position = Person.GetPosition();
            Vector3 Way = ArrayWay[WayIndex] - Position;
            Way.Y = 0f;
            if (Way.Length() < ReachDistance)
            {
                WaitTicksLeft = ArrayWaitTicks[WayIndex];
                WayIndex = (WayIndex + 1) % ArrayWay.Length;
                return;
            }

            Position += Vector3.Normalize(Way) * WalkSpeed;
            float GroundHeight;
            if (Collision.GetGroundHeight(Position, StepHeight, DungeonCollision.TownMode, out GroundHeight))
            {
                Position.Y = GroundHeight;
            }

            Person.SetPosition(Position);
            Turn(Person, (float)Math.Atan2(Way.X, Way.Z));
            SetMotion(Person, WalkMotion);
        }

        private static void Turn(StoryEventObject Person, float Facing)
        {
            float OldFacing = Person.GetRotation().Y;
            Person.SetRotation(new Vector3(0f, MathHelper.WrapAngle(OldFacing + MathHelper.WrapAngle(Facing - OldFacing) / TurnShare), 0f));
        }

        private static void SetMotion(StoryEventObject Person, string MotionName)
        {
            if (Person.GetMotionName() != MotionName)
            {
                Person.SetMotion(MotionName, 0, StoryEventObject.OwnStep);
            }
        }
    }
}
