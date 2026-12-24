using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Gives a territory ability to a creature that has none.
    /// </summary>
    public sealed class GrantTerritoryAbilityEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Grant Territory Ability";

        private string _SpellPath = string.Empty;
        private int _Price;
        private string _AnimationPath = string.Empty;
        private string _SoundPath = string.Empty;
        private ManualSkill Ability;

        public GrantTerritoryAbilityEffect()
            : this(null)
        {
        }

        public GrantTerritoryAbilityEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (Ability == null)
            {
                string AbilityFile = "Content/Sorcerer Street/Spells/" + _SpellPath + ".pes";
                Ability = new ManualSkill(AbilityFile, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                Ability.ActivationCost = _Price;
            }

            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.GrantedTerritoryAbility = Ability;
            Abilities.GrantedAbilityAnimation = new SpellAnimationSettings();
            Abilities.GrantedAbilityAnimation.Visual = _AnimationPath;
            Abilities.GrantedAbilityAnimation.Sound = _SoundPath;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            GrantTerritoryAbilityEffect NewEffect = new GrantTerritoryAbilityEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrantTerritoryAbilityEffect Source = (GrantTerritoryAbilityEffect)Copy;
            _SpellPath = Source._SpellPath;
            _Price = Source._Price;
            _AnimationPath = Source._AnimationPath;
            _SoundPath = Source._SoundPath;
        }

        #region Properties

        [Category("Effects")]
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

        [Category("Effects")]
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

        [Category("Effects")]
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

        [Category("Effects")]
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
