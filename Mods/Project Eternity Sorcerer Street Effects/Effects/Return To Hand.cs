using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Returns a summoned creature from a map territory to its owner's hand.</summary>
    public sealed class ReturnToHandEffect : SorcererStreetCreatureEffect
    {

        public enum Targets { Self = 0, Opponent = 1, LastDestroyed = 2, Source = 3 }

        public static string Name = "Sorcerer Street Return To Hand";

        private const byte RequireHandSpaceFlag = 0x80;
        private const byte ReturnAnimationFlag = 0x40;
        private Targets _Target;

        private bool _RequireHandSpace;
        private string _ReturnAnimation = string.Empty;

        public ReturnToHandEffect()
            : base(Name, false)
        {
        }

        public ReturnToHandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            byte Options = BR.ReadByte();
            _Target = (Targets)(Options & ~(RequireHandSpaceFlag | ReturnAnimationFlag));
            RequireHandSpace = (Options & RequireHandSpaceFlag) != 0;
            ReturnAnimation = string.Empty;
            if ((Options & ReturnAnimationFlag) != 0)
            {
                ReturnAnimation = BR.ReadString();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            bool HasAnimation = !string.IsNullOrWhiteSpace(ReturnAnimation);
            byte Options = (byte)_Target;
            if (RequireHandSpace)
            {
                Options |= RequireHandSpaceFlag;
            }
            if (HasAnimation)
            {
                Options |= ReturnAnimationFlag;
            }
            BW.Write(Options);
            if (HasAnimation)
            {
                BW.Write(ReturnAnimation);
            }
        }

        public override bool CanActivate()
        {
            return _Target != Targets.LastDestroyed || !string.IsNullOrEmpty(Params.Map.LastDestroyedCreaturePath);
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            SpellActivationContext SpellContext = Params.AISpellPreview.SpellContext;

            if (_Target == Targets.LastDestroyed || _Target == Targets.Source)
            {
                return false;
            }

            Player Owner = ExpectedCreatureState.Territory.PlayerOwner;
            int HandSize = Owner.ListCardInHand.Count;
            if (Owner == SpellContext.SpellUser && SpellContext.HandSpell != null)
            {
                HandSize -= SpellContext.HandSpell.DiscardCost + 1;
            }

            ExpectedCreatureState.ReturnsToHand = !RequireHandSpace || HandSize < 6;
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

                if (Owner.ListCardInHand.Count > 6)
                {
                    return null;
                }

                Owner.ListCardInHand.Add(new CreatureCard(Params.Map.LastDestroyedCreaturePath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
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
                TargetTerrain = Params.Map.GetTerrain(TargetCreature.Creature.GamePiece.Position);
                if (TargetTerrain == null || TargetTerrain.DefendingCreature != TargetCreature.Creature)
                {
                    return null;
                }
            }

            CreatureCard CreatureToReturn = TargetTerrain.DefendingCreature;
            Player CreatureOwner = TargetTerrain.PlayerOwner;
            if (RequireHandSpace)
            {
                SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
                int HandLimit = 6;
                if (TargetSpellContext != null && TargetSpellContext.SpellUser == CreatureOwner && TargetSpellContext.CastingCard is SpellCard)
                {
                    HandLimit++;
                }
                if (CreatureOwner.ListCardInHand.Count >= HandLimit)
                {
                    return null;
                }
            }

            CreatureCard ReturnedCreature = (CreatureCard)CreatureToReturn.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            Params.Map.RemoveSummonedCreature(TargetTerrain);
            ReturnedCreature.Enchant = null;
            ReturnedCreature.ClearAbilities();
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

        protected override BaseEffect DoCopy()
        {
            ReturnToHandEffect NewEffect = new ReturnToHandEffect(Params);

            NewEffect._Target = _Target;
            NewEffect.RequireHandSpace = RequireHandSpace;
            NewEffect.ReturnAnimation = ReturnAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnToHandEffect NewEffect = (ReturnToHandEffect)Copy;

            _Target = NewEffect._Target;
            RequireHandSpace = NewEffect.RequireHandSpace;
            ReturnAnimation = NewEffect.ReturnAnimation;
        }

        #region Properties

        [CategoryAttribute(""),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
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

        [Category("Effect")]
        [Description("Check the owner's hand limit, including the allowance for their own spell.")]
        [DefaultValue(false)]
        public bool RequireHandSpace
        {
            get
            {
                return _RequireHandSpace;
            }
            set
            {
                _RequireHandSpace = value;
            }
        }

        [Category("Effect")]
        [Description("Optional map presentation after a creature returns to hand.")]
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

        #endregion
    }
}
