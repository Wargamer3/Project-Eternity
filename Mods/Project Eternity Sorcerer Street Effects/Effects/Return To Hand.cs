using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnToHandEffect : SorcererStreetEffect
    {
        public enum Targets { Self = 0, Opponent = 1, LastDestroyed = 2, Source = 3 }
        public enum FullHandOutcomes { Return, Stay, Destroy }

        public static string Name = "Sorcerer Street Return To Hand";

        private const int HandLimit = 6;
        private const int HPPerEffectiveness = 5;

        private Targets _Target;
        private FullHandOutcomes _FullHandOutcome;
        private string _ReturnAnimation;
        private string _LeftAnimation;
        private string _RightAnimation;

        public ReturnToHandEffect()
            : base(Name, false)
        {
            _ReturnAnimation = string.Empty;
            _LeftAnimation = string.Empty;
            _RightAnimation = string.Empty;
        }

        public ReturnToHandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ReturnAnimation = string.Empty;
            _LeftAnimation = string.Empty;
            _RightAnimation = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _FullHandOutcome = (FullHandOutcomes)BR.ReadByte();
            _ReturnAnimation = BR.ReadString();
            _LeftAnimation = BR.ReadString();
            _RightAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_FullHandOutcome);
            BW.Write(_ReturnAnimation);
            BW.Write(_LeftAnimation);
            BW.Write(_RightAnimation);
        }

        public override bool CanActivate()
        {
            return _Target != Targets.LastDestroyed || !string.IsNullOrEmpty(Params.Map.LastDestroyedCreaturePath);
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (_Target == Targets.Source && SpellContext.TerritoryAbility != null)
            {
                TerrainSorcererStreet SourceTerritory = SpellContext.TerritoryAbility.Terrain;
                Params.AIEffectPreview.SpellWideEstimates.SetSourceLossGoldEstimate(AIExpectedCreatureState.GetVacatingValue(SourceTerritory, SourceTerritory.DefendingCreature));
                return true;
            }

            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            if (_Target == Targets.LastDestroyed || _Target == Targets.Source)
            {
                return false;
            }

            if (ExpectedCreatureState.Owner == SpellContext.SpellUser && ExpectedCreatureState.HP > (Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness + 1) * HPPerEffectiveness)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            Player Owner = ExpectedCreatureState.Owner;
            int HandSize = Owner.ListCardInHand.Count;
            if (Owner == SpellContext.SpellUser && SpellContext.HandSpell != null)
            {
                HandSize -= SpellContext.HandSpell.DiscardCost + 1;
            }

            if (_FullHandOutcome == FullHandOutcomes.Destroy && HandSize >= HandLimit)
            {
                ExpectedCreatureState.HP = 0;
                return true;
            }

            ExpectedCreatureState.ReturnsToHand = _FullHandOutcome == FullHandOutcomes.Return || HandSize < HandLimit;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (_Target == Targets.LastDestroyed)
            {
                SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
                Player Owner;
                if (TargetSpellContext != null)
                {
                    Owner = TargetSpellContext.SpellUser;
                }
                else
                {
                    Owner = LocalContext.SelfCreature.Owner;
                }

                if (Owner.ListCardInHand.Count > HandLimit)
                {
                    return null;
                }

                Owner.ListCardInHand.Add(Card.FromType(CreatureCard.CreatureCardType, Params.Map.LastDestroyedCreaturePath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
                return "Return Last Destroyed Creature";
            }

            TerrainSorcererStreet TargetTerrain;
            if (_Target == Targets.Source)
            {
                TerritoryAbilitySource TerritoryAbility = LocalContext.SpellContext.TerritoryAbility;
                if (TerritoryAbility.Terrain.DefendingCreature != TerritoryAbility.AbilityCreature)
                {
                    return null;
                }
                TargetTerrain = TerritoryAbility.Terrain;
            }
            else
            {
                BattleCreatureInfo TargetCreature = LocalContext.SelfCreature;
                if (_Target == Targets.Opponent)
                {
                    TargetCreature = LocalContext.OpponentCreature;
                }

                if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
                {
                    if (TargetCreature.FinalHP <= 0)
                    {
                        return ReturnDefeatedCreature(TargetCreature);
                    }

                    return ReturnSurvivingCreature(TargetCreature);
                }

                TargetTerrain = Params.Map.GetTerrain(TargetCreature.Creature.GamePiece.Position);
                if (TargetTerrain == null || TargetTerrain.DefendingCreature != TargetCreature.Creature)
                {
                    return null;
                }
            }

            CreatureCard CreatureToReturn = TargetTerrain.DefendingCreature;
            Player CreatureOwner = TargetTerrain.PlayerOwner;
            if (_FullHandOutcome != FullHandOutcomes.Return)
            {
                SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
                int OwnerHandLimit = HandLimit;
                if (TargetSpellContext != null && TargetSpellContext.SpellUser == CreatureOwner && TargetSpellContext.CastingCard is SpellCard)
                {
                    OwnerHandLimit++;
                }
                if (CreatureOwner.ListCardInHand.Count >= OwnerHandLimit)
                {
                    if (_FullHandOutcome == FullHandOutcomes.Destroy)
                    {
                        Params.Map.KillCreature(TargetTerrain, TargetSpellContext);
                        Params.Map.UpdateTotalMagic();
                        return "The hand is full, the creature is destroyed";
                    }

                    return null;
                }
            }

            CreatureCard ReturnedCreature = CreateHandCard(CreatureToReturn);
            Params.Map.RemoveSummonedCreature(TargetTerrain);
            CreatureOwner.ListCardInHand.Add(ReturnedCreature);
            Params.Map.UpdateTotalMagic();

            if (!string.IsNullOrWhiteSpace(ReturnAnimation) && Params.Map.Content != null && !Params.Map.IsServer && !Params.Map.IsOnlineClient)
            {
                ActionPanelCreatureReturnAnimation ReturnAnimationPanel = new ActionPanelCreatureReturnAnimation(Params.Map, CreatureOwner, ReturnedCreature, ReturnAnimation);
                SpellActivationContext ReturningSpellContext = LocalContext.SpellContext;
                if (ReturningSpellContext != null && ReturningSpellContext.FollowUp != null)
                {
                    ReturningSpellContext.FollowUp.AddReturnAnimation(ReturnAnimationPanel);
                }
                else
                {
                    Params.Map.ListActionMenuChoice.Add(ReturnAnimationPanel);
                }
            }

            return "Return To Hand";
        }

        private string ReturnDefeatedCreature(BattleCreatureInfo DefeatedCreature)
        {
            Player CreatureOwner = DefeatedCreature.Owner;
            if (_FullHandOutcome != FullHandOutcomes.Return && CreatureOwner.ListCardInHand.Count >= HandLimit)
            {
                return "Unable to return to its hand, the card was destroyed";
            }

            CreatureOwner.ListCardInHand.Add(CreateHandCard(DefeatedCreature.Creature));
            DefeatedCreature.DefeatReturnSucceeded = true;
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Params.GlobalContext, DefeatedCreature, _LeftAnimation, _RightAnimation);
            return "Resurrection";
        }

        private string ReturnSurvivingCreature(BattleCreatureInfo SurvivingCreature)
        {
            if (_FullHandOutcome != FullHandOutcomes.Return && SurvivingCreature.Owner.ListCardInHand.Count >= HandLimit)
            {
                return null;
            }

            SurvivingCreature.DisplacedFromBattle = true;
            SurvivingCreature.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.Hand;
            BattleDisplacementAnimationHelper.QueueCreatureDisplacementAnimation(Params.GlobalContext, SurvivingCreature, _LeftAnimation, _RightAnimation);
            return "Return To Hand";
        }

        private CreatureCard CreateHandCard(CreatureCard ReturningCreature)
        {
            CreatureCard HandCard = (CreatureCard)ReturningCreature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            HandCard.Enchant = null;
            HandCard.ClearAbilities();
            return HandCard;
        }

        protected override BaseEffect DoCopy()
        {
            ReturnToHandEffect NewEffect = new ReturnToHandEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._FullHandOutcome = _FullHandOutcome;
            NewEffect._ReturnAnimation = _ReturnAnimation;
            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnToHandEffect SourceEffect = (ReturnToHandEffect)Copy;

            _Target = SourceEffect._Target;
            _FullHandOutcome = SourceEffect._FullHandOutcome;
            _ReturnAnimation = SourceEffect._ReturnAnimation;
            _LeftAnimation = SourceEffect._LeftAnimation;
            _RightAnimation = SourceEffect._RightAnimation;
        }

        #region Properties

        [Category("Effects")]
        [Description("Whose creature returns to its owner's hand. A creature defeated in battle returns from the battle and stays defeated for the battle result.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Effects")]
        [Description("What happens when the owner's hand is full: Return gives the card anyway and its owner discards one, Stay returns nothing, Destroy destroys the creature on the board.")]
        [DefaultValue(FullHandOutcomes.Return)]
        public FullHandOutcomes FullHandOutcome
        {
            get
            {
                return _FullHandOutcome;
            }
            set
            {
                _FullHandOutcome = value;
            }
        }

        [Category("Animation")]
        [Description("The map animation played after a creature returns to hand. Leave empty to play none.")]
        [DefaultValue("")]
        public string ReturnAnimation
        {
            get
            {
                return _ReturnAnimation;
            }
            set
            {
                _ReturnAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("The battle animation played when a defeated creature on the left returns to hand. Leave empty to play none.")]
        [DefaultValue("")]
        public string LeftAnimation
        {
            get
            {
                return _LeftAnimation;
            }
            set
            {
                _LeftAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("The battle animation played when a defeated creature on the right returns to hand. Leave empty to play none.")]
        [DefaultValue("")]
        public string RightAnimation
        {
            get
            {
                return _RightAnimation;
            }
            set
            {
                _RightAnimation = value;
            }
        }

        #endregion
    }
}
