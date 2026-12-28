using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for a creature it affects once the creature made that many of the rolls, as a library one opens a few times. Added at the Spell Cast moment.
    public sealed class SpellLastsForSeveralRollsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts For Several Rolls";

        private string _Rolls = "Attack";
        private int _Count = 2;

        public SpellLastsForSeveralRollsEffect()
            : base(Name, false)
        {
        }

        public SpellLastsForSeveralRollsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
            _Count = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
            BW.Write(_Count);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.EndsAfterRolls = _Rolls;
            Params.SpellCastContext.LastingSpell.RollsLeft = _Count;
            return "Lasts for " + _Count + " rolls";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastsForSeveralRollsEffect NewEffect = new SpellLastsForSeveralRollsEffect(Params);
            NewEffect._Rolls = _Rolls;
            NewEffect._Count = _Count;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLastsForSeveralRollsEffect CopyEffect = (SpellLastsForSeveralRollsEffect)Copy;
            _Rolls = CopyEffect._Rolls;
            _Count = CopyEffect._Count;
        }

        #region Properties

        [Category("Effects")]
        [Description("The rolls, separated by commas: Attack, Perception, Save, Skill, a skill by its name, or a skill followed by Recall Knowledge.")]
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

        [Category("Effects")]
        [Description("How many of them.")]
        [DefaultValue(2)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
