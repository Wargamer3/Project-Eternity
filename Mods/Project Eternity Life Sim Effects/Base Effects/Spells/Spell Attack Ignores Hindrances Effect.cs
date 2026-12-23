using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the attack rolls of the creatures it affects ignore circumstance penalties and the flat checks against concealed or hidden creatures.
    public sealed class SpellAttackIgnoresHindrancesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Ignores Hindrances";

        public SpellAttackIgnoresHindrancesEffect()
            : base(Name, false)
        {
        }

        public SpellAttackIgnoresHindrancesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.IgnoresAttackHindrances = true;
            return "Attacks ignore hindrances";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAttackIgnoresHindrancesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
