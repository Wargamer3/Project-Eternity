using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action the spell grants its user is also that of the creatures the spell affects, as a hand laid on a beacon of life. It can be used a number of times in all.
    // Goes after Life Sim Spell Grants Action.
    public sealed class SpellSharesGrantedActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Granted Action";

        private int _MaximumUses = 4;
        private bool _OncePerRound = true;

        public SpellSharesGrantedActionEffect()
            : base(Name, false)
        {
        }

        public SpellSharesGrantedActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumUses = BR.ReadInt32();
            _OncePerRound = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumUses);
            BW.Write(_OncePerRound);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.SharedGrant = new SharedGrantedAction(_MaximumUses, _OncePerRound);
            return "Shares its action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSharesGrantedActionEffect NewEffect = new SpellSharesGrantedActionEffect(Params);
            NewEffect._MaximumUses = _MaximumUses;
            NewEffect._OncePerRound = _OncePerRound;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSharesGrantedActionEffect CopyEffect = (SpellSharesGrantedActionEffect)Copy;
            _MaximumUses = CopyEffect._MaximumUses;
            _OncePerRound = CopyEffect._OncePerRound;
        }

        #region Properties

        [Category("Granted Action")]
        [Description("How many times it is used before the spell ends. 0 for no end.")]
        [DefaultValue(4)]
        public int MaximumUses
        {
            get
            {
                return _MaximumUses;
            }

            set
            {
                _MaximumUses = value;
            }
        }

        [Category("Granted Action")]
        [Description("True for a single use each round, whoever makes it.")]
        [DefaultValue(true)]
        public bool OncePerRound
        {
            get
            {
                return _OncePerRound;
            }

            set
            {
                _OncePerRound = value;
            }
        }

        #endregion
    }
}
