using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of what a spell makes, when it is more than a likeness that the first blow dispels: its defenses, and the actions it has.
    public sealed class SpellImageBody
    {
        // 0 for the DC of the spell, or the Armor Class of its user for its own likeness.
        public int ArmorClass;
        public int HitPoints;
        public int HitPointsPerHeighten;
        // What it adds to its saves. FailsSaves: it adds nothing that could make one succeed.
        public int SaveModifier;
        public bool FailsSaves;
        public string Immunities;
        public string WeaknessTypes;
        public int Weakness;
        // The paths of the traits that give it its actions, separated by |.
        public string AbilityPaths;
        // The action the computer weighs it by. Empty for none.
        public string AIActionPath;
        // The condition it is always in, as one that closes to it what it can't do. Empty for none.
        public string ConditionName;
        // How many of them there are, and how many more for each heightening step.
        public int Count;
        public int CountPerHeighten;
        // They stand underfoot: they don't stop anyone, and their spaces are difficult terrain for the others than the user of the spell.
        public bool IsUnderfoot;

        private const int HopelessModifier = -30;

        public SpellImageBody()
        {
            Immunities = string.Empty;
            WeaknessTypes = string.Empty;
            AbilityPaths = string.Empty;
            AIActionPath = string.Empty;
            ConditionName = string.Empty;
            Count = 1;
        }

        public void Shape(BestiaryEntry Entry, int HeightenSteps)
        {
            if (ArmorClass > 0)
            {
                Entry.ArmorClass = ArmorClass;
            }

            Entry.HitPoints = Math.Max(1, HitPoints + HitPointsPerHeighten * HeightenSteps);
            int Modifier = SaveModifier;
            if (FailsSaves)
            {
                Modifier = HopelessModifier;
            }

            Entry.Fortitude = Modifier;
            Entry.Reflex = Modifier;
            Entry.Will = Modifier;
            Entry.Immunities = Immunities;
            foreach (string WeaknessType in WeaknessTypes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                BestiaryWeakness BodyWeakness = new BestiaryWeakness();
                BodyWeakness.Type = WeaknessType;
                BodyWeakness.Amount = Weakness;
                Entry.ListWeakness.Add(BodyWeakness);
            }

            Entry.Abilities = AbilityPaths;
        }

        public void GiveCondition(PlayerCharacter Image)
        {
            if (ConditionName.Length == 0)
            {
                return;
            }

            RollCondition BodyCondition = new RollCondition();
            BodyCondition.Name = ConditionName;
            BodyCondition.Value = 1;
            BodyCondition.When = "Always";
            BattleCondition.Ensure(BodyCondition);
            Image.Combat.TakeCondition(BodyCondition, Image);
        }

        public int GetCount(int HeightenSteps)
        {
            return Math.Max(1, Count + CountPerHeighten * HeightenSteps);
        }
    }
}
