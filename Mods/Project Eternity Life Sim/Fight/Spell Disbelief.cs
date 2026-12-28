using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a creature sees through an illusion that lasts, and those that did (IllusionExamination).
    public sealed class SpellDisbelief
    {
        public enum Checks : byte { Perception, Will }

        public readonly Checks Check;
        // The spell still acts on those who see through it: only what they see changes.
        public readonly bool KeepsActing;
        // A creature that succeeded at its save against the spell sees through it as soon as it examines it.
        private readonly bool AlwaysAfterSuccess;
        // One that critically failed that save needs a critical success, or rolls with a penalty.
        private readonly bool NeedsCriticalSuccess;
        private readonly int CriticalFailurePenalty;
        private readonly List<PlayerCharacter> ListDisbeliever;
        // The results of the saves against the spell itself.
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicFirstDegreeByCreature;
        // What the images of the spell hurt each creature for.
        private readonly Dictionary<PlayerCharacter, int> DicDamageByCreature;

        public SpellDisbelief(Checks Check, bool KeepsActing, bool AlwaysAfterSuccess, bool NeedsCriticalSuccess, int CriticalFailurePenalty)
        {
            this.Check = Check;
            this.KeepsActing = KeepsActing;
            this.AlwaysAfterSuccess = AlwaysAfterSuccess;
            this.NeedsCriticalSuccess = NeedsCriticalSuccess;
            this.CriticalFailurePenalty = CriticalFailurePenalty;
            ListDisbeliever = new List<PlayerCharacter>();
            DicFirstDegreeByCreature = new Dictionary<PlayerCharacter, StrikeDegree>();
            DicDamageByCreature = new Dictionary<PlayerCharacter, int>();
        }

        public void NoteFirstDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            DicFirstDegreeByCreature[Creature] = Degree;
        }

        public void NoteDisbeliever(PlayerCharacter Creature)
        {
            if (!ListDisbeliever.Contains(Creature))
            {
                ListDisbeliever.Add(Creature);
            }
        }

        public bool IsSeenThroughBy(PlayerCharacter Creature)
        {
            return ListDisbeliever.Contains(Creature);
        }

        public void NoteHurt(PlayerCharacter Creature, int Damage)
        {
            int EarlierDamage;
            DicDamageByCreature.TryGetValue(Creature, out EarlierDamage);
            DicDamageByCreature[Creature] = EarlierDamage + Damage;
        }

        // The damage the images dealt the creature, counted only once.
        public int TakeHurt(PlayerCharacter Creature)
        {
            int Damage;
            DicDamageByCreature.TryGetValue(Creature, out Damage);
            DicDamageByCreature.Remove(Creature);
            return Damage;
        }

        public bool NeedsNoCheck(PlayerCharacter Creature)
        {
            StrikeDegree FirstDegree;
            return AlwaysAfterSuccess && DicFirstDegreeByCreature.TryGetValue(Creature, out FirstDegree) && FirstDegree == StrikeDegree.Success;
        }

        private bool HasCriticallyFailed(PlayerCharacter Creature)
        {
            StrikeDegree FirstDegree;
            return DicFirstDegreeByCreature.TryGetValue(Creature, out FirstDegree) && FirstDegree == StrikeDegree.CriticalFailure;
        }

        public int GetPenalty(PlayerCharacter Creature)
        {
            if (HasCriticallyFailed(Creature))
            {
                return CriticalFailurePenalty;
            }

            return 0;
        }

        public bool IsEnough(PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                return true;
            }

            return Degree == StrikeDegree.Success && !(NeedsCriticalSuccess && HasCriticallyFailed(Creature));
        }
    }
}
