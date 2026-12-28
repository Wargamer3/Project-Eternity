using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, the d20 of its rolls never counts for less, or never for more, than a number, as for one whose fate is decreed. Added at the
    // Spell Cast moment.
    public sealed class SpellLimitsRollsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Limits Rolls";

        private string _Rolls = "Attack,Perception,Save,Skill";
        private int _LowestNatural = 1;
        private int _HighestNatural = 20;

        public SpellLimitsRollsEffect()
            : base(Name, false)
        {
        }

        public SpellLimitsRollsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
            _LowestNatural = BR.ReadInt32();
            _HighestNatural = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
            BW.Write(_LowestNatural);
            BW.Write(_HighestNatural);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.LastingSpell.ListRollLimit.Add(new SpellRollLimit(_Rolls, _LowestNatural, _HighestNatural));
            return "Limits " + _Rolls;
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellLimitsRollsEffect NewEffect = new SpellLimitsRollsEffect(Params);
            NewEffect._Rolls = _Rolls;
            NewEffect._LowestNatural = _LowestNatural;
            NewEffect._HighestNatural = _HighestNatural;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLimitsRollsEffect CopyEffect = (SpellLimitsRollsEffect)Copy;
            _Rolls = CopyEffect._Rolls;
            _LowestNatural = CopyEffect._LowestNatural;
            _HighestNatural = CopyEffect._HighestNatural;
        }

        #region Properties

        [Category("Roll")]
        [Description("The rolls it counts for, separated by commas. Attack: the Strikes. Spell Attack, Perception, Save for all of them, Skill for all of them, or a save or a skill by its name.")]
        [DefaultValue("Attack,Perception,Save,Skill")]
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

        [Category("Roll")]
        [Description("A lower d20 counts as this number. 1 for no such limit.")]
        [DefaultValue(1)]
        public int LowestNatural
        {
            get
            {
                return _LowestNatural;
            }

            set
            {
                _LowestNatural = value;
            }
        }

        [Category("Roll")]
        [Description("A higher d20 counts as this number. 20 for no such limit.")]
        [DefaultValue(20)]
        public int HighestNatural
        {
            get
            {
                return _HighestNatural;
            }

            set
            {
                _HighestNatural = value;
            }
        }

        #endregion
    }
}
