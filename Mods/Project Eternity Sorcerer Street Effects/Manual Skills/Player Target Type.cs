using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on one player: the spell user picks the player, confirms, pays, and the spell's effects are applied on that player.</summary>
    public sealed class SorcererStreetPlayerTargetType : ManualSkillActivationSorcererStreet
    {
        public enum PlayerTargets { Self, Any, Enemy, RandomEnemy, Other }

        public static string Name = "Sorcerer Street Player";

        private PlayerTargets _PlayerTarget;

        public SorcererStreetPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetPlayerTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
            _PlayerTarget = PlayerTargets.Any;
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
            SorcererStreetPlayerTargetType NewTarget = new SorcererStreetPlayerTargetType(Params);
            NewTarget._PlayerTarget = _PlayerTarget;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetPlayerTargetType SourceTarget = (SorcererStreetPlayerTargetType)Copy;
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
            else if (_PlayerTarget == PlayerTargets.RandomEnemy)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerTargetConfirm(Map, this, Spell, SpellContext, "Cast on a random enemy Cepter?"));
            }
            else if (_PlayerTarget == PlayerTargets.Self)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerTargetConfirm(Map, this, Spell, SpellContext, "Cast on " + SpellContext.Target.Name + "?"));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSelectPlayerSpell(Map, this, Spell, SpellContext, ListTargetPlayer));
            }
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetTargetPlayers(Spell, SpellContext))
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = TargetPlayer;
                Preview.ListTargetSpellContext.Add(PlayerSpellContext);
            }

            if (_PlayerTarget == PlayerTargets.RandomEnemy)
            {
                Preview.TargetScoring = new AIRandomTargetScoring(Preview.ListTargetSpellContext.Count);
            }
            else
            {
                Preview.TargetScoring = new AIBestTargetScoring();
            }

            return true;
        }

        // Every player the spell can be cast on.
        public List<Player> GetTargetPlayers(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<Player> ListTargetPlayer = new List<Player>();
            foreach (Player TargetPlayer in Params.Map.ListPlayer)
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
                PlayerSpellContext.Target = TargetPlayer;
                if (CanCastOnPlayer(Spell, PlayerSpellContext))
                {
                    ListTargetPlayer.Add(TargetPlayer);
                }
            }

            return ListTargetPlayer;
        }

        // Whether the spell can be cast on the player TargetSpellContext aims at. Aims the spell at that player to ask its requirements and effects.
        public bool CanCastOnPlayer(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            Player TargetPlayer = TargetSpellContext.Target;
            if (TargetPlayer.Inventory == null || TargetPlayer.TeamIndex < 0)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Self && TargetPlayer != SpellUser)
            {
                return false;
            }

            if (_PlayerTarget == PlayerTargets.Other && TargetPlayer == SpellUser)
            {
                return false;
            }

            if ((_PlayerTarget == PlayerTargets.Enemy || _PlayerTarget == PlayerTargets.RandomEnemy) && TargetPlayer.TeamIndex == SpellUser.TeamIndex)
            {
                return false;
            }

            // A creature on the board can protect every player from single flash spells. A spell that removes enchantments gets through.
            if (TargetSpellContext.SpellType == SpellCard.SpellTypes.SingleFlash && Map.GetGlobalCreatureAbilities().ProtectPlayersFromSingleFlash && !EnchantHelper.RemovesEnchantments(Spell))
            {
                return false;
            }

            if (!MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext))
            {
                return false;
            }

            int TargetPlayerIndex = Map.ListPlayer.IndexOf(TargetPlayer);
            Params.GlobalSpellContext = TargetSpellContext;
            Params.GlobalContext.SetMapEffectTarget(Map, null, TargetPlayerIndex, null, null, TargetPlayerIndex);
            Params.GlobalContext.SpellContext = TargetSpellContext;
            Params.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, TargetPlayer);
            foreach (BaseEffect ActiveEffect in Spell.ListEffect)
            {
                if (!ActiveEffect.CanActivate())
                {
                    return false;
                }
            }

            return true;
        }

        // The player confirmed the target: the discards are chosen first when the spell costs any.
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

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerTargetDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            if (_PlayerTarget == PlayerTargets.RandomEnemy)
            {
                List<Player> ListEnemy = GetTargetPlayers(Spell, TargetSpellContext);
                if (ListEnemy.Count == 0)
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                Player RandomEnemy = ListEnemy[RandomHelper.Next(ListEnemy.Count)];
                TargetSpellContext = new SpellActivationContext(TargetSpellContext);
                TargetSpellContext.Target = RandomEnemy;
            }

            PlayerSpellCast SpellCast = new PlayerSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanCastOnPlayer(Spell, TargetSpellContext))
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
        [DefaultValue(PlayerTargets.Any)]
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
