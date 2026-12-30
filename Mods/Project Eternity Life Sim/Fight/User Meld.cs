namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell is merged with the creature the spell affects: it goes where that creature goes, nobody sees nor targets it, and a condition says what it can still do.
    // It comes out beside the creature when the spell ends, which it does once the creature falls or is no longer transformed by another effect.
    public sealed class UserMeld
    {
        private readonly string ConditionName;
        private ActiveCondition HeldCondition;

        public UserMeld(string ConditionName)
        {
            this.ConditionName = ConditionName;
        }

        public void Start(ActiveSpell MeldingSpell, PlayerCharacter Host)
        {
            PlayerCharacter SpellUser = MeldingSpell.SpellUser;
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = ConditionName;
            HeldCondition = SpellUser.Combat.AddIndependentCondition(GivenCondition, SpellUser);
            SpellUser.Combat.HiddenFromBattle = true;
            FollowHost(SpellUser, Host);
        }

        public void End(ActiveSpell EndedSpell, PlayerCharacter Host)
        {
            PlayerCharacter SpellUser = EndedSpell.SpellUser;
            SpellUser.Combat.EndCondition(HeldCondition);
            SpellUser.Combat.HiddenFromBattle = false;
            OverworldEncounter Encounter = Host.Combat.CombatEncounter;
            if (Encounter != null && SpellUser.Combat.CombatEncounter == Encounter)
            {
                Encounter.Fight.Spells.BringBeside(Host, SpellUser);
            }
        }

        // Each merged creature goes along with the other one, and leaves it when it falls or takes its own shape again.
        public static void Follow(Skirmish Fight)
        {
            for (int B = Fight.Bodies.Count - 1; B >= 0; B--)
            {
                PlayerCharacter Combatant = Fight.Bodies[B];
                foreach (ActiveSpell OwnSpell in Combatant.ActiveSpells.GetCastSpells())
                {
                    if (OwnSpell.Meld == null || OwnSpell.ListAffected.Count == 0)
                    {
                        continue;
                    }

                    PlayerCharacter Host = OwnSpell.ListAffected[0];
                    if (Combatant.CurrentHP <= 0 || Host.CurrentHP <= 0 || Host.ActiveSpells.GetPolymorphSpell() == null)
                    {
                        Combatant.ActiveSpells.EndSpell(OwnSpell);
                    }
                    else
                    {
                        FollowHost(Combatant, Host);
                    }
                }
            }
        }

        private static void FollowHost(PlayerCharacter SpellUser, PlayerCharacter Host)
        {
            SpellUser.Movement.PlaceAt(CombatFrame.PointForCreature(SpellUser, Host.Position, CombatFrame.FrameOf(Host)));
        }
    }
}
