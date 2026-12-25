using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The counteract check of the action is an Athletics check that has the attack trait, as a hold that forces a beast back into its own shape. Runs at the Spell Cast
    // moment.
    public sealed class SpellCounteractAthleticsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract Athletics";

        public SpellCounteractAthleticsEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractAthleticsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Counteract.IsAthleticsAttack = true;
            return "Athletics check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractAthleticsEffect NewEffect = new SpellCounteractAthleticsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
