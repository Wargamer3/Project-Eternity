using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user regains as many Hit Points as the level of the creature it damaged. Runs at the Spell User Dealt Damage moment.
    public sealed class SpellUserRegainsDamagedCreatureLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Regains Damaged Creature Level";

        public SpellUserRegainsDamagedCreatureLevelEffect()
            : base(Name, false)
        {
        }

        public SpellUserRegainsDamagedCreatureLevelEffect(LifeSimCharacterParams Params)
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
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter SpellUser = Params.SpellCastContext.LastingSpell.SpellUser;
            CombatLogLine OpeningLine = new CombatLogLine().AddAction(Params.SpellCastContext.LastingSpell.CastSpell.Name).AddText(" heals ").AddCombatant(SpellUser).AddText(".");
            BattleContext.Fight.Spells.CastHeal(SpellUser, OpeningLine, BattleContext.ThreatenedCreature.Level,
                new HealingSource(Params.SpellCastContext.LastingSpell, new List<string>(), Params.SpellCastContext.DifficultyClass));
            return "Regains the creature's level";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellUserRegainsDamagedCreatureLevelEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
