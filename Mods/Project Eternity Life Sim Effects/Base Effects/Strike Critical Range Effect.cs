using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A hit with this natural roll or a higher one is a critical hit, as with a keen blade. Runs at the Before Strike Roll moment.
    public sealed class StrikeCriticalRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Critical Range";

        private int _Natural = 19;

        public StrikeCriticalRangeEffect()
            : base(Name, false)
        {
        }

        public StrikeCriticalRangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Natural = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Natural);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.CriticalNatural = Math.Min(Roll.CriticalNatural, _Natural);
            return "Critical on a natural " + _Natural;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCriticalRangeEffect NewEffect = new StrikeCriticalRangeEffect(Params);
            NewEffect._Natural = _Natural;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCriticalRangeEffect CopyEffect = (StrikeCriticalRangeEffect)Copy;
            _Natural = CopyEffect._Natural;
        }

        #region Properties

        [Category("Critical Hit")]
        [Description("The lowest natural roll with which a hit is a critical hit.")]
        [DefaultValue(19)]
        public int Natural
        {
            get
            {
                return _Natural;
            }
            set
            {
                _Natural = value;
            }
        }

        #endregion
    }
}
