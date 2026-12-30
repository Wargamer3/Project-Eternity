using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lets go the one it keeps for its user, who casts it on itself, and ends. For a skill that acts as a reaction while the spell lasts, as with the Life Sim
    // Took Damage requirement.
    public sealed class SpellCastsCompanionSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Casts Companion Spell";

        public SpellCastsCompanionSpellEffect()
            : base(Name, false)
        {
        }

        public SpellCastsCompanionSpellEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellCompanionCastFollowUp());
            Params.SpellCastContext.ActsOnReactor = true;
            return "Casts the kept spell";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCastsCompanionSpellEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
