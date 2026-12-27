using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A curse on the spells that affect a creature: each one that comes to affect it hurts it for a time, and that harm wears the spells out.
    public sealed class SpellPunishment
    {
        private readonly string ConditionName;
        private readonly int DiceFaces;
        private readonly string DamageType;

        public SpellPunishment(string ConditionName, int DiceFaces, string DamageType)
        {
            this.ConditionName = ConditionName;
            this.DiceFaces = DiceFaces;
            this.DamageType = DamageType;
        }

        // A spell with a duration comes to affect the creature.
        public static void PunishNewSpell(PlayerCharacter Creature, ActiveSpell NewSpell)
        {
            if (NewSpell.RoundsLeft <= 0)
            {
                return;
            }

            foreach (ActiveSpell CursingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                SpellPunishment Punishment = CursingSpell.Punishment;
                if (Punishment == null || CursingSpell == NewSpell)
                {
                    continue;
                }

                ActiveCondition Curse = Creature.Combat.FindCondition(Punishment.ConditionName);
                if (Curse != null)
                {
                    DamagePacket SurgeDamage = new DamagePacket();
                    SurgeDamage.Type = Punishment.DamageType;
                    SurgeDamage.When = "Persistent";
                    SurgeDamage.Count = Curse.Value;
                    SurgeDamage.Faces = Punishment.DiceFaces;
                    SurgeDamage.IsMagical = true;
                    SurgeDamage.IsSpellDamage = true;
                    LifeSimCombatOperations.AddPersistentDamage(Creature, SurgeDamage, CursingSpell.SpellUser);
                }
            }
        }

        // The persistent damage hurt the creature: the other spells on it last one round less.
        public static void WearSpells(PlayerCharacter Creature, DamagePacket PersistentDamage)
        {
            List<ActiveSpell> ListAffectingSpell = Creature.ActiveSpells.GetAffectingSpells();
            foreach (ActiveSpell CursingSpell in ListAffectingSpell)
            {
                if (CursingSpell.Punishment == null || CursingSpell.Punishment.DamageType != PersistentDamage.Type)
                {
                    continue;
                }

                foreach (ActiveSpell WornSpell in ListAffectingSpell)
                {
                    // A spell with one round left ends as that round does.
                    if (WornSpell.Punishment == null && WornSpell.RoundsLeft > 1 && WornSpell.RoundsLeft < int.MaxValue)
                    {
                        WornSpell.RoundsLeft--;
                    }
                }
            }
        }
    }
}
