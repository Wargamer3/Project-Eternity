using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike ignores the highest resistance of the target that something gets through, as one to physical damage except silver. Runs at the Before Strike Damage moment.
    public sealed class StrikeIgnoresExceptedResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Excepted Resistance";

        public StrikeIgnoresExceptedResistanceEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresExceptedResistanceEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Target = Params.BattleContext.Opponent;
            if (Target == null)
            {
                return "No target";
            }

            DamageResistance HighestResistance = null;
            foreach (DamageResistance HeldResistance in Target.Combat.GetResistances())
            {
                if (HeldResistance.Exceptions.Length > 0 && (HighestResistance == null || HeldResistance.Amount > HighestResistance.Amount))
                {
                    HighestResistance = HeldResistance;
                }
            }

            if (HighestResistance == null)
            {
                return "No such resistance";
            }

            Params.BattleContext.Roll.PassResistance(HighestResistance);
            return "Ignores the resistance to " + HighestResistance.DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresExceptedResistanceEffect NewEffect = new StrikeIgnoresExceptedResistanceEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
