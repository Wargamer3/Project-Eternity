using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attacker has the critical specialization effect of its weapon and uses it, in its usual form, in its greater one, or in any.
    public sealed class StrikeCriticalSpecializationRequirement : LifeSimRequirement
    {
        public enum Strengths { Any, Normal, Increased }

        private Strengths _Strength = Strengths.Any;

        public StrikeCriticalSpecializationRequirement()
            : this(null)
        {
        }

        public StrikeCriticalSpecializationRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Critical Specialization", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Strength = (Strengths)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Strength);
        }

        public override bool CanActivatePassive()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;

            return Roll.UsesCriticalSpecialization() && (_Strength == Strengths.Any || Roll.CriticalSpecializationIncreased == (_Strength == Strengths.Increased));
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeCriticalSpecializationRequirement NewRequirement = new StrikeCriticalSpecializationRequirement(Params);

            NewRequirement._Strength = _Strength;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeCriticalSpecializationRequirement CopyRequirement = (StrikeCriticalSpecializationRequirement)Copy;

            _Strength = CopyRequirement._Strength;
        }

        #region Properties

        [Category("Strike")]
        [Description("Form of the effect: Normal, Increased as with a grievous weapon, or Any.")]
        [DefaultValue(Strengths.Any)]
        public Strengths Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        #endregion
    }
}
