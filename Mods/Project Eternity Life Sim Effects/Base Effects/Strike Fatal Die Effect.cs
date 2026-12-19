using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeFatalDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Fatal Die";

        private int _DiceFaces = 12;

        public StrikeFatalDieEffect()
            : base(Name, false)
        {
        }

        public StrikeFatalDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (_DiceFaces > Roll.DiceFaces)
            {
                Roll.DiceFaces = _DiceFaces;
            }

            if (_DiceFaces > Roll.AdditionalCriticalDieFaces)
            {
                Roll.AdditionalCriticalDieFaces = _DiceFaces;
            }

            return "Fatal d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeFatalDieEffect NewEffect = new StrikeFatalDieEffect(Params);

            NewEffect._DiceFaces = _DiceFaces;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeFatalDieEffect CopyEffect = (StrikeFatalDieEffect)Copy;

            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Strike")]
        [Description("Faces the weapon damage dice take, and faces of the die added to the damage.")]
        [DefaultValue(12)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
