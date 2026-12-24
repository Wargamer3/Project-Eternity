using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature cannot be moved or exchanged, the player whose weapon destroys it gains gold.
    /// </summary>
    public sealed class EnchantBountyEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Bounty";

        private int _Gold = 300;

        public EnchantBountyEffect()
            : this(null)
        {
        }

        public EnchantBountyEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            //A creature that cannot move only loses its invasions.
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -ExpectedCreatureState.ST - _Gold / 4);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect Reward = new GainGoldEffect(Params);
            Reward.Target = GainGoldEffect.Targets.Opponent;
            Reward.Value = _Gold.ToString(CultureInfo.InvariantCulture);
            Enchant NewEnchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { new CreatureMovementLimitEffect(Params), new CreatureExchangeLimitEffect(Params) },
                IconHolder.Icons.sprCreatureSoulHunt);
            Enchant DefeatReward = EnchantHelper.CreateEnchant(Name, new SorcererStreetDefeatRewardsRequirement(Params), Reward);
            EquippedItemTypeRequirement WeaponRequirement = new EquippedItemTypeRequirement(Params);
            WeaponRequirement.Target = EquippedItemTypeRequirement.Targets.Opponent;
            DefeatReward.Skill.CurrentSkillLevel.ListActivation[0].ListRequirement.Add(WeaponRequirement);
            NewEnchant.Skill.CurrentSkillLevel.ListActivation.AddRange(DefeatReward.Skill.CurrentSkillLevel.ListActivation);
            LocalContext.SelfCreature.Creature.Enchant = NewEnchant;
            return "Bounty";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBountyEffect NewEffect = new EnchantBountyEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantBountyEffect Source = (EnchantBountyEffect)Copy;
            _Gold = Source._Gold;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The gold gained by the player who destroys the creature with a weapon.")]
        [DefaultValue(300)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
