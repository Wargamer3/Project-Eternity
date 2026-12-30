using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects roll with mythic proficiency: their proficiency bonus is 10 plus their level. With Spell Lasts For Next Roll, for one roll only.
    // Added at the Spell Cast moment.
    public sealed class SpellMythicProficiencyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Mythic Proficiency";

        private string _Rolls = "Perception";

        public SpellMythicProficiencyEffect()
            : base(Name, false)
        {
        }

        public SpellMythicProficiencyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.MythicRolls = _Rolls;
            return "Mythic " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            SpellMythicProficiencyEffect NewEffect = new SpellMythicProficiencyEffect(Params);
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMythicProficiencyEffect CopyEffect = (SpellMythicProficiencyEffect)Copy;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Rolls")]
        [Description("The rolls it counts for, separated by commas: Attack, Spell Attack, Perception, Save for all of them, Skill for all of them, or a save or a skill by its name.")]
        [DefaultValue("Perception")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }

            set
            {
                _Rolls = value;
            }
        }

        #endregion
    }
}
