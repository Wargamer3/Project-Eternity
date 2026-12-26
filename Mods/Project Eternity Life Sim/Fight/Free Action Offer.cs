using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action a character can use for free on one creature right after what offered it, as the study of a foe its weapon has just wounded. The offer closes once the
    // character does anything else.
    public sealed class FreeActionOffer
    {
        public readonly string CapabilityPath;
        public readonly PlayerCharacter Target;
        // They count for the check of the action. An item bonus only counts over the one the character has for that check.
        public readonly int ItemBonus;
        public readonly int CircumstanceBonus;
        // The offer is the rest of the last action, as the second question of a critical success: it needs no check and isn't an action of its own.
        public readonly bool ContinuesLastAction;
        // How many questions the rest of the last action has. 0 for an action offered for free.
        public readonly int QuestionsLeft;
        // Starts once the offer is used. Null for an offer without one.
        private readonly AbilityCooldown Cooldown;

        public FreeActionOffer(string CapabilityPath, PlayerCharacter Target, int ItemBonus, int CircumstanceBonus, AbilityCooldown Cooldown)
        {
            this.CapabilityPath = CapabilityPath;
            this.Target = Target;
            this.ItemBonus = ItemBonus;
            this.CircumstanceBonus = CircumstanceBonus;
            this.Cooldown = Cooldown;
            ContinuesLastAction = false;
        }

        // The rest of the last action.
        public FreeActionOffer(string CapabilityPath, PlayerCharacter Target)
            : this(CapabilityPath, Target, 1)
        {
        }

        // The rest of the last action, for a character that can ask several questions with it.
        public FreeActionOffer(string CapabilityPath, PlayerCharacter Target, int QuestionsLeft)
        {
            this.QuestionsLeft = QuestionsLeft;
            this.CapabilityPath = CapabilityPath;
            this.Target = Target;
            ItemBonus = 0;
            CircumstanceBonus = 0;
            Cooldown = null;
            ContinuesLastAction = true;
        }

        // The character has the offer from now on, and its player reads it.
        public void Open(Skirmish Fight, PlayerCharacter ActionUser)
        {
            ActionUser.Combat.OfferFreeAction(this);
            if (!ActionUser.AI.AIControlled)
            {
                Fight.ReportLearned(ActionUser, new CombatLogLine().AddCombatant(ActionUser).AddText(" can use ").AddAction(Path.GetFileName(CapabilityPath)).AddText(" on ")
                    .AddCombatant(Target).AddText(" for free."));
            }
        }

        public void StartCooldown(PlayerCharacter ActionUser)
        {
            if (Cooldown != null)
            {
                Cooldown.Start(ActionUser);
            }
        }
    }
}
