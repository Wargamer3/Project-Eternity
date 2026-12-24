using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature can use a territory ability it does not have.
    /// </summary>
    public sealed class EnchantTerritoryAbilityEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Territory Ability";
        private const int AIAbilityValue = 60;

        private string _SpellPath = string.Empty;
        private int _Price;
        private string _AnimationPath = string.Empty;
        private string _SoundPath = string.Empty;

        public EnchantTerritoryAbilityEffect()
            : this(null)
        {
        }

        public EnchantTerritoryAbilityEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Price = BR.ReadInt32();
            _AnimationPath = BR.ReadString();
            _SoundPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Price);
            BW.Write(_AnimationPath);
            BW.Write(_SoundPath);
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, AIAbilityValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GrantTerritoryAbilityEffect Ability = new GrantTerritoryAbilityEffect(Params);
            Ability.SpellPath = _SpellPath;
            Ability.Price = _Price;
            Ability.AnimationPath = _AnimationPath;
            Ability.SoundPath = _SoundPath;
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Ability, IconHolder.Icons.sprCreatureSpiritWalk);
            return "Territory Ability";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantTerritoryAbilityEffect NewEffect = new EnchantTerritoryAbilityEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantTerritoryAbilityEffect Source = (EnchantTerritoryAbilityEffect)Copy;
            _SpellPath = Source._SpellPath;
            _Price = Source._Price;
            _AnimationPath = Source._AnimationPath;
            _SoundPath = Source._SoundPath;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The path of the spell file with the ability.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        [Category("Enchant")]
        [Description("The price of the ability.")]
        [DefaultValue(0)]
        public int Price
        {
            get
            {
                return _Price;
            }
            set
            {
                _Price = value;
            }
        }

        [Category("Enchant")]
        [Description("The path of the animation shown when the ability is used.")]
        [DefaultValue("")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        [Category("Enchant")]
        [Description("The path of the sound played with the animation.")]
        [DefaultValue("")]
        public string SoundPath
        {
            get
            {
                return _SoundPath;
            }
            set
            {
                _SoundPath = value;
            }
        }

        #endregion
    }
}
