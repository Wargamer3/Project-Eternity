using System;
using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SingleTargetSpellCast : MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        private readonly ManualSkill Spell;
        private readonly int TargetPlayerIndex;
        private readonly TerrainSorcererStreet TargetTerritory;

        public SingleTargetSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast TerritoryAbility, ManualSkill Spell,
            IReadOnlyList<Card> ListDiscardedCard = null)
            : base(Map, SpellUser, HandSpell, TerritoryAbility, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
            TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellUser);
        }

        public SingleTargetSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast TerritoryAbility, ManualSkill Spell, int TargetPlayerIndex,
            IReadOnlyList<Card> ListDiscardedCard = null)
            : base(Map, SpellUser, HandSpell, TerritoryAbility, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
            this.TargetPlayerIndex = TargetPlayerIndex;
            Player TargetPlayer = Map.ListPlayer[TargetPlayerIndex];
            SpellTargets = new SpellActivationContext(SpellTargets, TargetPlayer, null, SpellTargets.Location);
        }

        public SingleTargetSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast TerritoryAbility, ManualSkill Spell, TerrainSorcererStreet TargetTerritory,
            int TargetPlayerIndex, SpellActivationContext SpellTargets = null, IReadOnlyList<Card> ListDiscardedCard = null)
            : base(Map, SpellUser, HandSpell, TerritoryAbility, ListDiscardedCard)
        {
            this.Map = Map;
            this.Spell = Spell;
#if !WINDOWS_UAP
            ArgumentNullException.ThrowIfNull(TargetTerritory);
#endif
            this.TargetTerritory = TargetTerritory;
            this.TargetPlayerIndex = TargetPlayerIndex;
            if (SpellTargets == null)
            {
                SpellTargets = new SpellActivationContext(this.SpellTargets, Map.ListPlayer[TargetPlayerIndex], null, this.SpellTargets.Location, TargetTerritory);
            }
            this.SpellTargets = SpellTargets;
        }

        protected override bool CanApplySpell()
        {
            if (!Map.SorcererStreetParams.CanActivateSpellOnTarget(Spell, Spell.Target, SpellTargets))
            {
                return false;
            }
            return TargetTerritory != null || Map.MeetsSpellRequirements(Spell, SpellTargets);
        }

        protected override void ExecuteSpell()
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            if (TargetTerritory != null)
            {
                EnchantHelper.ActivateOnTerrain(Map, Context, Spell, TargetTerritory, TargetPlayerIndex, SpellTargets);
            }
            else
            {
                EnchantHelper.ActivateOnPlayer(Map, Context, Spell, TargetPlayerIndex, null, SpellTargets);
            }
        }
    }
}
