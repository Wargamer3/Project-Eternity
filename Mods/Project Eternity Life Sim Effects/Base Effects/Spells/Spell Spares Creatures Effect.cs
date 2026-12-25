using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell leaves alone some of the creatures in its area: the allies of its user that it would harm, and the foes that it would heal.
    public sealed class SpellSparesCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spares Creatures";

        private int _MaximumCount = 5;

        public SpellSparesCreaturesEffect()
            : base(Name, false)
        {
        }

        public SpellSparesCreaturesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.SparedCreatureCount = _MaximumCount;
            return "Spares " + _MaximumCount + " creatures";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSparesCreaturesEffect NewEffect = new SpellSparesCreaturesEffect(Params);
            NewEffect._MaximumCount = _MaximumCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSparesCreaturesEffect CopyEffect = (SpellSparesCreaturesEffect)Copy;
            _MaximumCount = CopyEffect._MaximumCount;
        }

        #region Properties

        [Category("Area")]
        [Description("How many creatures the spell can leave alone.")]
        [DefaultValue(5)]
        public int MaximumCount
        {
            get
            {
                return _MaximumCount;
            }

            set
            {
                _MaximumCount = value;
            }
        }

        #endregion
    }
}
