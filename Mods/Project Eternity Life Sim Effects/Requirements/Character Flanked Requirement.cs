using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a foe of the character flanks it, whichever it is.
    public sealed class CharacterFlankedRequirement : LifeSimRequirement
    {
        public CharacterFlankedRequirement()
            : this(null)
        {
        }

        public CharacterFlankedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Flanked", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Self.Combat.CombatEncounter == null)
            {
                return false;
            }

            Skirmish Fight = Self.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Self && Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Self, Combatant) && Fight.IsFlanked(Self, Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterFlankedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
