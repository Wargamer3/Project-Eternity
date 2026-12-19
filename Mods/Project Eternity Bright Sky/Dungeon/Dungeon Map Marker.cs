using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event place of a map part (CDungeonEvent), from a PT_MARKER or PT_HIT_MARKER line of its cfg: a frame of the part's collision mesh
    /// that starts a program of the dungeon script. PT_MARKER name, radius, program, hold, fade, switch, memory starts it for anyone who comes
    /// near; PT_HIT_MARKER name, radius, program, character, key, switch, memory starts it when that character's weapon hits near it (key -1 for
    /// any hit), and asks for help when another one presses OK there.
    /// The runtime half is CDungeonEventData's: where the frame stands on the floor, which way it faces, whether a script switched it off
    /// (_SET_EVENT_SW), whether it still waits for an item (hold), and the character that already ran it.
    /// </summary>
    public class DungeonMapMarker
    {
        /// <summary>
        /// The character of a PT_MARKER line: anyone.
        /// </summary>
        public const int AnyCharacter = -1;
        public const int AnyKey = -1;

        /// <summary>
        /// The key of a PT_HIT_MARKER line that waits for the element of Ruby's doors (TEIGIAnalyz turns -2 into BtRubyDoorKey): the hit's
        /// attack number must be that element, which Ruby's shots carry.
        /// </summary>
        public const int RubyElementKey = -2;

        /// <summary>
        /// SearchDataSlotPos2: a marker is reached within its radius plus this much, the heights apart by less than MaximumHeightDifference.
        /// </summary>
        public const float ReachMargin = 10f;
        public const float MaximumHeightDifference = 40f;

        public readonly string FrameName;
        public readonly float Radius;
        public readonly int Program;
        public readonly bool StartsHeld;
        public readonly bool Fades;
        public readonly bool StartsSwitchedOn;
        public readonly int CharacterNumber;
        public readonly int KeyNumber;

        public Vector3 Position;
        public float Direction;
        public bool IsSwitchedOn;
        public bool IsHeld;
        public int DoneCharacter;

        public DungeonMapMarker(string FrameName, float Radius, int Program, bool StartsHeld, bool Fades, bool StartsSwitchedOn, int CharacterNumber, int KeyNumber)
        {
            this.FrameName = FrameName;
            this.Radius = Radius;
            this.Program = Program;
            this.StartsHeld = StartsHeld;
            this.Fades = Fades;
            this.StartsSwitchedOn = StartsSwitchedOn;
            this.CharacterNumber = CharacterNumber;
            this.KeyNumber = KeyNumber;
            Position = Vector3.Zero;
            Direction = 0f;
            IsSwitchedOn = StartsSwitchedOn;
            IsHeld = StartsHeld;
            DoneCharacter = AnyCharacter;
        }

        /// <summary>
        /// The marker placed on a floor (CDungeonEventData::Set): switched and held as its line says, run by no one yet.
        /// </summary>
        public DungeonMapMarker Place(Vector3 NewPosition, float NewDirection)
        {
            DungeonMapMarker PlacedMarker = new DungeonMapMarker(FrameName, Radius, Program, StartsHeld, Fades, StartsSwitchedOn, CharacterNumber, KeyNumber);
            PlacedMarker.Position = NewPosition;
            PlacedMarker.Direction = NewDirection;
            return PlacedMarker;
        }

        public bool IsHitMarker
        {
            get
            {
                return CharacterNumber != AnyCharacter;
            }
        }

        /// <summary>
        /// SearchDataSlotPos2: whether a character at Target stands at the marker, which must be switched on.
        /// </summary>
        public bool IsReachedFrom(Vector3 Target)
        {
            if (!IsSwitchedOn)
            {
                return false;
            }

            if (System.Math.Abs(Target.Y - Position.Y) >= MaximumHeightDifference)
            {
                return false;
            }

            Vector2 Flat = new Vector2(Target.X - Position.X, Target.Z - Position.Z);
            return Flat.Length() <= Radius + ReachMargin;
        }

        /// <summary>
        /// CheckCollisionDataHit: whether a hit of a character's weapon or shot at HitPosition, with its attack number HitKey, sets off this hit
        /// marker. RubyElement is the element Ruby's doors of the map wait for.
        /// </summary>
        public bool IsHitBy(int HitCharacter, int HitKey, Vector3 HitPosition, int RubyElement)
        {
            if (!IsSwitchedOn || !IsHitMarker || HitCharacter != CharacterNumber)
            {
                return false;
            }

            int WaitedKey = KeyNumber;
            if (WaitedKey == RubyElementKey)
            {
                WaitedKey = RubyElement;
            }

            if (WaitedKey != AnyKey && HitKey != WaitedKey)
            {
                return false;
            }

            return Vector3.Distance(HitPosition, Position) <= Radius;
        }
    }
}
