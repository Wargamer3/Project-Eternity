using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A status bonus to the damage of the Strike, as the weight of a creature that grew. Runs at the Before Strike Damage moment.
    public sealed class StrikeStatusDamageBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Status Damage Bonus";

        private int _Bonus = 2;

        public StrikeStatusDamageBonusEffect()
            : base(Name, false)
        {
        }

        public StrikeStatusDamageBonusEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.RaiseStatusDamageBonus(_Bonus);
            return "Status bonus to damage +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeStatusDamageBonusEffect NewEffect = new StrikeStatusDamageBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeStatusDamageBonusEffect CopyEffect = (StrikeStatusDamageBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Damage")]
        [Description("The status bonus to damage.")]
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
