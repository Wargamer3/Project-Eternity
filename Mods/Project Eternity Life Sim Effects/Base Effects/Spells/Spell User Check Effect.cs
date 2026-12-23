using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user makes a Perception check against each foe the cast reaches, as to foresee its moves. The degree gives what the spell gives on a result, and the Spell Save
    // Result requirement reads it while the spell lasts. For a spell without a defense, added at the Spell Cast moment.
    public sealed class SpellUserCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Check";

        private string _SaveName = "Will";
        private string _SkillProficiency = "";
        private bool _FailureSucceeds = false;

        public SpellUserCheckEffect()
            : base(Name, false)
        {
        }

        public SpellUserCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveName = BR.ReadString();
            _SkillProficiency = BR.ReadString();
            _FailureSucceeds = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SaveName);
            BW.Write(_SkillProficiency);
            BW.Write(_FailureSucceeds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck = new SpellUserCheck(_SaveName, _SkillProficiency, _FailureSucceeds);
            return "Perception check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserCheckEffect NewEffect = new SpellUserCheckEffect(Params);
            NewEffect._SaveName = _SaveName;
            NewEffect._SkillProficiency = _SkillProficiency;
            NewEffect._FailureSucceeds = _FailureSucceeds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserCheckEffect CopyEffect = (SpellUserCheckEffect)Copy;
            _SaveName = CopyEffect._SaveName;
            _SkillProficiency = CopyEffect._SkillProficiency;
            _FailureSucceeds = CopyEffect._FailureSucceeds;
        }

        #region Properties

        [Category("Difficulty")]
        [Description("The save whose DC the check is against.")]
        [DefaultValue("Will")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }
            set
            {
                _SaveName = value;
            }
        }

        [Category("Difficulty")]
        [Description("The proficiency of the skill whose DC counts instead when it is higher, as Deception. Empty for none.")]
        [DefaultValue("")]
        public string SkillProficiency
        {
            get
            {
                return _SkillProficiency;
            }
            set
            {
                _SkillProficiency = value;
            }
        }

        [Category("Result")]
        [Description("A failure gives what a success does, but not a critical failure.")]
        [DefaultValue(false)]
        public bool FailureSucceeds
        {
            get
            {
                return _FailureSucceeds;
            }
            set
            {
                _FailureSucceeds = value;
            }
        }

        #endregion
    }
}
