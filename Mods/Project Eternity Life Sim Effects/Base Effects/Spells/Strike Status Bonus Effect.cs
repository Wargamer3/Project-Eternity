using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A status bonus to the attack roll of the Strike, as one made as a reaction an ally foresaw. Runs at the Before Strike Roll moment.
    public sealed class StrikeStatusBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Status Bonus";

        private int _Bonus = 1;

        public StrikeStatusBonusEffect()
            : base(Name, false)
        {
        }

        public StrikeStatusBonusEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseStatusBonus(_Bonus);
            return "Status bonus " + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeStatusBonusEffect NewEffect = new StrikeStatusBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeStatusBonusEffect CopyEffect = (StrikeStatusBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Strike")]
        [Description("The status bonus. Only the best status bonus applies to the roll.")]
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
