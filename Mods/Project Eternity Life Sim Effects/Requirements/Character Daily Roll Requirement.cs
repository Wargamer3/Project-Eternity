using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when what the day decides at random for the character is one of the results, as the energy its blood resists that day.
    public sealed class CharacterDailyRollRequirement : LifeSimRequirement
    {
        private string _RollName = "";
        private int _Result = 1;
        private int _ResultCount = 3;

        public CharacterDailyRollRequirement()
            : this(null)
        {
        }

        public CharacterDailyRollRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Daily Roll", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RollName = BR.ReadString();
            _Result = BR.ReadInt32();
            _ResultCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_RollName);
            BW.Write(_Result);
            BW.Write(_ResultCount);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            return DailyRoll.GetResult(Self.Name + _RollName, Self.SimHour, _ResultCount) == _Result;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterDailyRollRequirement NewRequirement = new CharacterDailyRollRequirement(Params);
            NewRequirement._RollName = _RollName;
            NewRequirement._Result = _Result;
            NewRequirement._ResultCount = _ResultCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterDailyRollRequirement CopyRequirement = (CharacterDailyRollRequirement)Copy;
            _RollName = CopyRequirement._RollName;
            _Result = CopyRequirement._Result;
            _ResultCount = CopyRequirement._ResultCount;
        }

        #region Properties

        [Category("Day")]
        [Description("The name of what is decided. Two abilities with the same name agree.")]
        [DefaultValue("")]
        public string RollName
        {
            get
            {
                return _RollName;
            }

            set
            {
                _RollName = value;
            }
        }

        [Category("Day")]
        [Description("The result, from 1.")]
        [DefaultValue(1)]
        public int Result
        {
            get
            {
                return _Result;
            }

            set
            {
                _Result = value;
            }
        }

        [Category("Day")]
        [Description("How many results there are, each as likely.")]
        [DefaultValue(3)]
        public int ResultCount
        {
            get
            {
                return _ResultCount;
            }

            set
            {
                _ResultCount = value;
            }
        }

        #endregion
    }
}
