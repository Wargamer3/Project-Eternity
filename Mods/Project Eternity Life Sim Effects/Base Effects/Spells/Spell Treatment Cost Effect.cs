using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The treatment costs its user Hit Points each time, which nothing reduces, as one done with its own blood.
    public sealed class SpellTreatmentCostEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Treatment Cost";

        private int _HitPoints = 1;

        public SpellTreatmentCostEffect()
            : base(Name, false)
        {
        }

        public SpellTreatmentCostEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.UserHitPointCost = Math.Max(Params.SpellCastContext.Outcome.Treatment.UserHitPointCost, _HitPoints);
            return "Costs " + _HitPoints + " HP";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTreatmentCostEffect NewEffect = new SpellTreatmentCostEffect(Params);
            NewEffect._HitPoints = _HitPoints;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTreatmentCostEffect CopyEffect = (SpellTreatmentCostEffect)Copy;
            _HitPoints = CopyEffect._HitPoints;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The Hit Points it loses.")]
        [DefaultValue(1)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        #endregion
    }
}
