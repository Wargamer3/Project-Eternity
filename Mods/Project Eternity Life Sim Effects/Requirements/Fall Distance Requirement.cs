using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature lands from a fall, valid when it fell more than the distance.
    public sealed class FallDistanceRequirement : LifeSimRequirement
    {
        private int _MoreThanFeet = 10;

        public FallDistanceRequirement()
            : this(null)
        {
        }

        public FallDistanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Fall Distance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MoreThanFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MoreThanFeet);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.Trigger.Landing.FallFeet > _MoreThanFeet;
        }

        public override BaseSkillRequirement Copy()
        {
            FallDistanceRequirement NewRequirement = new FallDistanceRequirement(Params);

            NewRequirement._MoreThanFeet = _MoreThanFeet;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            FallDistanceRequirement CopyRequirement = (FallDistanceRequirement)Copy;

            _MoreThanFeet = CopyRequirement._MoreThanFeet;
        }

        #region Properties

        [Category("Fall")]
        [Description("The distance in feet the creature must have fallen more than.")]
        [DefaultValue(10)]
        public int MoreThanFeet
        {
            get
            {
                return _MoreThanFeet;
            }
            set
            {
                _MoreThanFeet = value;
            }
        }

        #endregion
    }
}
