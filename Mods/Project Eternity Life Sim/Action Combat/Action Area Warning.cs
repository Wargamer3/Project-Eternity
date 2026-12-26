using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area of a spell or of a breath that is about to go off in an action fight. It shows on the ground, and a creature that leaves it in time is spared.
    public sealed class ActionAreaWarning
    {
        public readonly PlayerCharacter SpellUser;
        private readonly SpellDamageArea Area;
        // Everyone it does something to, the allies of its user too when it doesn't spare them.
        private readonly List<PlayerCharacter> ListThreatenedCreature;
        // The area stays around its user, as an emanation.
        private readonly bool FollowsUser;
        private readonly double Length;
        private double ElapsedSeconds;

        public ActionAreaWarning(PlayerCharacter SpellUser, SpellDamageArea Area, List<PlayerCharacter> ListThreatenedCreature, bool FollowsUser, double Length)
        {
            this.ListThreatenedCreature = ListThreatenedCreature;
            this.SpellUser = SpellUser;
            this.Area = Area;
            this.FollowsUser = FollowsUser;
            this.Length = Length;
        }

        public void Advance(double Seconds)
        {
            ElapsedSeconds += Seconds;
        }

        public bool HasEnded()
        {
            return ElapsedSeconds >= Length || SpellUser.CurrentHP <= 0;
        }

        // From 0 as it is announced to 1 as it goes off.
        public float GetShare()
        {
            return Convert.ToSingle(Math.Min(1d, ElapsedSeconds / Length));
        }

        public double GetSecondsLeft()
        {
            return Length - ElapsedSeconds;
        }

        // Its user knows what it does.
        public bool Threatens(PlayerCharacter Creature)
        {
            return Creature != SpellUser && ListThreatenedCreature.Contains(Creature);
        }

        // Where it is now.
        public SpellDamageArea GetArea()
        {
            if (!FollowsUser)
            {
                return Area;
            }

            return Area.CreateMoved(CombatFrame.PositionIn(SpellUser, Area.Frame) - Area.Origin);
        }
    }
}
