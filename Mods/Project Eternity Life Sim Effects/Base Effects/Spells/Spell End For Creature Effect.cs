using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell stops affecting the creature of the moment, such as one that leaves the emanation of shared invisibility; it lasts for the others.
    // Used at a moment of a lasting spell, such as Spell Zone Leave.
    public sealed class SpellEndForCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell End For Creature";

        public SpellEndForCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellEndForCreatureEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter AffectedCreature = Params.SpellCastContext.Target;
            if (LastingSpell.ListAffected.Contains(AffectedCreature) || LastingSpell.ListConditionBearer.Contains(AffectedCreature))
            {
                LastingSpell.SpellUser.ActiveSpells.EndForCreature(LastingSpell, AffectedCreature);
            }

            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellEndForCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
