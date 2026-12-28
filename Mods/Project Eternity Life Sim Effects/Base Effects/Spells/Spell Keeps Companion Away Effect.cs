using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion the spell is cast at is out of the world while the spell lasts, as in a small space of its own, and comes back beside its master once it ends. Added at
    // the Spell Cast moment.
    public sealed class SpellKeepsCompanionAwayEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Companion Away";

        public SpellKeepsCompanionAwayEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsCompanionAwayEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.KeepsCompanionAway = true;
            return "Keeps the companion away";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellKeepsCompanionAwayEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
