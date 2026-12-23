using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A roll the creature the spell affects failed gains a status bonus after the fact when that improves its degree, which ends the spell. Added at the Spell Cast moment.
    public sealed class SpellNudgesFailedRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Nudges Failed Roll";

        private string _Rolls = "Attack,Skill,Save";
        private int _Bonus = 1;

        public SpellNudgesFailedRollEffect()
            : base(Name, false)
        {
        }

        public SpellNudgesFailedRollEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.NudgedRolls = _Rolls;
            Params.SpellCastContext.LastingSpell.RollNudge = _Bonus;
            return "Failed roll nudged";
        }

        protected override BaseEffect DoCopy()
        {
            SpellNudgesFailedRollEffect NewEffect = new SpellNudgesFailedRollEffect(Params);
            NewEffect._Rolls = _Rolls;
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNudgesFailedRollEffect CopyEffect = (SpellNudgesFailedRollEffect)Copy;
            _Rolls = CopyEffect._Rolls;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Roll")]
        [Description("The rolls it can change, separated by commas.")]
        [DefaultValue("Attack,Skill,Save")]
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
        [Description("The status bonus.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }
            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
