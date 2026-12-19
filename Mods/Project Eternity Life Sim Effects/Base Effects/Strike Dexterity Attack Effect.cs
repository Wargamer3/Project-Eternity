using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeDexterityAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Dexterity Attack";

        public StrikeDexterityAttackEffect()
            : base(Name, false)
        {
        }

        public StrikeDexterityAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (Params.BattleContext.Self.DEX > Roll.AttackAbility)
            {
                Roll.AttackAbility = Params.BattleContext.Self.DEX;
            }

            return "Dexterity on the attack roll";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDexterityAttackEffect NewEffect = new StrikeDexterityAttackEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
