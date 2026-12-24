using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move and the last Strike the spell has its user make are toward another creature than the enemy it stands beside as the cast starts, when there is only one, as
    // it springs away from a foe to strike the next. Runs at the Spell Cast moment, after the move and the Strike.
    public sealed class SpellLeavesFoeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leaves Foe";

        public SpellLeavesFoeEffect()
            : base(Name, false)
        {
        }

        public SpellLeavesFoeEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter LeftCreature = GetOnlyAdjacentEnemy(SpellCastContext.LastingSpell.SpellUser);
            if (SpellCastContext.ListGrantedMove.Count > 0)
            {
                SpellCastContext.ListGrantedMove[SpellCastContext.ListGrantedMove.Count - 1].LeftCreature = LeftCreature;
            }

            if (SpellCastContext.ListStrike.Count > 0)
            {
                SpellCastContext.ListStrike[SpellCastContext.ListStrike.Count - 1].LeftCreature = LeftCreature;
            }

            return "Leaves a foe for another";
        }

        // Null when no enemy is adjacent, or when several are: leaving one of them for another is enough then.
        private static PlayerCharacter GetOnlyAdjacentEnemy(PlayerCharacter SpellUser)
        {
            PlayerCharacter OnlyEnemy = null;
            foreach (PlayerCharacter AdjacentEnemy in CharacterNearEnemyRequirement.GetEnemiesWithin(SpellUser, 5))
            {
                if (OnlyEnemy != null)
                {
                    return null;
                }

                OnlyEnemy = AdjacentEnemy;
            }

            return OnlyEnemy;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLeavesFoeEffect NewEffect = new SpellLeavesFoeEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
