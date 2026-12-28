using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when a barrier of the spell stands between the attacker and the creature it attacks, as a dome of light it shoots through.
    public sealed class AttackCrossesSpellBarrierRequirement : LifeSimRequirement
    {
        public AttackCrossesSpellBarrierRequirement()
            : this(null)
        {
        }

        public AttackCrossesSpellBarrierRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Attack Crosses Spell Barrier", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            LifeSimBattleContext BattleContext = Params.BattleContext;
            if (BattleContext.ThreatenedCreature == null)
            {
                return false;
            }

            foreach (SpellBarrier StandingBarrier in Params.SpellCastContext.LastingSpell.ListBarrier)
            {
                Vector3 From = StandingBarrier.ToBarrierFrame(BattleContext.Opponent.Position, CombatFrame.FrameOf(BattleContext.Opponent)) + SpellBarrier.LineRise;
                Vector3 To = StandingBarrier.ToBarrierFrame(BattleContext.ThreatenedCreature.Position, CombatFrame.FrameOf(BattleContext.ThreatenedCreature)) + SpellBarrier.LineRise;
                if (StandingBarrier.GetCrossedSection(From, To) != null)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new AttackCrossesSpellBarrierRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
