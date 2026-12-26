using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a patient makes of some treatments, as a body that answers well to first aid: more Hit Points from them, and a shorter immunity to those of one healer.
    public sealed class TreatmentAid
    {
        // The actions it counts for under Life Sim/Spells, separated by |.
        private readonly string ActionPaths;
        private readonly int HitPoints;
        private readonly int HitPointsPerLevel;
        // How long the immunity to those of one healer lasts at most. 0 for the usual time.
        public readonly int ImmunityHours;

        public TreatmentAid(string ActionPaths, int HitPoints, int HitPointsPerLevel, int ImmunityHours)
        {
            this.ActionPaths = ActionPaths;
            this.HitPoints = HitPoints;
            this.HitPointsPerLevel = HitPointsPerLevel;
            this.ImmunityHours = ImmunityHours;
        }

        public bool IsFor(string ActionPath)
        {
            return Array.IndexOf(ActionPaths.Split('|', StringSplitOptions.TrimEntries), ActionPath) >= 0;
        }

        public int GetHitPoints(int Level)
        {
            return HitPoints + HitPointsPerLevel * Level;
        }
    }
}
