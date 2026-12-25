using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class FocusPool
    {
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

        // Points an action spends, when negative, or gives back.
        public void ChangePoints(int Change)
        {
            Points = Math.Clamp(Points + Change, 0, Capacity);
            SpentOutsideAmps = SpentOutsideAmps || Change < 0;
        }

        // Points the character regains without a Refocus.
        public void RegainPoints(int RegainedPoints)
        {
            Points = Math.Min(Capacity, Points + RegainedPoints);
        }

        public bool HasPointToRecover()
        {
            return Points < Capacity;
        }

        public void RecoverPoints(int RecoveredPoints)
        {
            Points = Math.Min(Capacity, Points + RecoveredPoints);
        }

        // The character spent the time of a Refocus. Returns the points it regains.
        public int Refocus()
        {
            int Recovered = 0;
            if (HasPointToRecover())
            {
                Recovered = 1;
                if (FullRefocusRecovery)
                {
                    Recovered = Capacity - Points;
                }
                else if (!SpentOutsideAmps && AmpRefocusPoints > 1)
                {
                    Recovered = Math.Min(AmpRefocusPoints, Capacity - Points);
                }
            }

            Points += Recovered;
            SpentOutsideAmps = false;
            return Recovered;
        }
    }
}
