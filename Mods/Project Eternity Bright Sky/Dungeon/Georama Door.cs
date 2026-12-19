using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A house door (an EPARTS_FUNC_DOOR record with its side and extent records of the same link): in town, the way into the interior the
    /// house's MAPJUMP names (EdInitEventPoint, EdGetEvent); in an interior, the way out (SearchMapJump) and where the player arrives
    /// (GetMapJumpPos). Confirm opens it within 10 of it, facing its way: 0.8 either side in town, 0.87 inside. Its program (the record's first
    /// value) runs in place of the plain door, as Chief Bonga's runs program 13. The side record's first value is its sound and motion kind
    /// (EdDoorOpenSe, EdDoorCloseSe, EdGetDoorMotion); the camera looks from its extent, 40 to the side, 50 up and 80 back unless an extent
    /// record stands for it.
    /// </summary>
    public class GeoramaDoor
    {
        public const int NoProgram = 0;
        public const int NoSound = -1;
        public const float TriggerDistance = 10f;
        public const float TownFacingRange = 0.8f;
        public const float InteriorFacingRange = 0.87f;
        public const int SideA = 1;
        public const int SideB = -1;
        public const int NoSide = 0;
        private const int DoorExtentKind = 16;
        private static readonly Vector3 DefaultExtent = new Vector3(40f, 50f, -80f);
        private static readonly int[] ArrayOpenSound = { 0x6C, 0x7E, 0x6E, 0x80, 0x74, 0x82, 0x70, 0x72 };
        private static readonly int[] ArrayCloseSound = { 0x6D, 0x7F, 0x6F, 0x81, 0x75, 0x83, 0x71, 0x73 };
        private static readonly int[] ArrayClosedMotion = { 3, 10, 3, 10, 3, 10, 10, 10 };
        private static readonly int[] ArrayOpenedMotion = { 4, 10, 4, 10, 4, 10, 10, 10 };

        /// <summary>
        /// The interior it leads to in town, the interior it is in inside.
        /// </summary>
        public readonly string InteriorName;

        /// <summary>
        /// The plot of the house in town (EdInteriorPartsNo), -1 for a BUILD's door or inside.
        /// </summary>
        public readonly int Plot;
        public readonly int LinkNumber;
        public readonly Vector3 Position;
        public readonly float Turn;

        /// <summary>
        /// Where the camera looks from while the door opens, and back in town (the event place's extent).
        /// </summary>
        public readonly Vector3 CameraPosition;
        public readonly int Program;
        public readonly int Side;
        public readonly int SoundKind;

        /// <summary>
        /// Where the player stands while the door opens: the side record inside (GetDoorPos), the door itself in town.
        /// </summary>
        public readonly Vector3 StandPosition;
        public readonly float StandTurn;

        /// <summary>
        /// How near the player opens it (EdGetEvent's trigger_range[0]): 10, or what an ENTRANCE line says.
        /// </summary>
        public float Range;

        public GeoramaDoor(string InteriorName, int Plot, int LinkNumber, Vector3 Position, float Turn, Vector3 CameraPosition, int Program, int Side,
            int SoundKind, Vector3 StandPosition, float StandTurn)
        {
            this.InteriorName = InteriorName;
            this.Plot = Plot;
            this.LinkNumber = LinkNumber;
            this.Position = Position;
            this.Turn = Turn;
            this.CameraPosition = CameraPosition;
            this.Program = Program;
            this.Side = Side;
            this.SoundKind = SoundKind;
            this.StandPosition = StandPosition;
            this.StandTurn = StandTurn;
            Range = TriggerDistance;
        }

        /// <summary>
        /// The doors of a town part with its MAPJUMPs (EdInitEventPoint): a door record of a link leads where that link's MAPJUMP says (the
        /// first MAPJUMP's map for a link none names); a MAPJUMP whose link no record has stands where its ENTRANCE says, in the part's space.
        /// </summary>
        public static void AddDoors(List<GeoramaDoor> ListDoor, List<DungeonSceneFunction> ListFunction, string PartName, Matrix World, float WorldTurn,
            List<DungeonMapJump> ListMapJump, int Plot)
        {
            if (ListMapJump.Count == 0)
            {
                return;
            }

            int FirstNewDoor = ListDoor.Count;
            AddDoors(ListDoor, ListFunction, PartName, World, WorldTurn, ListMapJump[0].MapName, Plot);
            for (int D = FirstNewDoor; D < ListDoor.Count; ++D)
            {
                DungeonMapJump LinkMapJump = DungeonMapJump.Find(ListMapJump, ListDoor[D].LinkNumber);
                if (LinkMapJump != null && LinkMapJump.MapName != ListDoor[D].InteriorName)
                {
                    GeoramaDoor OldDoor = ListDoor[D];
                    ListDoor[D] = new GeoramaDoor(LinkMapJump.MapName, OldDoor.Plot, OldDoor.LinkNumber, OldDoor.Position, OldDoor.Turn,
                        OldDoor.CameraPosition, OldDoor.Program, OldDoor.Side, OldDoor.SoundKind, OldDoor.StandPosition, OldDoor.StandTurn);
                }
            }

            foreach (DungeonMapJump ActiveMapJump in ListMapJump)
            {
                if (!ActiveMapJump.HasEntrance || HasLink(ListDoor, FirstNewDoor, ActiveMapJump.LinkNumber))
                {
                    continue;
                }

                Vector3 Position = Vector3.Transform(ActiveMapJump.EntrancePosition, World);
                float Turn = MathHelper.WrapAngle(ActiveMapJump.EntranceRotation.Y + WorldTurn);
                Vector3 Extent = Position + Vector3.Transform(DefaultExtent, Matrix.CreateRotationY(Turn));
                GeoramaDoor EntranceDoor = new GeoramaDoor(ActiveMapJump.MapName, Plot, ActiveMapJump.LinkNumber, Position, Turn, Extent, NoProgram,
                    ActiveMapJump.EntranceSide, NoSound, Position, Turn);
                EntranceDoor.Range = ActiveMapJump.EntranceRange;
                ListDoor.Add(EntranceDoor);
            }
        }

        private static bool HasLink(List<GeoramaDoor> ListDoor, int FirstDoor, int LinkNumber)
        {
            for (int D = FirstDoor; D < ListDoor.Count; ++D)
            {
                if (ListDoor[D].LinkNumber == LinkNumber)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The door into the town's dungeon (MAPJUMP "dungeon"), which runs program 130 as soon as the player stands at it.
        /// </summary>
        public bool IsDungeonWay
        {
            get
            {
                return InteriorName == DungeonMapJump.DungeonName;
            }
        }

        /// <summary>
        /// The doors of a part's records (the part named PartName in its scene.scn), placed by World, which turns them by WorldTurn.
        /// </summary>
        public static void AddDoors(List<GeoramaDoor> ListDoor, List<DungeonSceneFunction> ListFunction, string PartName, Matrix World, float WorldTurn,
            string InteriorName, int Plot)
        {
            foreach (DungeonSceneFunction ActiveDoor in ListFunction)
            {
                if (ActiveDoor.Kind != DungeonSceneFunction.DoorKind || ActiveDoor.PartName != PartName)
                {
                    continue;
                }

                Vector3 Extent = ActiveDoor.Position + Vector3.Transform(DefaultExtent, Matrix.CreateRotationY(ActiveDoor.Rotation.Y));
                int Side = NoSide;
                int SoundKind = NoSound;
                Vector3 StandPosition = ActiveDoor.Position;
                float StandTurn = ActiveDoor.Rotation.Y;
                foreach (DungeonSceneFunction ActiveSide in ListFunction)
                {
                    if (ActiveSide.PartName != PartName || ActiveSide.LinkNumber != ActiveDoor.LinkNumber)
                    {
                        continue;
                    }

                    if (ActiveSide.Kind == DoorExtentKind)
                    {
                        Extent = ActiveSide.Position;
                    }
                    else if (ActiveSide.Kind == DungeonSceneFunction.DoorSideAKind || ActiveSide.Kind == DungeonSceneFunction.DoorSideBKind)
                    {
                        Side = SideB;
                        if (ActiveSide.Kind == DungeonSceneFunction.DoorSideAKind)
                        {
                            Side = SideA;
                        }

                        SoundKind = (int)ActiveSide.Values.X;
                        StandPosition = ActiveSide.Position;
                        StandTurn = ActiveSide.Rotation.Y;
                    }
                }

                ListDoor.Add(new GeoramaDoor(InteriorName, Plot, ActiveDoor.LinkNumber, Vector3.Transform(ActiveDoor.Position, World),
                    MathHelper.WrapAngle(ActiveDoor.Rotation.Y + WorldTurn), Vector3.Transform(Extent, World), (int)ActiveDoor.Values.X, Side, SoundKind,
                    Vector3.Transform(StandPosition, World), MathHelper.WrapAngle(StandTurn + WorldTurn)));
            }
        }

        /// <summary>
        /// The player at Position facing Facing opens it: within 10 of it (DistVector), facing within Range of its way (AngleCmp).
        /// </summary>
        public bool IsReached(Vector3 PlayerPosition, float PlayerFacing, float Range)
        {
            return Vector3.Distance(PlayerPosition, Position) < this.Range && IsAngleWithin(PlayerFacing, Turn, Range);
        }

        /// <summary>
        /// AngleCmp(A, B, Range) == 0: A within Range of B, the difference taken the short way.
        /// </summary>
        public static bool IsAngleWithin(float A, float B, float Range)
        {
            float Difference = A - B;
            if (Difference > MathHelper.Pi)
            {
                Difference -= MathHelper.TwoPi;
            }

            if (Difference < -MathHelper.Pi)
            {
                Difference += MathHelper.TwoPi;
            }

            return Math.Abs(Difference) <= Range;
        }

        /// <summary>
        /// EdDoorOpenSe's sound of a kind, or NoSound.
        /// </summary>
        public static int GetOpenSound(int Kind)
        {
            if (Kind < 0 || Kind >= ArrayOpenSound.Length)
            {
                return NoSound;
            }

            return ArrayOpenSound[Kind];
        }

        public static int GetCloseSound(int Kind)
        {
            if (Kind < 0 || Kind >= ArrayCloseSound.Length)
            {
                return NoSound;
            }

            return ArrayCloseSound[Kind];
        }

        /// <summary>
        /// EdGetDoorMotion(kind, opened): the player's motion at the door, 0 for a kind out of the table.
        /// </summary>
        public static int GetMotion(int Kind, bool IsOpened)
        {
            if (Kind < 0 || Kind >= ArrayOpenedMotion.Length)
            {
                return 0;
            }

            if (IsOpened)
            {
                return ArrayOpenedMotion[Kind];
            }

            return ArrayClosedMotion[Kind];
        }
    }
}
