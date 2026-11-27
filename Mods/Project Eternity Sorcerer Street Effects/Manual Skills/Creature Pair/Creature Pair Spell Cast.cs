using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for a spell cast on two creatures. Its effects are applied on the target player when the first creature is the spell user's,
    /// otherwise on the first creature's territory.</summary>
    public sealed class CreaturePairSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;

        public CreaturePairSpellCast(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext, ListDiscardedCard)
        {
            this.Map = Map;
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
        }

        protected override bool CanApplySpell()
        {
            return CreaturePairTarget.CanCastOnCreaturePair(Spell, TargetSpellContext);
        }

        protected override void ExecuteSpell()
        {
            if (CreaturePairTarget.FirstCreatureOwner == SorcererStreetCreaturePairTarget.FirstCreatureOwners.SpellUser)
            {
                EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(TargetSpellContext.Target), null, TargetSpellContext);
            }
            else
            {
                TerrainSorcererStreet FirstTerritory = TargetSpellContext.Terrain;
                EnchantHelper.ActivateOnTerrain(Map, Map.GlobalSorcererStreetBattleContext, Spell, FirstTerritory, Map.ListPlayer.IndexOf(FirstTerritory.PlayerOwner), TargetSpellContext);
            }
        }
    }
}
