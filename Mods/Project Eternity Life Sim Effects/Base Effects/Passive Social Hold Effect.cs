using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those the character talked round go along with it for longer.
    public sealed class PassiveSocialHoldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Social Hold";

        private string _ActionName = "Coerce";
        private string _SkillPath = "Intimidation";
        private double _Hours = 168d;
        private double _LegendaryHours = 720d;

        public PassiveSocialHoldEffect()
            : base(Name, false)
        {
        }

        public PassiveSocialHoldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionName = BR.ReadString();
            _SkillPath = BR.ReadString();
            _Hours = BR.ReadDouble();
            _LegendaryHours = BR.ReadDouble();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionName);
            BW.Write(_SkillPath);
            BW.Write(_Hours);
            BW.Write(_LegendaryHours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.ListHold.Add(new SocialHold(_ActionName, _SkillPath, _Hours, _LegendaryHours));
            return "Longer " + _ActionName;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSocialHoldEffect NewEffect = new PassiveSocialHoldEffect(Params);
            NewEffect._ActionName = _ActionName;
            NewEffect._SkillPath = _SkillPath;
            NewEffect._Hours = _Hours;
            NewEffect._LegendaryHours = _LegendaryHours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSocialHoldEffect CopyEffect = (PassiveSocialHoldEffect)Copy;
            _ActionName = CopyEffect._ActionName;
            _SkillPath = CopyEffect._SkillPath;
            _Hours = CopyEffect._Hours;
            _LegendaryHours = CopyEffect._LegendaryHours;
        }

        #region Properties

        [Category("Time")]
        [Description("The action, as Coerce.")]
        [DefaultValue("Coerce")]
        public string ActionName
        {
            get
            {
                return _ActionName;
            }

            set
            {
                _ActionName = value;
            }
        }

        [Category("Time")]
        [Description("The skill whose rank counts.")]
        [DefaultValue("Intimidation")]
        public string SkillPath
        {
            get
            {
                return _SkillPath;
            }

            set
            {
                _SkillPath = value;
            }
        }

        [Category("Time")]
        [Description("How many hours at the most.")]
        [DefaultValue(168d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        [Category("Time")]
        [Description("How many hours for someone legendary with the skill.")]
        [DefaultValue(720d)]
        public double LegendaryHours
        {
            get
            {
                return _LegendaryHours;
            }

            set
            {
                _LegendaryHours = value;
            }
        }

        #endregion
    }
}
