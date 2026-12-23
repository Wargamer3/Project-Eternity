using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has an affliction of one of the types, as a creature with a disease.
    public sealed class OpponentAfflictionRequirement : LifeSimRequirement
    {
        private string _AfflictionTypes = "Disease";
        private bool _Excluded = false;

        public OpponentAfflictionRequirement()
            : this(null)
        {
        }

        public OpponentAfflictionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Affliction", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            bool HasAffliction = Params.BattleContext.Opponent.Afflictions.GetAfflictions(_AfflictionTypes).Count > 0;
            return HasAffliction != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAfflictionRequirement NewRequirement = new OpponentAfflictionRequirement(Params);
            NewRequirement._AfflictionTypes = _AfflictionTypes;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentAfflictionRequirement CopyRequirement = (OpponentAfflictionRequirement)Copy;
            _AfflictionTypes = CopyRequirement._AfflictionTypes;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Disease")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }
            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Opponent")]
        [Description("True when the opponent must not be so.")]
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
