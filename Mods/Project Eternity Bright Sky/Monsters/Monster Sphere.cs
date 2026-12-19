using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sphere a monster's script puts on a frame of its model: where the monster can be hit (_SET_BODY_COL), where it hurts (_SET_DMG_COL)
    /// or what it pushes against (_SET_MOV_COL). Body and damage spheres can be limited to key frames of the motion playing.
    /// </summary>
    public class MonsterSphere
    {
        public const int FullDamageRate = 100;

        public readonly string FrameName;
        public readonly float Radius;
        public readonly float StartFrame;
        public readonly float EndFrame;

        /// <summary>
        /// Percentage of damage a character deals through a body sphere, by character number (PlayerCharacter.Number), for the characters a
        /// script set: _SET_BODY_COL leaves every one at 100 and _SET_BODY_COL_PARA changes them.
        /// </summary>
        private readonly Dictionary<int, int> DicDamageRateByCharacter;

        public int Damage;
        public int Flags;

        /// <summary>
        /// How a damage sphere hurts the player: 3 knocks them down, any other value makes them flinch.
        /// </summary>
        public int Kind;

        /// <summary>
        /// For a sphere that knocks down, the direction of the push in degrees from the monster's facing, or 0 to push away from the monster.
        /// </summary>
        public float PushAngle;

        public MonsterSphere(string FrameName, float Radius, float StartFrame, float EndFrame)
        {
            this.FrameName = FrameName;
            this.Radius = Radius;
            this.StartFrame = StartFrame;
            this.EndFrame = EndFrame;
            DicDamageRateByCharacter = new Dictionary<int, int>();

            Damage = 0;
            Flags = 0;
            Kind = 0;
            PushAngle = 0f;
        }

        /// <summary>
        /// The percentage of damage the character of this number deals through the sphere.
        /// </summary>
        public int GetDamageRate(int Character)
        {
            int Rate;
            if (DicDamageRateByCharacter.TryGetValue(Character, out Rate))
            {
                return Rate;
            }

            return FullDamageRate;
        }

        public void SetDamageRate(int Character, int Rate)
        {
            DicDamageRateByCharacter[Character] = Rate;
        }

        /// <summary>
        /// CheckDmg's test for a body sphere: one without a start frame is always live, otherwise it is live after StartFrame and up to EndFrame.
        /// </summary>
        public bool IsBodyLive(float MotionFrame)
        {
            return StartFrame == 0f || (StartFrame < MotionFrame && MotionFrame <= EndFrame);
        }

        /// <summary>
        /// CheckDmg's test for a damage sphere: live after StartFrame and before EndFrame.
        /// </summary>
        public bool IsDamageLive(float MotionFrame)
        {
            return StartFrame < MotionFrame && MotionFrame < EndFrame;
        }
    }
}
