using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strikes of the user of the spell deal lethal damage for its duration, even with a nonlethal weapon or attack.
    public sealed class SpellLethalStrikesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lethal Strikes";

        public SpellLethalStrikesEffect()
            : base(Name, false)
        {
        }

        public SpellLethalStrikesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.ForcesLethalStrikes = true;
            return "Lethal strikes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLethalStrikesEffect NewEffect = new SpellLethalStrikesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
