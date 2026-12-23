namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body motion of a combat maneuver: its clips, one for each way the hands are held, and when each of them reaches the target.
    // The contact seconds are the ones the clips are authored with, in Tools/Blender/create_combat_maneuvers.py and create_prone_clips.py.
    public sealed class ManeuverMotion
    {
        public static readonly ManeuverMotion Trip = new ManeuverMotion("Trip", .56f, .56f, .62f, 0f);
        public static readonly ManeuverMotion Shove = new ManeuverMotion("Shove", .5f, .48f, .5f, 0f);
        public static readonly ManeuverMotion Grapple = new ManeuverMotion("Grapple", .46f, .46f, 0f, .82f);
        public static readonly ManeuverMotion Disarm = new ManeuverMotion("Disarm", .44f, .44f, .5f, 0f);
        public static readonly ManeuverMotion Reposition = new ManeuverMotion("Reposition", .46f, .46f, 0f, 0f);
        public static readonly ManeuverMotion Feint = new ManeuverMotion("Feint", .3f, .32f, .34f, 0f);
        public static readonly ManeuverMotion Escape = new ManeuverMotion("Escape", .48f, .46f, .46f, 0f);
        // The creature is on its feet at the contact.
        public static readonly ManeuverMotion StandUp = new ManeuverMotion("Stand Up", 1.7f, 1.7f, 1.7f, 0f);

        // The hand has its grip on the target then: the hold goes on from there. 0 for a maneuver that keeps no hold.
        public readonly float GripSeconds;
        private readonly string ClipPrefix;
        private readonly float UnarmedContactSeconds;
        private readonly float OneHandedContactSeconds;
        private readonly float TwoHandedContactSeconds;

        private ManeuverMotion(string ClipPrefix, float UnarmedContactSeconds, float OneHandedContactSeconds, float TwoHandedContactSeconds, float GripSeconds)
        {
            this.ClipPrefix = ClipPrefix;
            this.UnarmedContactSeconds = UnarmedContactSeconds;
            this.OneHandedContactSeconds = OneHandedContactSeconds;
            this.TwoHandedContactSeconds = TwoHandedContactSeconds;
            this.GripSeconds = GripSeconds;
        }

        // HandsName: Unarmed, One Handed or Two Handed.
        public string GetClipName(string HandsName)
        {
            return ClipPrefix + " " + HandsName;
        }

        public float GetContactSeconds(string HandsName)
        {
            switch (HandsName)
            {
                case "One Handed":
                    return OneHandedContactSeconds;

                case "Two Handed":
                    return TwoHandedContactSeconds;

                default:
                    return UnarmedContactSeconds;
            }
        }
    }
}
