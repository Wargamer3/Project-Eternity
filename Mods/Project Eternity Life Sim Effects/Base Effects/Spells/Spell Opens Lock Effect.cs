using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell works on a lock near its user: it opens a door another spell shut, or eases the lock of a dungeon gate and tries it with Thievery at once.
    public sealed class SpellOpensLockEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Opens Lock";

        private int _Bonus = 4;

        public SpellOpensLockEffect()
            : base(Name, false)
        {
        }

        public SpellOpensLockEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellLockOpening(_Bonus));
            return "Opens a lock";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOpensLockEffect NewEffect = new SpellOpensLockEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOpensLockEffect CopyEffect = (SpellOpensLockEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Lock")]
        [Description("What it adds to every check that opens the lock of the gate from then on.")]
        [DefaultValue(4)]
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
