using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A magic item its user fooled into working though it couldn't use it: the source its spell is cast from until the end of the turn, or for a minute out of a fight.
    public sealed class TrickedItem
    {
        public const string SourceName = "Tricked Item";

        public readonly Item FooledItem;
        public readonly SpellcastingSource Source;
        // What stands for the training its user lacks in casting spells.
        private readonly int ProficiencyBonus;
        private readonly double EndHour;

        public TrickedItem(Item FooledItem, SpellcastingSource Source, int ProficiencyBonus, double EndHour)
        {
            this.FooledItem = FooledItem;
            this.Source = Source;
            this.ProficiencyBonus = ProficiencyBonus;
            this.EndHour = EndHour;
        }

        public bool IsActive(PlayerCharacter User)
        {
            return User.SimHour <= EndHour;
        }

        // OwnModifier: what its user has with its own training, which counts when it is better.
        public int GetModifier(PlayerCharacter User, int OwnModifier)
        {
            return Math.Max(OwnModifier, User.GetAttributeModifier(Source.Attribute) + ProficiencyBonus);
        }
    }
}
