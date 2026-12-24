using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion of the character counts the lasting casts of one of its spells or actions as its own, as the prey they hunt together, with some of its traits. Runs at the
    // Refresh Passive Bonuses moment.
    public sealed class PassiveCompanionSharesCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Companion Shares Cast";

        private string _CompanionClassPath = "";
        private string _SpellPath = "";
        private string _TraitPaths = "";

        public PassiveCompanionSharesCastEffect()
            : base(Name, false)
        {
        }

        public PassiveCompanionSharesCastEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionClassPath = BR.ReadString();
            _SpellPath = BR.ReadString();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
            BW.Write(_SpellPath);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListCompanionCastShare.Add(new CompanionCastShare(_CompanionClassPath, _SpellPath, _TraitPaths));
            return "Shares its casts";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCompanionSharesCastEffect NewEffect = new PassiveCompanionSharesCastEffect(Params);
            NewEffect._CompanionClassPath = _CompanionClassPath;
            NewEffect._SpellPath = _SpellPath;
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCompanionSharesCastEffect CopyEffect = (PassiveCompanionSharesCastEffect)Copy;
            _CompanionClassPath = CopyEffect._CompanionClassPath;
            _SpellPath = CopyEffect._SpellPath;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Companion")]
        [Description("The class of the companion, such as the animal companion class. Empty for any companion of the character.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }
            set
            {
                _CompanionClassPath = value;
            }
        }

        [Category("Share")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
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

        [Category("Share")]
        [Description("Paths of the traits under Life Sim/Traits the companion gets with it, without the extension, separated by |. Only those the character has count.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
