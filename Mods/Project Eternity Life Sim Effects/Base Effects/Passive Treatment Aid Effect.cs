using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Some treatments do more for the character when it is their patient, as for a body that answers well to first aid.
    public sealed class PassiveTreatmentAidEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Treatment Aid";

        private string _ActionPaths = "";
        private int _HitPoints = 0;
        private int _HitPointsPerLevel = 0;
        private int _ImmunityHours = 0;

        public PassiveTreatmentAidEffect()
            : base(Name, false)
        {
        }

        public PassiveTreatmentAidEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPaths = BR.ReadString();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerLevel = BR.ReadInt32();
            _ImmunityHours = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPaths);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerLevel);
            BW.Write(_ImmunityHours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListTreatmentAid.Add(new TreatmentAid(_ActionPaths, _HitPoints, _HitPointsPerLevel, _ImmunityHours));
            return "Treatments do more";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTreatmentAidEffect NewEffect = new PassiveTreatmentAidEffect(Params);
            NewEffect._ActionPaths = _ActionPaths;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerLevel = _HitPointsPerLevel;
            NewEffect._ImmunityHours = _ImmunityHours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTreatmentAidEffect CopyEffect = (PassiveTreatmentAidEffect)Copy;
            _ActionPaths = CopyEffect._ActionPaths;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerLevel = CopyEffect._HitPointsPerLevel;
            _ImmunityHours = CopyEffect._ImmunityHours;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The treatments, as paths under Life Sim/Spells without the extension, separated by |.")]
        [DefaultValue("")]
        public string ActionPaths
        {
            get
            {
                return _ActionPaths;
            }

            set
            {
                _ActionPaths = value;
            }
        }

        [Category("Treatment")]
        [Description("The Hit Points it regains besides when one of them heals it.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Treatment")]
        [Description("The Hit Points it regains besides for each of its levels.")]
        [DefaultValue(0)]
        public int HitPointsPerLevel
        {
            get
            {
                return _HitPointsPerLevel;
            }

            set
            {
                _HitPointsPerLevel = value;
            }
        }

        [Category("Treatment")]
        [Description("The most hours it stays immune to the treatment of one healer. 0 for the usual time.")]
        [DefaultValue(0)]
        public int ImmunityHours
        {
            get
            {
                return _ImmunityHours;
            }

            set
            {
                _ImmunityHours = value;
            }
        }

        #endregion
    }
}
