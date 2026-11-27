using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell that has no target and applies its effects on the spell user.</summary>
    public sealed class NoTargetSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly ManualSkill Spell;

        public NoTargetSpellCast(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext SpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, SpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            SpellActivationContext SpellUserContext = new SpellActivationContext(TargetSpellContext);
            SpellUserContext.Target = TargetSpellContext.SpellUser;

            return MapSpellCast.MeetsSpellRequirements(Map, Spell, SpellUserContext);
        }

        protected override void ExecuteSpell()
        {
            EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(TargetSpellContext.SpellUser), null, TargetSpellContext);
        }
    }
}
