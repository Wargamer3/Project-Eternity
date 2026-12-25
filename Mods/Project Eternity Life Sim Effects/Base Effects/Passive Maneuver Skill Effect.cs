using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can make its maneuvers with another skill than Athletics, or with another attribute than Strength, when that is better. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveManeuverSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Maneuver Skill";

        private string _Maneuvers = "Disarm|Grapple|Trip";
        private string _SkillName = "";
        private string _Attribute = "";
        private string _AttackTraitPath = "";

        public PassiveManeuverSkillEffect()
            : base(Name, false)
        {
        }

        public PassiveManeuverSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Maneuvers = BR.ReadString();
            _SkillName = BR.ReadString();
            _Attribute = BR.ReadString();
            _AttackTraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Maneuvers);
            BW.Write(_SkillName);
            BW.Write(_Attribute);
            BW.Write(_AttackTraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListManeuverSkill.Add(new ManeuverSkill(_Maneuvers, _SkillName, _Attribute, _AttackTraitPath));
            return "Maneuvers with " + _SkillName + _Attribute;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveManeuverSkillEffect NewEffect = new PassiveManeuverSkillEffect(Params);
            NewEffect._Maneuvers = _Maneuvers;
            NewEffect._SkillName = _SkillName;
            NewEffect._Attribute = _Attribute;
            NewEffect._AttackTraitPath = _AttackTraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveManeuverSkillEffect CopyEffect = (PassiveManeuverSkillEffect)Copy;
            _Maneuvers = CopyEffect._Maneuvers;
            _SkillName = CopyEffect._SkillName;
            _Attribute = CopyEffect._Attribute;
            _AttackTraitPath = CopyEffect._AttackTraitPath;
        }

        #region Properties

        [Category("Maneuver")]
        [Description("The maneuvers it is for, separated by |, as Disarm, Grapple, Shove or Trip.")]
        [DefaultValue("Disarm|Grapple|Trip")]
        public string Maneuvers
        {
            get
            {
                return _Maneuvers;
            }

            set
            {
                _Maneuvers = value;
            }
        }

        [Category("Maneuver")]
        [Description("The skill it can roll, as Acrobatics. Empty for Athletics.")]
        [DefaultValue("")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        [Category("Maneuver")]
        [Description("The attribute that can take the place of Strength in Athletics, as INT. Empty for none.")]
        [DefaultValue("")]
        public string Attribute
        {
            get
            {
                return _Attribute;
            }

            set
            {
                _Attribute = value;
            }
        }

        [Category("Maneuver")]
        [Description("The character needs an unarmed attack with the trait. Empty for none.")]
        [DefaultValue("")]
        public string AttackTraitPath
        {
            get
            {
                return _AttackTraitPath;
            }

            set
            {
                _AttackTraitPath = value;
            }
        }

        #endregion
    }
}
