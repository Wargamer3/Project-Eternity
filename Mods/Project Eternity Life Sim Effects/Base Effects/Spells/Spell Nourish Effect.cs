using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target gets the nourishment of a meal, as conjured food: its hunger goes down and it recovers as after eating.
    public sealed class SpellNourishEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Nourish";

        private int _HungerRelief = 40;

        public SpellNourishEffect()
            : base(Name, false)
        {
        }

        public SpellNourishEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HungerRelief = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HungerRelief);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.HungerRelief = _HungerRelief;
            return "Nourishes " + _HungerRelief;
        }

        protected override BaseEffect DoCopy()
        {
            SpellNourishEffect NewEffect = new SpellNourishEffect(Params);
            NewEffect._HungerRelief = _HungerRelief;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNourishEffect CopyEffect = (SpellNourishEffect)Copy;
            _HungerRelief = CopyEffect._HungerRelief;
        }

        #region Properties

        [Category("Needs")]
        [Description("How much hunger the meal takes away: 40 for a full meal.")]
        [DefaultValue(40)]
        public int HungerRelief
        {
            get
            {
                return _HungerRelief;
            }
            set
            {
                _HungerRelief = value;
            }
        }

        #endregion
    }
}
