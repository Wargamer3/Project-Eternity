using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Finished A Move moment, valid when the move ended nearer to a creature the user of the spell named as it cast it (Spell Names Creature).
    public sealed class MovedCloserToNamedCreatureRequirement : LifeSimRequirement
    {
        public MovedCloserToNamedCreatureRequirement()
            : this(null)
        {
        }

        public MovedCloserToNamedCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Moved Closer To Named Creature", Params)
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
            foreach (PlayerCharacter NamedCreature in Params.SpellCastContext.LastingSpell.Naming.ListCreature)
            {
                if (Params.BattleContext.FinishedMove.EndedCloserTo(NamedCreature))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new MovedCloserToNamedCreatureRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
