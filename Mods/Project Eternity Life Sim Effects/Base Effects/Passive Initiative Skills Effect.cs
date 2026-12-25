using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature can roll these skills for initiative instead of Perception, when they are as good. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveInitiativeSkillsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Initiative Skills";

        private string _SkillNames = "Stealth";

        public PassiveInitiativeSkillsEffect()
            : base(Name, false)
        {
        }

        public PassiveInitiativeSkillsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListInitiativeSkill.AddRange(_SkillNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Initiative with " + _SkillNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveInitiativeSkillsEffect NewEffect = new PassiveInitiativeSkillsEffect(Params);
            NewEffect._SkillNames = _SkillNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveInitiativeSkillsEffect CopyEffect = (PassiveInitiativeSkillsEffect)Copy;
            _SkillNames = CopyEffect._SkillNames;
        }

        #region Properties

        [Category("Initiative")]
        [Description("The names of the skills, separated by |, such as Stealth.")]
        [DefaultValue("Stealth")]
        public string SkillNames
        {
            get
            {
                return _SkillNames;
            }
            set
            {
                _SkillNames = value;
            }
        }

        #endregion
    }
}
