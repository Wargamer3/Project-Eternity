using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on a player through one of that player's creatures: the spell user picks the player, then one of that player's territories, and the
    /// spell's effects are applied on the player.</summary>
    public sealed class SorcererStreetPlayerCreatureTarget : ManualSkillActivationSorcererStreet
    {
        public enum PlayerTargets { Self, Any, Enemy }

        public static string Name = "Sorcerer Street Player Creature";

        private PlayerTargets _PlayerTarget;

        public SorcererStreetPlayerCreatureTarget()
            : this(null)
        {
        }

        public SorcererStreetPlayerCreatureTarget(SorcererStreetBattleParams Params)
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
            SorcererStreetPlayerCreatureTarget NewTarget = new SorcererStreetPlayerCreatureTarget(Params);
            NewTarget._PlayerTarget = _PlayerTarget;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetPlayerCreatureTarget SourceTarget = (SorcererStreetPlayerCreatureTarget)Copy;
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
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureTerritoryChoice(Map, this, Spell, SpellContext, SpellContext.SpellUser, ListTargetTerritory));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreaturePlayerChoice(Map, this, Spell, SpellContext, ListTargetPlayer));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetTargetPlayers(Spell, SpellContext))
            {
                foreach (TerrainSorcererStreet TargetTerritory in GetTargetTerritories(Spell, SpellContext, TargetPlayer))
                {
                    SpellActivationContext TerritorySpellContext = new SpellActivationContext(SpellContext);
                    TerritorySpellContext.Target = TargetPlayer;
                    TerritorySpellContext.Terrain = TargetTerritory;
                    Preview.ListTargetSpellContext.Add(TerritorySpellContext);
                }
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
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
                if (CanCastOnTerritory(Spell, TerritorySpellContext))
                {
                    ListTargetTerritory.Add(OwnedTerritory);
                }
            }

            return ListTargetTerritory;
        }

        // Whether the spell can be cast on the player and the territory TargetSpellContext aims at.
        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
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

            // A creature on the board can protect every player from single flash spells. A spell that removes enchantments gets through.
            if (TargetSpellContext.SpellType == SpellCard.SpellTypes.SingleFlash && Map.GetGlobalCreatureAbilities().ProtectPlayersFromSingleFlash && !EnchantHelper.RemovesEnchantments(Spell))
            {
                return false;
            }

            if (TargetTerritory.PlayerOwner != TargetPlayer)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        // The player confirmed the territory: the discards are chosen first when the spell costs any.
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

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, ListDiscardedCard, null);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            PlayerCreatureSpellCast SpellCast = new PlayerCreatureSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanCastOnTerritory(Spell, TargetSpellContext))
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                SpellCast.MakeEffectChoices(Spell);

                SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings().ResolveAssets();
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Target, AnimationSettings, SpellCast)));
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
