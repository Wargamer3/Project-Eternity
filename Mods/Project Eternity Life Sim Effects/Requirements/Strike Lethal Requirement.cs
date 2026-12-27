using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a Strike that can kill: with an attack that isn't nonlethal, or with one that takes the penalty for it.
    public sealed class StrikeLethalRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public StrikeLethalRequirement()
            : this(null)
        {
        }

        public StrikeLethalRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Lethal", Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            bool IsLethal = !Roll.NonlethalStrike || Roll.UseLethalDamage;
            return IsLethal != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeLethalRequirement NewRequirement = new StrikeLethalRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeLethalRequirement CopyRequirement = (StrikeLethalRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
        [Description("True for the nonlethal Strikes instead.")]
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
