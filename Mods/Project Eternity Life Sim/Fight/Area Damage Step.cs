using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class AreaSaveImpact
    {
        internal readonly PlayerCharacter SpellUser;
        internal readonly PlayerCharacter Target;
        internal readonly StrikeRoll Roll;
        internal readonly SavingThrowResult Save;
        internal readonly Dictionary<string, int> DicDamageByType;
        internal readonly int Damage;
        internal readonly bool Nonlethal;

        internal AreaSaveImpact(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, SavingThrowResult Save, Dictionary<string, int> DicDamageByType,
            int Damage, bool Nonlethal)
        {
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.Roll = Roll;
            this.Save = Save;
            this.DicDamageByType = DicDamageByType;
            this.Damage = Damage;
            this.Nonlethal = Nonlethal;
        }
    }

    // The Step a reaction of a creature offers it before it takes the damage of an area. The effects of the reaction skill fill it.
    public sealed class AreaDamageStepChoice
    {
        public readonly BaseAutomaticSkill ReactionSkill;
        public readonly string ReactionName;
        // Written by an effect of the reaction. The reaction offers nothing while it is null.
        public EncounterStep Step;
        // Resistance to the damage once the creature has stepped: still in the area, and out of it.
        public int ResistanceInsideArea;
        public int ResistanceOutsideArea;
        internal readonly AreaSaveImpact Impact;
        internal readonly SpellDamageArea DamageArea;
        internal bool Stepping;

        internal AreaDamageStepChoice(BaseAutomaticSkill ReactionSkill, AreaSaveImpact Impact, SpellDamageArea DamageArea)
        {
            this.ReactionSkill = ReactionSkill;
            ReactionName = ReactionSkill.Description;
            this.Impact = Impact;
            this.DamageArea = DamageArea;
        }

        public int GetResistance(bool LeftArea)
        {
            if (LeftArea)
            {
                return ResistanceOutsideArea;
            }

            return ResistanceInsideArea;
        }
    }
}
