using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on two creatures: the spell user picks a player, then a first creature, then a second creature of that player.
    /// The first creature belongs either to that player or to the spell user.</summary>
    public sealed class SorcererStreetCreaturePairTarget : ManualSkillActivationSorcererStreet
    {
        public enum PlayerTargets { Self, Any, Enemy }

        public enum FirstCreatureOwners { SelectedPlayer, SpellUser }

        public static string Name = "Sorcerer Street CreaturePair Target";

        private PlayerTargets _PlayerTarget;
        private FirstCreatureOwners _FirstCreatureOwner;

        public SorcererStreetCreaturePairTarget()
            : this(null)
        {
        }

        public SorcererStreetCreaturePairTarget(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerTarget = (PlayerTargets)BR.ReadByte();
            _FirstCreatureOwner = (FirstCreatureOwners)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerTarget);
            BW.Write((byte)_FirstCreatureOwner);
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCreaturePairTarget NewTarget = new SorcererStreetCreaturePairTarget(Params);
            NewTarget._PlayerTarget = _PlayerTarget;
            NewTarget._FirstCreatureOwner = _FirstCreatureOwner;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetCreaturePairTarget SourceTarget = (SorcererStreetCreaturePairTarget)Copy;
            _PlayerTarget = SourceTarget._PlayerTarget;
            _FirstCreatureOwner = SourceTarget._FirstCreatureOwner;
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
                List<SpellActivationContext> ListCreaturePair = GetCreaturePairs(Spell, SpellContext, SpellContext.SpellUser);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairFirstCreatureChoice(Map, this, Spell, SpellContext.SpellUser, ListCreaturePair, GetFirstTerritories(ListCreaturePair)));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairPlayerChoice(Map, this, Spell, SpellContext, ListTargetPlayer));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetTargetPlayers(Spell, SpellContext))
            {
                Preview.ListTargetSpellContext.AddRange(GetCreaturePairs(Spell, SpellContext, TargetPlayer));
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        // Every player the spell has a pair of creatures for.
        public List<Player> GetTargetPlayers(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<Player> ListTargetPlayer = new List<Player>();
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                if (GetCreaturePairs(Spell, SpellContext, TargetPlayer).Count > 0)
                {
                    ListTargetPlayer.Add(TargetPlayer);
                }
            }

            return ListTargetPlayer;
        }

        // Every pair of creatures the spell can be cast on for TargetPlayer. Each pair is the spell context aimed at its two territories.
        public List<SpellActivationContext> GetCreaturePairs(ManualSkill Spell, SpellActivationContext SpellContext, Player TargetPlayer)
        {
            Player OwnerOfFirstCreature = TargetPlayer;
            if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser)
            {
                OwnerOfFirstCreature = SpellContext.SpellUser;
            }

            List<SpellActivationContext> ListCreaturePair = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet FirstTerritory in OwnerOfFirstCreature.ListSummonedCreature)
            {
                foreach (TerrainSorcererStreet SecondTerritory in TargetPlayer.ListSummonedCreature)
                {
                    SpellActivationContext CreaturePair = new SpellActivationContext(SpellContext);
                    CreaturePair.Target = TargetPlayer;
                    CreaturePair.Terrain = FirstTerritory;
                    CreaturePair.SecondaryTerrain = SecondTerritory;
                    if (CanCastOnCreaturePair(Spell, CreaturePair))
                    {
                        ListCreaturePair.Add(CreaturePair);
                    }
                }
            }

            return ListCreaturePair;
        }

        // Several pairs share the same first territory: each first territory is listed once.
        public List<TerrainSorcererStreet> GetFirstTerritories(List<SpellActivationContext> ListCreaturePair)
        {
            List<TerrainSorcererStreet> ListFirstTerritory = new List<TerrainSorcererStreet>();
            foreach (SpellActivationContext CreaturePair in ListCreaturePair)
            {
                if (!ListFirstTerritory.Contains(CreaturePair.Terrain))
                {
                    ListFirstTerritory.Add(CreaturePair.Terrain);
                }
            }

            return ListFirstTerritory;
        }

        // Whether the spell can be cast on the player and the two territories TargetSpellContext aims at.
        public bool CanCastOnCreaturePair(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            Player TargetPlayer = TargetSpellContext.Target;
            TerrainSorcererStreet FirstTerritory = TargetSpellContext.Terrain;
            TerrainSorcererStreet SecondTerritory = TargetSpellContext.SecondaryTerrain;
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

            Player OwnerOfFirstCreature = TargetPlayer;
            if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser)
            {
                OwnerOfFirstCreature = SpellUser;

                // The spell is then applied on the target player. A creature on the board can protect every player from single flash spells.
                // A spell that removes enchantments gets through.
                if (TargetSpellContext.SpellType == SpellCard.SpellTypes.SingleFlash && Map.GetGlobalCreatureAbilities().ProtectPlayersFromSingleFlash && !EnchantHelper.RemovesEnchantments(Spell))
                {
                    return false;
                }
            }

            if (FirstTerritory == SecondTerritory || !OwnerOfFirstCreature.ListSummonedCreature.Contains(FirstTerritory) || !TargetPlayer.ListSummonedCreature.Contains(SecondTerritory))
            {
                return false;
            }

            if (!MapSpellCast.AllowsTerrainSpell(Spell, FirstTerritory, TargetSpellContext.SpellType, true)
                || !MapSpellCast.AllowsTerrainSpell(Spell, SecondTerritory, TargetSpellContext.SpellType, true))
            {
                return false;
            }

            return MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        // The player confirmed the pair: the discards are chosen first when the spell costs any.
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

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            CreaturePairSpellCast SpellCast = new CreaturePairSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanCastOnCreaturePair(Spell, TargetSpellContext))
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                SpellCast.MakeEffectChoices(Spell);

                SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings().ResolveAssets();
                if (_FirstCreatureOwner == FirstCreatureOwners.SpellUser)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Target, AnimationSettings, SpellCast)));
                }
                else
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Terrain, AnimationSettings, SpellCast)));
                }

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

        [Category("Target")]
        [Description("Whether the first creature belongs to the selected player or the player casting the spell.")]
        [DefaultValue(FirstCreatureOwners.SelectedPlayer)]
        public FirstCreatureOwners FirstCreatureOwner
        {
            get
            {
                return _FirstCreatureOwner;
            }
            set
            {
                _FirstCreatureOwner = value;
            }
        }

        #endregion
    }
}
