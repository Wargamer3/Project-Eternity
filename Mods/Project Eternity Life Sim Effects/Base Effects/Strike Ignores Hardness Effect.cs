using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the Strike ignores a part of the Hardness of the thing it hits, as a wall. The highest amount is kept. Runs at the Before Strike Damage moment.
    public sealed class StrikeIgnoresHardnessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Hardness";

        private int _Hardness = 5;

        public StrikeIgnoresHardnessEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresHardnessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hardness = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Hardness);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.RaiseIgnoredObjectHardness(_Hardness);
            return "Ignores " + _Hardness + " Hardness";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresHardnessEffect NewEffect = new StrikeIgnoresHardnessEffect(Params);
            NewEffect._Hardness = _Hardness;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoresHardnessEffect CopyEffect = (StrikeIgnoresHardnessEffect)Copy;
            _Hardness = CopyEffect._Hardness;
        }

        #region Properties

        [Category("Hardness")]
        [Description("How much of the Hardness is ignored.")]
        [DefaultValue(5)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        #endregion
    }
}
