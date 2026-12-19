using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeWithinDistanceRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 30;

        public StrikeWithinDistanceRequirement()
            : this(null)
        {
        }

        public StrikeWithinDistanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Within Distance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Distance <= _DistanceFeet * PracticeMath.FeetToMeters * PracticeMath.UnitsPerMeter;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWithinDistanceRequirement NewRequirement = new StrikeWithinDistanceRequirement(Params);

            NewRequirement._DistanceFeet = _DistanceFeet;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWithinDistanceRequirement CopyRequirement = (StrikeWithinDistanceRequirement)Copy;

            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Strike")]
        [Description("Longest distance to the target, in feet, at which the requirement is valid.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
