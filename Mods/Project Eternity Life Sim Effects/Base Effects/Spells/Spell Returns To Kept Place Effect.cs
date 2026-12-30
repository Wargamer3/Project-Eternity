using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action is back at once in the place the spell that grants the action keeps, unless it is too far or something is there.
    public sealed class SpellReturnsToKeptPlaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Returns To Kept Place";

        private int _RangeFeet = 500;

        public SpellReturnsToKeptPlaceEffect()
            : base(Name, false)
        {
        }

        public SpellReturnsToKeptPlaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellKeptPlaceReturnFollowUp(_RangeFeet));
            return "Goes back to a place";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReturnsToKeptPlaceEffect NewEffect = new SpellReturnsToKeptPlaceEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellReturnsToKeptPlaceEffect CopyEffect = (SpellReturnsToKeptPlaceEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Move")]
        [Description("How far from that place its user can be, in feet.")]
        [DefaultValue(500)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
