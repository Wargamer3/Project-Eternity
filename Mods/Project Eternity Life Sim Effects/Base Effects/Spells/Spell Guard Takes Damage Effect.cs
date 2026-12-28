using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The guardian the spell made takes the first part of the damage the protected creature would take. Runs at the Would Take Damage moment, for a creature the guardian
    // stands beside.
    public sealed class SpellGuardTakesDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Guard Takes Damage";

        public SpellGuardTakesDamageEffect()
            : base(Name, false)
        {
        }

        public SpellGuardTakesDamageEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter ProtectedCreature = Params.BattleContext.ThreatenedCreature;
            int TotalDamage = 0;
            foreach (int TypeDamage in Params.DamageContext.DicDamageByType.Values)
            {
                TotalDamage += TypeDamage;
            }

            int AbsorbedDamage = LastingSpell.Guard.Absorb(TotalDamage);
            Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(ProtectedCreature, "All", AbsorbedDamage));
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddAction(LastingSpell.CastSpell.Name).AddText(" takes ").AddNumber(AbsorbedDamage).AddText(" damage for ").AddCombatant(ProtectedCreature).AddText("."));
            if (LastingSpell.Guard.HitPoints <= 0)
            {
                PlayerCharacter Destroyer = Params.DamageContext.Source;
                if (Destroyer != null && LastingSpell.SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellGuardDestroyedRequirementName))
                {
                    Skirmish Fight = Params.BattleContext.Fight;
                    LastingSpell.SourceCastableSpell.ApplyMoment(Fight, LastingSpell, Destroyer, LifeSimRequirement.SpellGuardDestroyedRequirementName, true);
                }

                LastingSpell.SpellUser.ActiveSpells.EndSpell(LastingSpell);
            }

            return "The guardian takes " + AbsorbedDamage;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellGuardTakesDamageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
