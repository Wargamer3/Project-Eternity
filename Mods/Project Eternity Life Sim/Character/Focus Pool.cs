using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class FocusPool
    {
        private bool Refocusing;
        private Vector3 RefocusPosition;
        private MapInfo RefocusMap;
        private double RefocusEndHour;
        public int Points { get; private set; }
        public int Capacity { get; private set; }
        // True once a point was spent on something other than an amp since the last Refocus, such as a focus spell.
        public bool SpentOutsideAmps { get; private set; }
        public bool FullRefocusRecovery;
        // The Focus Points class features add to the pool, as the 2 a psychic starts with. Set again with the other passive bonuses.
        public int GrantedPoints;
        // The points a Refocus gives back when only amps spent points since the last one, as 2 for a psychic. 0 for the usual single point.
        public int AmpRefocusPoints;

        // Each focus spell the character knows adds a Focus Point to the pool, and so do the points its class features grant, up to 3.
        internal void UpdateCapacity(int FocusSpellCount)
        {
            int Maximum = Math.Min(3, FocusSpellCount + GrantedPoints);
            Points = Math.Max(0, Points + Maximum - Capacity);
            Capacity = Maximum;
        }

        public void SpendPoint()
        {
            Points--;
            SpentOutsideAmps = true;
        }

        // A point spent to amp a psi cantrip.
        public void SpendAmpPoint()
        {
            Points--;
        }

        internal void RestorePoints(int Points, bool SpentOutsideAmps)
        {
            this.Points = Math.Clamp(Points, 0, Capacity);
            this.SpentOutsideAmps = SpentOutsideAmps;
        }

        public bool CanBeginRefocus(PlayerCharacter Character)
        {
            return !Refocusing && Points < Capacity && Character.Combat.CombatEncounter == null && Character.CurrentHP > 0 && !Character.Life.Away.Busy;
        }

        public bool BeginRefocus(PlayerCharacter Character, int Minutes)
        {
            if (!CanBeginRefocus(Character))
            {
                return false;
            }

            Refocusing = true;
            RefocusPosition = Character.Position;
            RefocusMap = Character.SharedMapContex.CurrentMapInfo;
            RefocusEndHour = Character.SimHour + Minutes / 60d;
            Character.Logs.AddLog("Refocusing for " + Minutes + " minutes.");
            return true;
        }

        internal void UpdateRefocus(PlayerCharacter Character)
        {
            if (!Refocusing)
            {
                return;
            }
            if (Character.Combat.CombatEncounter != null || Character.CurrentHP <= 0 || Character.Life.Away.Busy
                || Character.SharedMapContex.CurrentMapInfo != RefocusMap || Vector3.DistanceSquared(RefocusPosition, Character.Position) > 1f)
            {
                InterruptRefocus(Character);
                return;
            }
            if (Character.SimHour >= RefocusEndHour)
            {
                Refocusing = false;
                if (Points < Capacity)
                {
                    int Recovered = 1;
                    if (FullRefocusRecovery)
                    {
                        Recovered = Capacity - Points;
                    }
                    else if (!SpentOutsideAmps && AmpRefocusPoints > 1)
                    {
                        Recovered = Math.Min(AmpRefocusPoints, Capacity - Points);
                    }
                    Points += Recovered;
                    if (Recovered == 1)
                    {
                        Character.Logs.AddLog("Regained 1 Focus Point.");
                    }
                    else
                    {
                        Character.Logs.AddLog("Regained " + Recovered + " Focus Points.");
                    }
                }

                SpentOutsideAmps = false;
            }
        }

        internal void InterruptRefocus(PlayerCharacter Character)
        {
            if (Refocusing)
            {
                Refocusing = false;
                Character.Logs.AddLog("Refocus interrupted.");
            }
        }
    }
}
