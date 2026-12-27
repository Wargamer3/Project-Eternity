using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What makes the attacks of a creature's body that have one of its names better, as a fist that hits harder or jaws that hold on.
    public sealed class UnarmedAttackImprovement
    {
        private readonly string[] ArrayAttackName;
        // The damage dice the attacks deal at least. Empty to leave them as they are.
        private readonly string DamageDice;
        private readonly string[] ArrayAddedTraitPath;
        private readonly string[] ArrayLostTraitPath;
        // The range the attacks have instead. 0 to leave it as it is.
        private readonly int RangeFeet;

        // The names and the paths are separated by |.
        public UnarmedAttackImprovement(string AttackNames, string DamageDice, string AddedTraitPaths, string LostTraitPaths, int RangeFeet)
        {
            ArrayAttackName = AttackNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            this.DamageDice = DamageDice;
            ArrayAddedTraitPath = AddedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            ArrayLostTraitPath = LostTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            this.RangeFeet = RangeFeet;
        }

        public bool IsFor(Weapon Attack)
        {
            foreach (string AttackName in ArrayAttackName)
            {
                if (string.Equals(Attack.Name, AttackName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void Improve(Weapon Attack)
        {
            if (DamageDice.Length > 0 && PracticeMath.ParseDamage(DamageDice).GetAverage() > PracticeMath.ParseDamage(Attack.Damage).GetAverage())
            {
                Attack.Damage = DamageDice;
            }

            foreach (string LostTraitPath in ArrayLostTraitPath)
            {
                Attack.RemoveTrait(LostTraitPath);
            }

            foreach (string AddedTraitPath in ArrayAddedTraitPath)
            {
                Attack.AddTrait(AddedTraitPath);
            }

            if (RangeFeet > 0)
            {
                Attack.SetRange(RangeFeet);
            }
        }
    }
}
