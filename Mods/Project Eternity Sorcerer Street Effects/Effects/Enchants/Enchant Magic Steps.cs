using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The player rolls low and gains gold with each of their rolls.
    /// </summary>
    public sealed class EnchantMagicStepsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Steps";

        private int _MinimumRoll = 2;
        private int _MaximumRoll = 4;
        private int _Gold = 50;
        private int _Turns = 2;

        public EnchantMagicStepsEffect()
            : this(null)
        {
        }

        public EnchantMagicStepsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRoll = BR.ReadInt32();
            _MaximumRoll = BR.ReadInt32();
            _Gold = BR.ReadInt32();
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumRoll);
            BW.Write(_MaximumRoll);
            BW.Write(_Gold);
            BW.Write(_Turns);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            Player.PlayerAbilities Abilities = Params.AIEffectPreview.ExpectedPlayerState.GetAbilitiesForEditing();
            Abilities.DiceValueMin = _MinimumRoll;
            Abilities.DiceValueMax = _MaximumRoll;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, _Gold * _Turns));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetDiceMinMaxEffect DiceRange = new SetDiceMinMaxEffect(Params, _MinimumRoll, _MaximumRoll);
            DiceRange.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            DiceRange.Lifetime[0].LifetimeTypeValue = _Turns;
            GainGoldOnOwnRollEffect RollReward = new GainGoldOnOwnRollEffect(Params);
            RollReward.Gold = _Gold;
            RollReward.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            RollReward.Lifetime[0].LifetimeTypeValue = _Turns;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { DiceRange, RollReward }, IconHolder.Icons.sprPlayerMovement);
            return "Magic Steps";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMagicStepsEffect NewEffect = new EnchantMagicStepsEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantMagicStepsEffect Source = (EnchantMagicStepsEffect)Copy;
            _MinimumRoll = Source._MinimumRoll;
            _MaximumRoll = Source._MaximumRoll;
            _Gold = Source._Gold;
            _Turns = Source._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The lowest roll.")]
        [DefaultValue(2)]
        public int MinimumRoll
        {
            get
            {
                return _MinimumRoll;
            }
            set
            {
                _MinimumRoll = value;
            }
        }

        [Category("Enchant")]
        [Description("The highest roll.")]
        [DefaultValue(4)]
        public int MaximumRoll
        {
            get
            {
                return _MaximumRoll;
            }
            set
            {
                _MaximumRoll = value;
            }
        }

        [Category("Enchant")]
        [Description("The gold gained with each roll.")]
        [DefaultValue(50)]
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

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(2)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
