using System;
using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerritoryReplacementTarget : SorcererStreetTerritoryCardTarget
    {
        public static string Name = "Sorcerer Street TerritoryReplacement Target";
        public SorcererStreetTerritoryReplacementTarget()
            : this(null)
        {
        }

        public SorcererStreetTerritoryReplacementTarget(SorcererStreetBattleParams Params)
            : base(Name, Params, "Choose a replacement creature")
        {
        }


        public override IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player Target)
        {
            foreach (Card CardInHand in Target.ListCardInHand)
            {
                if (CardInHand is CreatureCard)
                {
                    return Target.ListSummonedCreature;
                }
            }

            return Array.Empty<TerrainSorcererStreet>();
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Target == SpellContext.SpellUser && SpellContext.HandSpell != null && SpellContext.Target.ListCardInHand.Count < SpellContext.HandSpell.DiscardCost + 2)
            {
                return false;
            }
            return base.CanTargetPlayer(Spell);
        }

        public override IEnumerable<Card> EligibleTerrainCards(SpellActivationContext SpellTargets)
        {
            Player TargetPlayer = SpellTargets.Target;
            if (SpellTargets.Terrain.PlayerOwner != TargetPlayer)
            {
                yield break;
            }

            foreach (Card CardInHand in TargetPlayer.ListCardInHand)
            {
                if (CardInHand is CreatureCard)
                {
                    yield return CardInHand;
                }
            }
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetTerritoryReplacementTarget NewTarget = new SorcererStreetTerritoryReplacementTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }
    }
}
