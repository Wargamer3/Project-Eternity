namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the AI casts the spell of the capability it activates: at the section of a barrier the activation is used on, for a spell that can target one, as a
    // wall of force it disintegrates; otherwise where it places the barrier the spell raises, or as it is.
    public static class SpellAimAI
    {
        public static CastableSpell CreateAimedAI(LifeSimCharacterParams Params, CastableSpell SpellToCast)
        {
            if (Params.ActivationContext.TargetSection != null && SpellToCast.CanTargetBarrierSection(SpellToCast.CastSpell.MaxActions))
            {
                return SpellToCast.CreateAtSection(Params.ActivationContext.TargetSection);
            }

            return BarrierPlacementAI.CreatePlacedAI(Params.Owner, SpellToCast, Params.ActivationContext.Target);
        }

        // The creature the AI casts the spell at: the target of the activation, or the corpse nearest to it for a spell cast at a corpse. Null when it reaches none.
        public static PlayerCharacter GetTargetAI(LifeSimCharacterParams Params, CastableSpell SpellToCast, int ActionsSpent)
        {
            PlayerCharacter AimTarget = Params.ActivationContext.Target;
            if (AimTarget == null || !SpellToCast.TargetsCorpse(ActionsSpent))
            {
                return AimTarget;
            }

            Skirmish Fight = Params.Owner.Combat.CombatEncounter.Fight;
            PlayerCharacter NearestCorpse = null;
            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body.Combat.Dead && SpellToCast.CanTarget(Fight, Body, ActionsSpent)
                    && (NearestCorpse == null || CombatFrame.Distance(Body, AimTarget) < CombatFrame.Distance(NearestCorpse, AimTarget)))
                {
                    NearestCorpse = Body;
                }
            }

            return NearestCorpse;
        }
    }
}
