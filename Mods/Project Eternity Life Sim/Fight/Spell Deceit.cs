namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whom a creature takes for someone else while a spell lasts on it.
    public sealed class SpellDeceit
    {
        public readonly bool HidesSpellUser;
        public readonly bool FriendLooksLikeFoe;
        public readonly bool SpellUserLooksLikeFriend;
        // The friend it takes for a foe. Null for none.
        public PlayerCharacter MistakenFriend;

        public SpellDeceit(bool HidesSpellUser, bool FriendLooksLikeFoe, bool SpellUserLooksLikeFriend)
        {
            this.HidesSpellUser = HidesSpellUser;
            this.FriendLooksLikeFoe = FriendLooksLikeFoe;
            this.SpellUserLooksLikeFriend = SpellUserLooksLikeFriend;
        }

        // The spell starts to last on the creature: the nearest of its friends is the one it doesn't recognize.
        public void Start(PlayerCharacter DeceivedCreature)
        {
            OverworldEncounter Encounter = DeceivedCreature.Combat.CombatEncounter;
            if (!FriendLooksLikeFoe || Encounter == null)
            {
                return;
            }

            float BestDistance = float.MaxValue;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                float Distance = CombatFrame.Distance(DeceivedCreature, Combatant);
                if (Combatant != DeceivedCreature && Combatant.CurrentHP > 0 && Distance < BestDistance && Encounter.Fight.Relations.IsAlly(DeceivedCreature, Combatant))
                {
                    BestDistance = Distance;
                    MistakenFriend = Combatant;
                }
            }
        }

        // True when the creature under the spell doesn't notice the other one at all.
        public static bool IsUnnoticed(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            ActiveSpell DeceivingSpell = Observer.Combat.DeceivingSpell;
            return DeceivingSpell != null && DeceivingSpell.Deceit.HidesSpellUser && DeceivingSpell.SpellUser == Creature;
        }

        public static bool TakesForFoe(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            ActiveSpell DeceivingSpell = Observer.Combat.DeceivingSpell;
            return DeceivingSpell != null && DeceivingSpell.Deceit.MistakenFriend == Creature;
        }

        public static bool TakesForFriend(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            ActiveSpell DeceivingSpell = Observer.Combat.DeceivingSpell;
            return DeceivingSpell != null && DeceivingSpell.Deceit.SpellUserLooksLikeFriend && DeceivingSpell.SpellUser == Creature;
        }
    }
}
