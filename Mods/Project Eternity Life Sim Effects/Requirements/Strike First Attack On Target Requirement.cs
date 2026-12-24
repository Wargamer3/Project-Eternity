using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacker hasn't attacked the target of its Strike before since its turn started, with a Strike, a spell or a maneuver such as a Trip.
    public sealed class StrikeFirstAttackOnTargetRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public StrikeFirstAttackOnTargetRequirement()
            : this(null)
        {
        }

        public StrikeFirstAttackOnTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike First Attack On Target", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.IsFirstAttackOnTarget != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeFirstAttackOnTargetRequirement NewRequirement = new StrikeFirstAttackOnTargetRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeFirstAttackOnTargetRequirement CopyRequirement = (StrikeFirstAttackOnTargetRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
        [Description("True for a target it attacked already instead.")]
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

        #endregion
    }
}
