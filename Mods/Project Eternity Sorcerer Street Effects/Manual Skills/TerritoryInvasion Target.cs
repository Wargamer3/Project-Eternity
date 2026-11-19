using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerritoryInvasionTarget : SorcererStreetTerritoryCardTarget
    {
        public static string Name = "Sorcerer Street TerritoryInvasion Target";
        public SorcererStreetTerritoryInvasionTarget()
            : this(null)
        {
        }

        public SorcererStreetTerritoryInvasionTarget(SorcererStreetBattleParams Params)
            : base(Name, Params, "Choose an invading creature")
        {
        }


        public override IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player Target)
        {
            bool HasInvadingCreature = false;
            foreach (Card InvadingCreature in GetInvadingCreatures(Target))
            {
                HasInvadingCreature = true;
                break;
            }
            if (!HasInvadingCreature)
            {
                yield break;
            }

            foreach (TerrainSorcererStreet EnemyTerritory in Params.Map.ListSummonedCreature)
            {
                if (EnemyTerritory.DefendingCreature != null && EnemyTerritory.PlayerOwner.TeamIndex != Target.TeamIndex)
                {
                    yield return EnemyTerritory;
                }
            }
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Target != SpellContext.SpellUser || SpellContext.HandSpell != null && SpellContext.SpellUser.ListCardInHand.Count < SpellContext.HandSpell.DiscardCost + 2)
            {
                return false;
            }
            return base.CanTargetPlayer(Spell);
        }

        public override IEnumerable<Card> EligibleTerrainCards(SpellActivationContext SpellTargets)
        {
            return GetInvadingCreatures(SpellTargets.SpellUser);
        }

        private IEnumerable<Card> GetInvadingCreatures(Player Invader)
        {
            foreach (Card CardInHand in Invader.ListCardInHand)
            {
                if (CardInHand is CreatureCard Creature && Creature.DiscardCardRequired == 0 && !HasTerritoryCost(Creature))
                {
                    yield return Creature;
                }
            }
        }

        private static bool HasTerritoryCost(CreatureCard Creature)
        {
            foreach (int TerritoryCount in Creature.DicTerrainRequiement.Values)
            {
                if (TerritoryCount != 0)
                {
                    return true;
                }
            }

            return false;
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetTerritoryInvasionTarget NewTarget = new SorcererStreetTerritoryInvasionTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }
    }
}
