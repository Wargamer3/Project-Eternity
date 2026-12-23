using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for a creature it affects once the creature made one of the rolls, as guidance for one attack.
    public sealed class SpellLastsForNextRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts For Next Roll";

        private string _Rolls = "Attack";

        public SpellLastsForNextRollEffect()
            : base(Name, false)
        {
        }

        public SpellLastsForNextRollEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsAfterRolls = _Rolls;
            return "Lasts for the next " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastsForNextRollEffect NewEffect = new SpellLastsForNextRollEffect(Params);
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLastsForNextRollEffect CopyEffect = (SpellLastsForNextRollEffect)Copy;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Roll")]
        [Description("The rolls that end it, separated by commas: Attack, Spell Attack, Perception, Save, Skill, or a save or a skill by its name.")]
        [DefaultValue("Attack")]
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
