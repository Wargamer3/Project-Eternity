using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell that sends a creature from the spell user's hand to invade an enemy territory: the spell user picks the territory, then the creature.</summary>
    public sealed class SorcererStreetTerritoryInvasionTarget : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street TerritoryInvasion Target";

        public SorcererStreetTerritoryInvasionTarget()
            : this(null)
        {
        }

        public SorcererStreetTerritoryInvasionTarget(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetTerritoryInvasionTarget(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return;
            }

            List<TerrainSorcererStreet> ListTargetTerritory = GetTargetTerritories(Spell, SpellContext);
            if (ListTargetTerritory.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionTerritoryChoice(Map, this, Spell, SpellContext, ListTargetTerritory));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            List<Card> ListInvadingCreature = GetInvadingCreatures(SpellContext.SpellUser);
            foreach (TerrainSorcererStreet TargetTerritory in GetTargetTerritories(Spell, SpellContext))
            {
                foreach (Card InvadingCreature in ListInvadingCreature)
                {
                    SpellActivationContext InvasionSpellContext = new SpellActivationContext(SpellContext);
                    InvasionSpellContext.Target = SpellContext.SpellUser;
                    InvasionSpellContext.SelectedCard = InvadingCreature;
                    InvasionSpellContext.Terrain = TargetTerritory;
                    Preview.ListTargetSpellContext.Add(InvasionSpellContext);
                }
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        // The creatures in the invading player's hand that can be sent: those that ask for no discard and no owned territory.
        public List<Card> GetInvadingCreatures(Player InvadingPlayer)
        {
            List<Card> ListInvadingCreature = new List<Card>();
            foreach (Card CardInHand in InvadingPlayer.ListCardInHand)
            {
                CreatureCard CreatureInHand = CardInHand as CreatureCard;
                if (CreatureInHand == null || CreatureInHand.DiscardCardRequired != 0)
                {
                    continue;
                }

                bool AsksForOwnedTerritory = false;
                foreach (int RequiredTerritoryCount in CreatureInHand.DicTerrainRequiement.Values)
                {
                    if (RequiredTerritoryCount != 0)
                    {
                        AsksForOwnedTerritory = true;
                    }
                }

                if (!AsksForOwnedTerritory)
                {
                    ListInvadingCreature.Add(CreatureInHand);
                }
            }

            return ListInvadingCreature;
        }

        // Every enemy territory the spell user can invade.
        public List<TerrainSorcererStreet> GetTargetTerritories(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet SummonedTerritory in Params.Map.ListSummonedCreature)
            {
                SpellActivationContext TerritorySpellContext = new SpellActivationContext(SpellContext);
                TerritorySpellContext.Target = SpellContext.SpellUser;
                TerritorySpellContext.Terrain = SummonedTerritory;
                if (CanInvadeTerritory(Spell, TerritorySpellContext))
                {
                    ListTargetTerritory.Add(SummonedTerritory);
                }
            }

            return ListTargetTerritory;
        }

        // Whether the spell user can invade the territory TargetSpellContext aims at.
        public bool CanInvadeTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;

            // The hand must hold the spell, its discards and one creature to send.
            if (TargetSpellContext.HandSpell != null && SpellUser.ListCardInHand.Count < TargetSpellContext.HandSpell.DiscardCost + 2)
            {
                return false;
            }

            if (GetInvadingCreatures(SpellUser).Count == 0)
            {
                return false;
            }

            if (TargetTerritory.DefendingCreature == null || TargetTerritory.PlayerOwner.TeamIndex == SpellUser.TeamIndex)
            {
                return false;
            }

            // The spell's requirements are asked about the territory's owner.
            SpellActivationContext TerritoryOwnerSpellContext = new SpellActivationContext(TargetSpellContext);
            TerritoryOwnerSpellContext.Target = TargetTerritory.PlayerOwner;
            TerritoryOwnerSpellContext.Terrain = TargetTerritory;
            TerritoryOwnerSpellContext.SelectedCard = null;
            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.MeetsSpellRequirements(Map, Spell, TerritoryOwnerSpellContext);
        }

        // The player confirmed the invasion: the discards are chosen first when the spell costs any. The creature sent cannot be discarded.
        public void PayDiscardsAndCastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, TargetSpellContext.HandSpell);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
                return;
            }

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, ListDiscardedCard, TargetSpellContext.SelectedCard);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            TerritoryInvasionSpellCast SpellCast = new TerritoryInvasionSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanInvadeTerritory(Spell, TargetSpellContext) || !GetInvadingCreatures(TargetSpellContext.SpellUser).Contains(TargetSpellContext.SelectedCard))
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                SpellCast.MakeEffectChoices(Spell);

                SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings().ResolveAssets();
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Terrain, AnimationSettings, SpellCast)));
                return;
            }

            SpellCast.MakeEffectChoices(Spell);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }
    }
}
