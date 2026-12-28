using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons released in a fight to fight on their own, until each one falls or the fight ends.
    public sealed class EncounterFreedWeapons
    {
        private const int RoundsPerMinute = 10;
        private const double MinutesPerHour = 60d;

        private readonly OverworldEncounter Encounter;
        private readonly List<FreedWeapon> ListFreedWeapon;
        // The round from which a weapon that fell in this fight can be released again. Out of this fight, its wait runs by the hour (Weapon.FreedWaitEndHour).
        private readonly Dictionary<Weapon, int> DicWaitEndRoundByWeapon;

        public EncounterFreedWeapons(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            ListFreedWeapon = new List<FreedWeapon>();
            DicWaitEndRoundByWeapon = new Dictionary<Weapon, int>();
        }

        // True once the wait of a weapon that fell is over.
        public bool CanFree(PlayerCharacter Wielder, Weapon HeldWeapon)
        {
            int WaitEndRound;
            if (DicWaitEndRoundByWeapon.TryGetValue(HeldWeapon, out WaitEndRound))
            {
                return Encounter.Fight.Round >= WaitEndRound;
            }

            return Wielder.SimHour >= HeldWeapon.FreedWaitEndHour;
        }

        // The weapon leaves the hand of its wielder and hovers there until the turn of the wielder ends.
        public void Free(PlayerCharacter Wielder, Weapon HeldWeapon, FreedWeaponRules Rules)
        {
            FreedWeapon ReleasedWeapon = new FreedWeapon(HeldWeapon, Wielder, Rules);
            Wielder.Combat.RemoveHeldWeapon(HeldWeapon);
            Wielder.Animation.PrepareWeaponClips();
            // No second hand adds to its blows anymore.
            if (HeldWeapon.CanChangeGrip())
            {
                HeldWeapon.HandType = Weapon.HandTypes.OneHand;
            }

            ListFreedWeapon.Add(ReleasedWeapon);
            ReleasedWeapon.Frame.ListFreedWeapon.Add(ReleasedWeapon);
        }

        // The weapons in the air the character released.
        public List<FreedWeapon> GetWeaponsOf(PlayerCharacter Wielder)
        {
            List<FreedWeapon> ListWeapon = new List<FreedWeapon>();
            foreach (FreedWeapon ActiveWeapon in ListFreedWeapon)
            {
                if (ActiveWeapon.Wielder == Wielder)
                {
                    ListWeapon.Add(ActiveWeapon);
                }
            }

            return ListWeapon;
        }

        public void Update(double Seconds)
        {
            foreach (FreedWeapon ActiveWeapon in new List<FreedWeapon>(ListFreedWeapon))
            {
                ActiveWeapon.Motion.Advance(Convert.ToSingle(Seconds));
                ActiveWeapon.IsFalling |= HasLostWielder(ActiveWeapon);
                if (ActiveWeapon.IsFalling && ActiveWeapon.Motion.IsHovering())
                {
                    Fall(ActiveWeapon);
                }
            }
        }

        // True while one of them flies or swings.
        public bool IsShowingMotion()
        {
            foreach (FreedWeapon ActiveWeapon in ListFreedWeapon)
            {
                if (!ActiveWeapon.Motion.IsHovering())
                {
                    return true;
                }
            }

            return false;
        }

        // A dying wielder still has turns, at the end of which its weapon fights.
        private bool HasLostWielder(FreedWeapon ActiveWeapon)
        {
            PlayerCharacter Wielder = ActiveWeapon.Wielder;
            return Wielder.Combat.Dead || (Wielder.CurrentHP <= 0 && Wielder.Combat.DyingValue <= 0) || !Encounter.Fight.Bodies.Contains(Wielder);
        }

        private void Fall(FreedWeapon FallingWeapon)
        {
            Land(FallingWeapon);
            int WaitMinutes = FallingWeapon.Rules.WaitMinutes;
            DicWaitEndRoundByWeapon[FallingWeapon.Weapon] = Encounter.Fight.Round + WaitMinutes * RoundsPerMinute;
            FallingWeapon.Weapon.FreedWaitEndHour = FallingWeapon.Wielder.SimHour + WaitMinutes / MinutesPerHour;
            FallingWeapon.Frame.AddDroppedWeapon(FallingWeapon.Weapon, FallingWeapon.Position, FallingWeapon.Wielder);
        }

        // Their wielders go on in this fight, and so do they.
        public void TakeOver(EncounterFreedWeapons MetWeapons)
        {
            ListFreedWeapon.AddRange(MetWeapons.ListFreedWeapon);
            MetWeapons.ListFreedWeapon.Clear();
            foreach (KeyValuePair<Weapon, int> WaitEntry in MetWeapons.DicWaitEndRoundByWeapon)
            {
                DicWaitEndRoundByWeapon[WaitEntry.Key] = WaitEntry.Value;
            }
        }

        // The fight is over: each weapon comes back to the hand of its wielder, or lies at its feet when it can't take it.
        public void ReturnAll()
        {
            foreach (FreedWeapon ActiveWeapon in new List<FreedWeapon>(ListFreedWeapon))
            {
                if (ActiveWeapon.IsFalling)
                {
                    Fall(ActiveWeapon);
                    continue;
                }

                Land(ActiveWeapon);
                PlayerCharacter Wielder = ActiveWeapon.Wielder;
                MapInfo Area = CombatFrame.FrameOf(Wielder);
                Area.AddDroppedWeapon(ActiveWeapon.Weapon, Wielder.Position, Wielder);
                if (Wielder.CurrentHP > 0 && Area.PickUpDroppedWeapon(Wielder, Area.GetDroppedWeapon(ActiveWeapon.Weapon)))
                {
                    Wielder.Animation.PrepareWeaponClips();
                }
            }
        }

        // It isn't in the air anymore.
        private void Land(FreedWeapon LandingWeapon)
        {
            ListFreedWeapon.Remove(LandingWeapon);
            LandingWeapon.Frame.ListFreedWeapon.Remove(LandingWeapon);
        }
    }
}
