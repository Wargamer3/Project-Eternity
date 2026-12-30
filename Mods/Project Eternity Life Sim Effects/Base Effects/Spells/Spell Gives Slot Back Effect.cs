using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches can cast again the strongest spell it spent a slot for today, of a rank or lower, and regains Focus Points as if it Refocused. Added
    // at the Spell Cast moment.
    public sealed class SpellGivesSlotBackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Slot Back";

        private int _MaximumRank = 6;
        private bool _Refocuses = true;

        public SpellGivesSlotBackEffect()
            : base(Name, false)
        {
        }

        public SpellGivesSlotBackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumRank = BR.ReadInt32();
            _Refocuses = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumRank);
            BW.Write(_Refocuses);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellSlotGiftFollowUp(_MaximumRank, _Refocuses));
            return "Gives a slot back";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivesSlotBackEffect NewEffect = new SpellGivesSlotBackEffect(Params);
            NewEffect._MaximumRank = _MaximumRank;
            NewEffect._Refocuses = _Refocuses;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivesSlotBackEffect CopyEffect = (SpellGivesSlotBackEffect)Copy;
            _MaximumRank = CopyEffect._MaximumRank;
            _Refocuses = CopyEffect._Refocuses;
        }

        #region Properties

        [Category("Slot")]
        [Description("The highest rank of the slot.")]
        [DefaultValue(6)]
        public int MaximumRank
        {
            get
            {
                return _MaximumRank;
            }

            set
            {
                _MaximumRank = value;
            }
        }

        [Category("Focus")]
        [Description("True when the creature also regains Focus Points as if it Refocused.")]
        [DefaultValue(true)]
        public bool Refocuses
        {
            get
            {
                return _Refocuses;
            }

            set
            {
                _Refocuses = value;
            }
        }

        #endregion
    }
}
