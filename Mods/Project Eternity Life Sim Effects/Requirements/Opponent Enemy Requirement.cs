using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is the character's enemy, whatever its Hit Points, as a foe that just fell to 0. Opponent Hostile leaves out a creature at 0 Hit Points.
    public sealed class OpponentEnemyRequirement : LifeSimRequirement
    {
        public OpponentEnemyRequirement()
            : this(null)
        {
        }

        public OpponentEnemyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Enemy", Params)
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

            return Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Opponent, Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentEnemyRequirement NewRequirement = new OpponentEnemyRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
