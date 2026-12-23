using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The item bonus of a potency rune to the attack roll. The highest of the weapon and of the effects counts. Runs at the Before Strike Roll moment.
    public sealed class StrikeItemBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Item Bonus";

        private int _Bonus = 1;

        public StrikeItemBonusEffect()
            : base(Name, false)
        {
        }

        public StrikeItemBonusEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaisePotency(_Bonus);
            return "Item bonus +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeItemBonusEffect NewEffect = new StrikeItemBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeItemBonusEffect CopyEffect = (StrikeItemBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Rune")]
        [Description("Item bonus to the attack roll.")]
        [DefaultValue(1)]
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
