using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the d20 of the Strike rolled at least the number, whatever the modifiers, as a natural 20.
    public sealed class StrikeNaturalRollRequirement : LifeSimRequirement
    {
        private int _MinimumNatural = 20;

        public StrikeNaturalRollRequirement()
            : this(null)
        {
        }

        public StrikeNaturalRollRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Natural Roll", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumNatural = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumNatural);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Natural >= _MinimumNatural;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeNaturalRollRequirement NewRequirement = new StrikeNaturalRollRequirement(Params);

            NewRequirement._MinimumNatural = _MinimumNatural;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeNaturalRollRequirement CopyRequirement = (StrikeNaturalRollRequirement)Copy;

            _MinimumNatural = CopyRequirement._MinimumNatural;
        }

        #region Properties

        [Category("Strike")]
        [Description("The lowest number on the d20 that is valid.")]
        [DefaultValue(20)]
        public int MinimumNatural
        {
            get
            {
                return _MinimumNatural;
            }
            set
            {
                _MinimumNatural = value;
            }
        }

        #endregion
    }
}
