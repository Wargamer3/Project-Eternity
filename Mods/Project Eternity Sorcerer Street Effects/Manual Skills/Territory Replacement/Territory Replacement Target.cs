using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell that replaces a creature on a territory with a creature from its owner's hand: the spell user picks the player, the territory, then the creature.</summary>
    public sealed class SorcererStreetTerritoryReplacementTarget : ManualSkillActivationSorcererStreet
    {
        public enum PlayerTargets { Self, Any, Enemy }

        public static string Name = "Sorcerer Street TerritoryReplacement Target";

        private PlayerTargets _PlayerTarget;

        public SorcererStreetTerritoryReplacementTarget()
            : this(null)
        {
        }

        public SorcererStreetTerritoryReplacementTarget(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerTarget = (PlayerTargets)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerTarget);
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetTerritoryReplacementTarget NewTarget = new SorcererStreetTerritoryReplacementTarget(Params);
            NewTarget._PlayerTarget = _PlayerTarget;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetTerritoryReplacementTarget SourceTarget = (SorcererStreetTerritoryReplacementTarget)Copy;
            _PlayerTarget = SourceTarget._PlayerTarget;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetPlayers(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return;
            }

            List<Player> ListTargetPlayer = GetTargetPlayers(Spell, SpellContext);
            if (ListTargetPlayer.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else if (_PlayerTarget == PlayerTargets.Self)
            {
                List<TerrainSorcererStreet> ListTargetTerritory = GetTargetTerritories(Spell, SpellContext, SpellContext.SpellUser);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementTerritoryChoice(Map, this, Spell, SpellContext, SpellContext.SpellUser, ListTargetTerritory));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementPlayerChoice(Map, this, Spell, SpellContext, ListTargetPlayer));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetTargetPlayers(Spell, SpellContext))
            {
                List<Card> ListReplacementCreature = GetReplacementCreatures(TargetPlayer);
                foreach (TerrainSorcererStreet TargetTerritory in GetTargetTerritories(Spell, SpellContext, TargetPlayer))
                {
                    foreach (Card ReplacementCreature in ListReplacementCreature)
                    {
                        SpellActivationContext ReplacementSpellContext = new SpellActivationContext(SpellContext);
                        ReplacementSpellContext.Target = TargetPlayer;
                        ReplacementSpellContext.SelectedCard = ReplacementCreature;
                        ReplacementSpellContext.Terrain = TargetTerritory;
                        Preview.ListTargetSpellContext.Add(ReplacementSpellContext);
                    }
                }
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        // The creatures in the target player's hand that can take the place of one of their creatures.
        public List<Card> GetReplacementCreatures(Player TargetPlayer)
        {
            List<Card> ListReplacementCreature = new List<Card>();
            foreach (Card CardInHand in TargetPlayer.ListCardInHand)
            {
                if (CardInHand is CreatureCard)
                {
                    ListReplacementCreature.Add(CardInHand);
                }
            }

            return ListReplacementCreature;
        }

        // Every player who has a territory the spell can be cast on.
        public List<Player> GetTargetPlayers(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<Player> ListTargetPlayer = new List<Player>();
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                if (GetTargetTerritories(Spell, SpellContext, TargetPlayer).Count > 0)
                {
                    ListTargetPlayer.Add(TargetPlayer);
                }
            }

            return ListTargetPlayer;
        }

        // Every territory of TargetPlayer the spell can be cast on.
        public List<TerrainSorcererStreet> GetTargetTerritories(ManualSkill Spell, SpellActivationContext SpellContext, Player TargetPlayer)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet OwnedTerritory in TargetPlayer.ListSummonedCreature)
            {
                SpellActivationContext TerritorySpellContext = new SpellActivationContext(SpellContext);
                TerritorySpellContext.Target = TargetPlayer;
                TerritorySpellContext.Terrain = OwnedTerritory;
                if (CanReplaceCreatureOnTerritory(Spell, TerritorySpellContext))
                {
                    ListTargetTerritory.Add(OwnedTerritory);
                }
            }

            return ListTargetTerritory;
        }

        // Whether the creature on the territory TargetSpellContext aims at can be replaced by a creature from its owner's hand.
        public bool CanReplaceCreatureOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            Player TargetPlayer = TargetSpellContext.Target;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetPlayer.Inventory == null || TargetPlayer.TeamIndex < 0)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Self && TargetPlayer != SpellUser)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Enemy && TargetPlayer.TeamIndex == SpellUser.TeamIndex)
            {
                return false;
            }

            // When the spell user replaces their own creature, their hand must hold the spell, its discards and the replacement creature.
            if (TargetPlayer == SpellUser && TargetSpellContext.HandSpell != null && SpellUser.ListCardInHand.Count < TargetSpellContext.HandSpell.DiscardCost + 2)
            {
                return false;
            }

            if (TargetTerritory.PlayerOwner != TargetPlayer || GetReplacementCreatures(TargetPlayer).Count == 0)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        // The player confirmed the replacement: the discards are chosen first when the spell costs any. The replacement creature cannot be discarded.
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

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            TerritoryReplacementSpellCast SpellCast = new TerritoryReplacementSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanReplaceCreatureOnTerritory(Spell, TargetSpellContext) || !GetReplacementCreatures(TargetSpellContext.Target).Contains(TargetSpellContext.SelectedCard))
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

        #region Properties

        [Category("Target")]
        [Description("Which players the spell can target.")]
        [DefaultValue(PlayerTargets.Self)]
        public PlayerTargets PlayerTarget
        {
            get
            {
                return _PlayerTarget;
            }
            set
            {
                _PlayerTarget = value;
            }
        }

        #endregion
    }
}
