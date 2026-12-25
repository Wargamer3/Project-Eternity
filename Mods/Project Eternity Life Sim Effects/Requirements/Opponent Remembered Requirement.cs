using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character remembers its opponent for something it did (Life Sim Remember Opponent), or doesn't when Excluded is true.
    public sealed class OpponentRememberedRequirement : LifeSimRequirement
    {
        private string _MemoryName = "";
        private bool _Excluded = false;

        public OpponentRememberedRequirement()
            : this(null)
        {
        }

        public OpponentRememberedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Remembered", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Witness = Params.BattleContext.Self;
            return Witness.Combat.RememberedCreatures.Remembers(_MemoryName, Params.BattleContext.Opponent, Witness.SimHour) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentRememberedRequirement NewRequirement = new OpponentRememberedRequirement(Params);
            NewRequirement._MemoryName = _MemoryName;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentRememberedRequirement CopyRequirement = (OpponentRememberedRequirement)Copy;
            _MemoryName = CopyRequirement._MemoryName;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Memory")]
        [Description("Name of what the opponent did, the same as in Life Sim Remember Opponent.")]
        [DefaultValue("")]
        public string MemoryName
        {
            get
            {
                return _MemoryName;
            }
            set
            {
                _MemoryName = value;
            }
        }

        [Category("Memory")]
        [Description("True for a character that doesn't remember its opponent for it.")]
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
