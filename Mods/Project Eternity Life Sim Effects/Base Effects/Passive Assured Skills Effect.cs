using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is sure of the skills it took a feat for: it can use them without rolling, for 10 and its proficiency bonus alone.
    public sealed class PassiveAssuredSkillsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Assured Skills";

        private string _FeatPath = "";

        public PassiveAssuredSkillsEffect()
            : base(Name, false)
        {
        }

        public PassiveAssuredSkillsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SkilledCharacter = Params.BattleContext.Self;
            foreach (string SkillPath in SkilledCharacter.GetFeatSubjects(_FeatPath))
            {
                SkilledCharacter.Combat.AssuredChecks.Add(SkillPath);
            }

            return "Sure of its skills";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAssuredSkillsEffect NewEffect = new PassiveAssuredSkillsEffect(Params);
            NewEffect._FeatPath = _FeatPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAssuredSkillsEffect CopyEffect = (PassiveAssuredSkillsEffect)Copy;
            _FeatPath = CopyEffect._FeatPath;
        }

        #region Properties

        [Category("Skill")]
        [Description("Path of the feat whose subjects are the skills, under Life Sim/Feats, without the extension.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }

            set
            {
                _FeatPath = value;
            }
        }

        #endregion
    }
}
