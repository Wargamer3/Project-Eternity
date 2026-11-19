using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class MapSpellCast
    {
        private readonly SorcererStreetMap Map;
        public readonly Player SpellUser;
        private readonly int SpellUserIndex;
        private readonly Card CastingCard;
        public readonly SpellCard.SpellTypes CastingSpellType;
        private readonly SpellCard HandSpell;
        private readonly TerritoryAbilityCast Territory;
        private readonly Card[] ArrayDiscardedCard;
        protected SpellActivationContext SpellTargets;
        private readonly SpellCastFollowUp FollowUp;
        private bool Started;
        private bool EffectsApplied;
        public Card CardBeingCast => CastingCard;

        protected MapSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast Territory, IReadOnlyList<Card> ListDiscardedCard)
        {
            this.Map = Map;
            this.SpellUser = SpellUser;
            SpellUserIndex = Map.ListPlayer.IndexOf(SpellUser);
            this.HandSpell = HandSpell;
            this.Territory = Territory;
            if (Territory != null)
            {
                this.SpellUser = Territory.Owner;
                SpellUserIndex = Map.ListPlayer.IndexOf(Territory.Owner);
                SpellTargets = new SpellActivationContext(Territory);
                CastingCard = Territory.Source;
                CastingSpellType = SpellCard.SpellTypes.SingleFlash;
                FollowUp = new SpellCastFollowUp(Map, this.SpellUser, HandSpell, Territory);
                this.ArrayDiscardedCard = Array.Empty<Card>();
                return;
            }

            SpellTargets = new SpellActivationContext(SpellUser, HandSpell);
            CastingCard = HandSpell;
            CastingSpellType = HandSpell.SpellType;
            FollowUp = new SpellCastFollowUp(Map, SpellUser, HandSpell, Territory);
            ArrayDiscardedCard = Array.Empty<Card>();
            if (ListDiscardedCard != null)
            {
                ArrayDiscardedCard = new Card[ListDiscardedCard.Count];
                for (int C = 0; C < ListDiscardedCard.Count; C++)
                {
                    ArrayDiscardedCard[C] = ListDiscardedCard[C];
                }
            }
        }

        public SpellPresentation PreparePresentation(ManualSkill Spell, SpellPresentation Presentation)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            Params.GlobalSpellContext = SpellTargets;
            try
            {
                foreach (BaseEffect ActiveEffect in Spell.ListEffect)
                {
                    ActiveEffect.PreparePresentation();
                }
                SpellTargets = Params.GlobalSpellContext;
            }
            finally
            {
                Params.GlobalSpellContext = PreviousSpell;
            }
            if (Presentation != null && SpellTargets.TerrainType != null)
            {
                return SpellPresentation.ForTerrainType(Presentation, SpellTargets.TerrainType);
            }
            return Presentation;
        }

        public bool PayCostsAndApplyEffects()
        {
            if (Started)
            {
                throw new InvalidOperationException("A spell can only be applied once.");
            }
            SorcererStreetPlayerContext PlayerContext = Map.GlobalPlayerContext;
            Player PreviousPlayer = PlayerContext.ActivePlayer;
            int PreviousPlayerIndex = PlayerContext.ActivePlayerIndex;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellCastFollowUp PreviousFollowUp = Params.ActiveSpellFollowUp;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            Params.GlobalSpellContext = SpellTargets;
            PlayerContext.SetPlayer(SpellUserIndex, SpellUser);
            try
            {
                int Cost = GetCastingCost();
                if (SpellUser.Gold < Cost || !CanPaySpellCosts() || !CanApplySpell())
                {
                    return false;
                }
                Started = true;
                PayCost(Cost);
                Params.ActiveSpellFollowUp = FollowUp;
                Params.GlobalSpellContext = SpellTargets;
                ExecuteSpell();
                SacrificeCastingCreature();
            }
            finally
            {
                if (Started && Territory != null)
                {
                    Territory.Source.SacrificeAfterSpell = false;
                }
                Params.ActiveSpellFollowUp = PreviousFollowUp;
                Params.GlobalSpellContext = PreviousSpell;
                PlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
            PlayerContext.SetPlayer(SpellUserIndex, SpellUser);

            EffectsApplied = true;
            Map.UpdateTotalMagic();
            return true;
        }

        protected virtual bool CanApplySpell()
        {
            return true;
        }

        protected abstract void ExecuteSpell();

        private bool CanPaySpellCosts()
        {
            if (Territory != null)
            {
                return CanUseTerritoryAbility();
            }

            if (!SpellUser.ListCardInHand.Contains(CastingCard) || ArrayDiscardedCard.Length != HandSpell.DiscardCost
                || SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellLimit)
            {
                return false;
            }

            HashSet<Card> SetDiscardedCard = new HashSet<Card>();
            foreach (Card DiscardedCard in ArrayDiscardedCard)
            {
                if (DiscardedCard == CastingCard || !SpellUser.ListCardInHand.Contains(DiscardedCard) || !SetDiscardedCard.Add(DiscardedCard))
                {
                    return false;
                }
            }

            return true;
        }

        private int GetCastingCost()
        {
            if (Territory != null)
            {
                return Territory.Spell.ActivationCost;
            }

            return SpellUser.GetFinalCardCost(CastingCard, Map);
        }

        private void PayCost(int Cost)
        {
            SpellUser.Gold -= Cost;
            foreach (Card DiscardedCard in ArrayDiscardedCard)
            {
                SpellUser.ListCardInHand.Remove(DiscardedCard);
            }
            if (Territory == null)
            {
                SpellUser.ListCardInHand.Remove(CastingCard);
            }
            else
            {
                Map.PendingTerritoryAbility = null;
            }
        }

        private void SacrificeCastingCreature()
        {
            if (Territory != null && Territory.Source.SacrificeAfterSpell)
            {
                CreatureCard CastingCreature = Territory.Source;
                TerrainSorcererStreet Source = Map.ListSummonedCreature.Find(Land => Land.DefendingCreature == CastingCreature);
                if (Source != null && Source.PlayerOwner == SpellUser)
                {
                    CastingCreature.CurrentHP = 0;
                    ActionPanelBattleDefenderDefeatedPhase.KillCreature(Map, Source);
                }
            }
        }

        private bool CanUseTerritoryAbility()
        {
            return Map.PendingTerritoryAbility == Territory && Territory.Terrain.PlayerOwner == SpellUser && Territory.Terrain.DefendingCreature == CastingCard
                && Map.ListSummonedCreature.Contains(Territory.Terrain) && SpellUser.ListSummonedCreature.Contains(Territory.Terrain) && Territory.Spell.ActivationCost >= 0
                && !Map.GetGlobalCreatureAbilities().DisableTerritoryAbilities && Map.GlobalSorcererStreetBattleContext.CanCreatureUseEffect(Territory.Source,
                SorcererStreetBattleContext.EffectActivationPhases.Enchant);
        }

        public void ShowCastFailure()
        {
            if (SpellUser.Gold < GetCastingCost())
            {
                SorcererStreetAudio.PlayInsufficientMagic(Map);
            }
            else
            {
                SorcererStreetAudio.PlaySpellMissed(Map);
            }
            ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, CastingCard, Territory, "This spell can no longer be cast.");
        }

        public void ContinueTurnAfterSpell(IReadOnlyList<ActionPanelCreatureReturnPresentation> ListDeathPresentation = null)
        {
            if (!EffectsApplied || FollowUp.TurnContinued)
            {
                throw new InvalidOperationException("Continue the turn once after applying the spell.");
            }
            FollowUp.ContinueTurn(ListDeathPresentation);
        }
    }

    public sealed class TerritoryAbilityCast
    {
        public readonly Player Owner;
        public readonly TerrainSorcererStreet Terrain;
        public readonly CreatureCard Source;
        public readonly ManualSkill Spell;
        public TerrainSorcererStreet AITargetTerritory { get; internal set; }

        public TerritoryAbilityCast(Player Owner, TerrainSorcererStreet Terrain, ManualSkill Spell)
        {
            this.Owner = Owner;
            this.Terrain = Terrain;
            Source = Terrain.DefendingCreature;
            this.Spell = Spell;
        }
    }


}
