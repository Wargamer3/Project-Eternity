using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // As a spell is cast, valid when it is an attack or has a save, which those it is cast at defend against.
    public sealed class TriggeringSpellDefendedRequirement : LifeSimRequirement
    {
        public TriggeringSpellDefendedRequirement()
            : this(null)
        {
        }

        public TriggeringSpellDefendedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Defended", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            TriggeringSpell SeenSpell = Params.SpellCastContext.Trigger.Spell;
            return SeenSpell.CastSpell.Defense != Spell.Defenses.None;
        }

        public override BaseSkillRequirement Copy()
        {
            return new TriggeringSpellDefendedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
