using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character blends in natural terrain, away from towns, buildings and dungeons. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveWildStealthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Wild Stealth";

        private bool _HidesAnywhere = true;
        private bool _SneaksAtFullSpeed = false;
        private bool _IsConcealed = false;
        private string _SparedSpellPath = "";

        public PassiveWildStealthEffect()
            : base(Name, false)
        {
        }

        public PassiveWildStealthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HidesAnywhere = BR.ReadBoolean();
            _SneaksAtFullSpeed = BR.ReadBoolean();
            _IsConcealed = BR.ReadBoolean();
            _SparedSpellPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HidesAnywhere);
            BW.Write(_SneaksAtFullSpeed);
            BW.Write(_IsConcealed);
            BW.Write(_SparedSpellPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            WildSkills Skills = Params.BattleContext.Self.Combat.WildSkills;
            Skills.HidesAnywhere |= _HidesAnywhere;
            Skills.SneaksAtFullSpeed |= _SneaksAtFullSpeed;
            if (_IsConcealed)
            {
                Skills.IsConcealed = true;
                Skills.SparedSpellPath = _SparedSpellPath;
            }

            return "Blends in the wild";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWildStealthEffect NewEffect = new PassiveWildStealthEffect(Params);
            NewEffect._HidesAnywhere = _HidesAnywhere;
            NewEffect._SneaksAtFullSpeed = _SneaksAtFullSpeed;
            NewEffect._IsConcealed = _IsConcealed;
            NewEffect._SparedSpellPath = _SparedSpellPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWildStealthEffect CopyEffect = (PassiveWildStealthEffect)Copy;
            _HidesAnywhere = CopyEffect._HidesAnywhere;
            _SneaksAtFullSpeed = CopyEffect._SneaksAtFullSpeed;
            _IsConcealed = CopyEffect._IsConcealed;
            _SparedSpellPath = CopyEffect._SparedSpellPath;
        }

        #region Properties

        [Category("Stealth")]
        [Description("It can Hide and Sneak without cover nor concealment.")]
        [DefaultValue(true)]
        public bool HidesAnywhere
        {
            get
            {
                return _HidesAnywhere;
            }
            set
            {
                _HidesAnywhere = value;
            }
        }

        [Category("Stealth")]
        [Description("It Sneaks at its full Speed instead of half of it.")]
        [DefaultValue(false)]
        public bool SneaksAtFullSpeed
        {
            get
            {
                return _SneaksAtFullSpeed;
            }
            set
            {
                _SneaksAtFullSpeed = value;
            }
        }

        [Category("Stealth")]
        [Description("It is always concealed from its foes.")]
        [DefaultValue(false)]
        public bool IsConcealed
        {
            get
            {
                return _IsConcealed;
            }
            set
            {
                _IsConcealed = value;
            }
        }

        [Category("Stealth")]
        [Description("A spell or an action by its path under Life Sim/Spells: the foes it was cast at see the character clearly while it lasts, as the prey of a hunter. Empty for none.")]
        [DefaultValue("")]
        public string SparedSpellPath
        {
            get
            {
                return _SparedSpellPath;
            }
            set
            {
                _SparedSpellPath = value;
            }
        }

        #endregion
    }
}
