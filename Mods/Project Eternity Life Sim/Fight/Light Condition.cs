using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A condition the creatures a spell affects have only where the light is strong enough, as a body of shadow in the sun. It comes back as soon as they stand there again.
    public sealed class LightCondition
    {
        private readonly string ConditionName;
        private readonly int Value;
        private readonly EncounterLight.LightLevels Light;
        private readonly Dictionary<PlayerCharacter, ActiveCondition> DicConditionByCreature;

        public LightCondition(string ConditionName, int Value, EncounterLight.LightLevels Light)
        {
            this.ConditionName = ConditionName;
            this.Value = Value;
            this.Light = Light;
            DicConditionByCreature = new Dictionary<PlayerCharacter, ActiveCondition>();
        }

        // The creatures of the fight gain and lose these conditions with the light they stand in.
        public static void Follow(Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                foreach (ActiveSpell AffectingSpell in Combatant.ActiveSpells.GetAffectingSpells())
                {
                    foreach (LightCondition GivenCondition in AffectingSpell.ListLightCondition)
                    {
                        GivenCondition.Update(Fight, AffectingSpell, Combatant);
                    }
                }
            }
        }

        private void Update(Skirmish Fight, ActiveSpell GivingSpell, PlayerCharacter Creature)
        {
            if (!IsLitEnough(Fight, Creature))
            {
                End(Creature);
                return;
            }

            ActiveCondition HeldCondition;
            if (DicConditionByCreature.TryGetValue(Creature, out HeldCondition) && Creature.Combat.Conditions.Contains(HeldCondition))
            {
                return;
            }

            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = ConditionName;
            GivenCondition.Value = Value;
            DicConditionByCreature[Creature] = Creature.Combat.AddIndependentCondition(GivenCondition, GivingSpell.SpellUser);
        }

        // True where the creature stands in enough light to have the condition.
        public bool IsLitEnough(Skirmish Fight, PlayerCharacter Creature)
        {
            return EncounterLight.GetLightLevel(Fight, Creature) >= Light;
        }

        public void End(PlayerCharacter Creature)
        {
            ActiveCondition HeldCondition;
            if (DicConditionByCreature.TryGetValue(Creature, out HeldCondition))
            {
                Creature.Combat.EndCondition(HeldCondition);
                DicConditionByCreature.Remove(Creature);
            }
        }
    }
}
