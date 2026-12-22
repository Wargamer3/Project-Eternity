using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature's check has its degree, valid when it is one of the kinds of checks given: an attack roll, a Perception check or a skill check.
    public sealed class CheckKindRequirement : LifeSimRequirement
    {
        private string _Kinds = "Attack|Perception|Skill";

        public CheckKindRequirement()
            : this(null)
        {
        }

        public CheckKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kinds = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Kinds);
        }

        public override bool CanActivatePassive()
        {
            string Kind = Params.SpellCastContext.Trigger.Check.Kind.ToString();
            foreach (string ListedKind in _Kinds.Split('|'))
            {
                if (ListedKind.Trim() == Kind)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckKindRequirement NewRequirement = new CheckKindRequirement(Params);

            NewRequirement._Kinds = _Kinds;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckKindRequirement CopyRequirement = (CheckKindRequirement)Copy;

            _Kinds = CopyRequirement._Kinds;
        }

        #region Properties

        [Category("Check")]
        [Description("The kinds of check, separated by |: Attack, Perception, Skill.")]
        [DefaultValue("Attack|Perception|Skill")]
        public string Kinds
        {
            get
            {
                return _Kinds;
            }
            set
            {
                _Kinds = value;
            }
        }

        #endregion
    }
}
