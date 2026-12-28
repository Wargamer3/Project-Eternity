using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The failed check gets a status bonus and keeps its roll, when that changes its result: no reaction is spent otherwise. Runs at the Own Roll Fails and Ally Roll Fails
    // moments.
    public sealed class OwnRollStatusBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Own Roll Status Bonus";

        private int _Bonus = 2;

        public OwnRollStatusBonusEffect()
            : base(Name, false)
        {
        }

        public OwnRollStatusBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.DefensiveRollContext.StatusBonus = _Bonus;
            return "+" + _Bonus + " status";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            OwnRollStatusBonusEffect NewEffect = new OwnRollStatusBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OwnRollStatusBonusEffect CopyEffect = (OwnRollStatusBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Effects")]
        [Description("The status bonus.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
