using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's healing harms some creatures instead, such as an undead creature taking vitality damage from a heal: those with one of the traits, or without them
    // when they are excluded. They take the healing rolled as damage of the type, with a basic save, the flat healing included only when it says so.
    public sealed class SpellHealingHarmEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Harm";

        private string _TraitPaths = "";
        private bool _Excluded = false;
        private string _DamageType = "Vitality";
        private string _BasicSave = "Fortitude";
        private bool _CountsFlatHealing = false;

        public SpellHealingHarmEffect()
            : base(Name, false)
        {
        }

        public SpellHealingHarmEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Excluded = BR.ReadBoolean();
            _DamageType = BR.ReadString();
            _BasicSave = BR.ReadString();
            _CountsFlatHealing = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Excluded);
            BW.Write(_DamageType);
            BW.Write(_BasicSave);
            BW.Write(_CountsFlatHealing);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellHealingHarm HealingHarm = Params.SpellCastContext.HealingHarm;
            HealingHarm.IsRequested = true;
            HealingHarm.TraitPaths = _TraitPaths;
            HealingHarm.Excluded = _Excluded;
            HealingHarm.DamageType = _DamageType;
            HealingHarm.Save = _BasicSave;
            HealingHarm.CountsFlatHealing = _CountsFlatHealing;
            return "Healing harms " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingHarmEffect NewEffect = new SpellHealingHarmEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._Excluded = _Excluded;
            NewEffect._DamageType = _DamageType;
            NewEffect._BasicSave = _BasicSave;
            NewEffect._CountsFlatHealing = _CountsFlatHealing;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingHarmEffect CopyEffect = (SpellHealingHarmEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _Excluded = CopyEffect._Excluded;
            _DamageType = CopyEffect._DamageType;
            _BasicSave = CopyEffect._BasicSave;
            _CountsFlatHealing = CopyEffect._CountsFlatHealing;
        }

        #region Properties

        [Category("Healing Harm")]
        [Description("The paths of the creature traits, separated by |, such as the undead trait.")]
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

        [Category("Healing Harm")]
        [Description("True when the creatures without any of the traits are harmed instead, as the living creatures a void spell harms.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        [Category("Healing Harm")]
        [Description("The type of the damage they take, such as Vitality.")]
        [DefaultValue("Vitality")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Healing Harm")]
        [Description("The basic save they attempt against it: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string BasicSave
        {
            get
            {
                return _BasicSave;
            }
            set
            {
                _BasicSave = value;
            }
        }

        [Category("Healing Harm")]
        [Description("True when the flat part of the healing counts in the damage too.")]
        [DefaultValue(false)]
        public bool CountsFlatHealing
        {
            get
            {
                return _CountsFlatHealing;
            }
            set
            {
                _CountsFlatHealing = value;
            }
        }

        #endregion
    }
}
