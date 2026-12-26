using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character learns spells from writings fast.
    public sealed class PassiveSpellStudyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Spell Study";

        private int _Minutes = 10;
        private bool _ImprovesSuccess = true;
        private int _RetryDays = 7;

        public PassiveSpellStudyEffect()
            : base(Name, false)
        {
        }

        public PassiveSpellStudyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Minutes = BR.ReadInt32();
            _ImprovesSuccess = BR.ReadBoolean();
            _RetryDays = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Minutes);
            BW.Write(_ImprovesSuccess);
            BW.Write(_RetryDays);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.StudyMinutes = _Minutes;
            Combat.ImprovesStudySuccess = _ImprovesSuccess;
            Combat.StudyRetryDays = _RetryDays;
            return "Learns spells in " + _Minutes + " minutes";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSpellStudyEffect NewEffect = new PassiveSpellStudyEffect(Params);
            NewEffect._Minutes = _Minutes;
            NewEffect._ImprovesSuccess = _ImprovesSuccess;
            NewEffect._RetryDays = _RetryDays;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSpellStudyEffect CopyEffect = (PassiveSpellStudyEffect)Copy;
            _Minutes = CopyEffect._Minutes;
            _ImprovesSuccess = CopyEffect._ImprovesSuccess;
            _RetryDays = CopyEffect._RetryDays;
        }

        #region Properties

        [Category("Study")]
        [Description("How long learning a spell takes, whatever its rank.")]
        [DefaultValue(10)]
        public int Minutes
        {
            get
            {
                return _Minutes;
            }

            set
            {
                _Minutes = value;
            }
        }

        [Category("Study")]
        [Description("A success to learn a spell is a critical one.")]
        [DefaultValue(true)]
        public bool ImprovesSuccess
        {
            get
            {
                return _ImprovesSuccess;
            }

            set
            {
                _ImprovesSuccess = value;
            }
        }

        [Category("Study")]
        [Description("After so many days it can try again a spell it failed to learn. 0 for the next level only.")]
        [DefaultValue(7)]
        public int RetryDays
        {
            get
            {
                return _RetryDays;
            }

            set
            {
                _RetryDays = value;
            }
        }

        #endregion
    }
}
