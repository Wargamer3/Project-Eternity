using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Everything that burns on the creatures the spell reaches goes out, as a torch or a lantern.
    public sealed class SpellSnuffsFiresEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Snuffs Fires";

        public SpellSnuffsFiresEffect()
            : base(Name, false)
        {
        }

        public SpellSnuffsFiresEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.SnuffsFires = true;
            return "Snuffs fires";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSnuffsFiresEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
