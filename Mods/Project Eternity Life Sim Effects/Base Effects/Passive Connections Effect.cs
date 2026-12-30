using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows people everywhere: once in a while, someone who isn't a friend does it a favor all the same.
    public sealed class PassiveConnectionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Connections";

        private string _SkillPath = "Society";
        private int _Days = 7;

        public PassiveConnectionsEffect()
            : base(Name, false)
        {
        }

        public PassiveConnectionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _Days = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_Days);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.SetConnections(_SkillPath, _Days);
            return "Connections";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveConnectionsEffect NewEffect = new PassiveConnectionsEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._Days = _Days;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveConnectionsEffect CopyEffect = (PassiveConnectionsEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _Days = CopyEffect._Days;
        }

        #region Properties

        [Category("Connections")]
        [Description("The skill of the check.")]
        [DefaultValue("Society")]
        public string SkillPath
        {
            get
            {
                return _SkillPath;
            }

            set
            {
                _SkillPath = value;
            }
        }

        [Category("Connections")]
        [Description("How many days pass before the character can do it again.")]
        [DefaultValue(7)]
        public int Days
        {
            get
            {
                return _Days;
            }

            set
            {
                _Days = value;
            }
        }

        #endregion
    }
}
