using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Meals laid on the table of the home become better, the poorest first.
    public sealed class SpellImprovesMealsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Improves Meals";

        private int _MealCount = 1;
        private int _MealCountPerHeighten = 0;
        private int _Quality = 4;

        public SpellImprovesMealsEffect()
            : base(Name, false)
        {
        }

        public SpellImprovesMealsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MealCount = BR.ReadInt32();
            _MealCountPerHeighten = BR.ReadInt32();
            _Quality = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MealCount);
            BW.Write(_MealCountPerHeighten);
            BW.Write(_Quality);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int MealCount = _MealCount + _MealCountPerHeighten * Params.SpellCastContext.HeightenSteps;
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellMealCare(MealCount, _Quality));
            return "Improves meals";
        }

        protected override BaseEffect DoCopy()
        {
            SpellImprovesMealsEffect NewEffect = new SpellImprovesMealsEffect(Params);
            NewEffect._MealCount = _MealCount;
            NewEffect._MealCountPerHeighten = _MealCountPerHeighten;
            NewEffect._Quality = _Quality;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImprovesMealsEffect CopyEffect = (SpellImprovesMealsEffect)Copy;
            _MealCount = CopyEffect._MealCount;
            _MealCountPerHeighten = CopyEffect._MealCountPerHeighten;
            _Quality = CopyEffect._Quality;
        }

        #region Properties

        [Category("Needs")]
        [Description("How many meals.")]
        [DefaultValue(1)]
        public int MealCount
        {
            get
            {
                return _MealCount;
            }

            set
            {
                _MealCount = value;
            }
        }

        [Category("Needs")]
        [Description("How many more for each heightening of the spell.")]
        [DefaultValue(0)]
        public int MealCountPerHeighten
        {
            get
            {
                return _MealCountPerHeighten;
            }

            set
            {
                _MealCountPerHeighten = value;
            }
        }

        [Category("Needs")]
        [Description("What they become, from 1 for a plain meal to 5 for a banquet.")]
        [DefaultValue(4)]
        public int Quality
        {
            get
            {
                return _Quality;
            }

            set
            {
                _Quality = value;
            }
        }

        #endregion
    }
}
