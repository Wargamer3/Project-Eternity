using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the character remembers the opponent under a name, or another creature of the same kind, as one that knows how to fight them all.
    public sealed class OpponentKindRememberedRequirement : LifeSimRequirement
    {
        private string _MemoryName = "";

        public OpponentKindRememberedRequirement()
            : this(null)
        {
        }

        public OpponentKindRememberedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Kind Remembered", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Witness = Params.BattleContext.Self;
            return Witness.Combat.RememberedCreatures.RemembersKind(_MemoryName, Params.BattleContext.Opponent, Witness.SimHour);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentKindRememberedRequirement NewRequirement = new OpponentKindRememberedRequirement(Params);
            NewRequirement._MemoryName = _MemoryName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentKindRememberedRequirement CopyRequirement = (OpponentKindRememberedRequirement)Copy;
            _MemoryName = CopyRequirement._MemoryName;
        }

        #region Properties

        [Category("Creature")]
        [Description("The name of the memory, as Remember Opponent gives it.")]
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

        #endregion
    }
}
