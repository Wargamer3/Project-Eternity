using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>The reaction a character uses against an attack that targets it. The effects of the skill of the reaction fill it.</summary>
    public sealed class TargetedAttackReaction
    {
        public readonly string Name;
        public int CircumstanceArmor;
        // What the reaction adds once the attack is made. The game activates these skills when the attack missed.
        public readonly List<BaseAutomaticSkill> ListActiveSkill;

        public TargetedAttackReaction(string Name)
        {
            this.Name = Name;
            ListActiveSkill = new List<BaseAutomaticSkill>();
        }
    }
}
