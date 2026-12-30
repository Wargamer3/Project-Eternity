namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EncounterManeuver
    {
        public readonly bool NeedsTarget;
        public readonly bool CanTargetNonHostile;
        public readonly bool CanTargetSelf;
        public readonly bool ProvokesMovementReactions;
        // The maneuver casts a spell, whose cast has its own manipulate action (EncounterSpellCast).
        public readonly bool CastsSpell;
        // The maneuver targets a corpse, as a spell that raises a ghost from it.
        public readonly bool TargetsCorpse;
        // The maneuver helps a friend that fell too, as a healing or first aid.
        public readonly bool HelpsFallen;
        // The maneuver can target a friend that died too, as a spell that brings it back to life.
        public readonly bool RaisesDead;
        // Its start doesn't tell the other creatures where its user is: each Strike and each move it makes does, but for those that keep it unseen, as a Step.
        public readonly bool IsRevealedByItsParts;
        // What the gesture of the maneuver is chosen by (ManeuverNames). Null for one that shows by itself, as a Strike or a spell, or not at all.
        public readonly string ManeuverName;

        protected EncounterManeuver(bool NeedsTarget)
            : this(NeedsTarget, false)
        {
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile)
            : this(NeedsTarget, CanTargetNonHostile, false)
        {
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile, bool ProvokesMovementReactions, bool CanTargetSelf = false)
        {
            this.NeedsTarget = NeedsTarget;
            this.CanTargetNonHostile = CanTargetNonHostile;
            this.CanTargetSelf = CanTargetSelf;
            this.ProvokesMovementReactions = ProvokesMovementReactions;
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile, bool CastsSpell, bool CanTargetSelf, bool TargetsCorpse, bool HelpsFallen,
            bool RaisesDead, bool IsRevealedByItsParts)
            : this(NeedsTarget, CanTargetNonHostile, false, CanTargetSelf)
        {
            this.CastsSpell = CastsSpell;
            this.TargetsCorpse = TargetsCorpse;
            this.HelpsFallen = HelpsFallen;
            this.RaisesDead = RaisesDead;
            this.IsRevealedByItsParts = IsRevealedByItsParts;
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile, bool ProvokesMovementReactions, bool CanTargetSelf, string ManeuverName)
            : this(NeedsTarget, CanTargetNonHostile, ProvokesMovementReactions, CanTargetSelf)
        {
            this.ManeuverName = ManeuverName;
        }

        // True when the maneuver leaves its user as hidden as it is.
        public virtual bool KeepsUserHidden(PlayerCharacter Target)
        {
            return false;
        }

        // What the AI expects it to take from the hostile target, in average damage, less what its failure would cost the character (AIActionPreview.ExpectedWeakening). 0 for one that
        // isn't made to weaken.
        public virtual int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return 0;
        }

        public abstract bool CanUse(PlayerCharacter Character);
        public abstract bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target);
        public abstract void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural);
    }
}
