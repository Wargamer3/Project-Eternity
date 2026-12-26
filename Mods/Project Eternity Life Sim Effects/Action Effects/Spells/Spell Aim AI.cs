namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On which weapon and where the AI casts the spell of the capability it activates: at the section of a barrier the activation is used on, for a spell that can target one, as a
    // wall of force it disintegrates; otherwise where it places the barrier the spell raises or its several areas, along the lines it draws, or as it is.
    public static class SpellAimAI
    {
        public static CastableSpell CreateAimedAI(LifeSimCharacterParams Params, CastableSpell SpellToCast)
        {
            if (Params.ActivationContext.TargetSection != null && SpellToCast.CanTargetBarrierSection(SpellToCast.CastSpell.MaxActions))
            {
                return SpellToCast.CreateAtSection(Params.ActivationContext.TargetSection);
            }

            int ActionsSpent = SpellToCast.CastSpell.MinActions;
            if (SpellToCast.NeedsWeapon(ActionsSpent))
            {
                SpellToCast = CreateOnAIWeapon(Params, SpellToCast, ActionsSpent);
            }

            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionsSpent, null);
            if (SpellCastContext.AnchorLineCount > 0)
            {
                return SpellLineAI.CreateDrawnAI(Params.Owner, SpellToCast, ActionsSpent, SpellCastContext.AnchorLineCount, SpellCastContext.AnchorLineFeet);
            }

            if (SpellCastContext.AreaCount > 1)
            {
                return SpellAreaAI.CreatePlacedAI(Params.Owner, SpellToCast, ActionsSpent, Params.ActivationContext.Target);
            }

            if (Params.Owner.Combat.CombatEncounter != null && Params.Owner.Combat.CombatEncounter.RealTime && Params.ActivationContext.Target != null
                && SpellToCast.CanAimAtPoint(ActionsSpent) && SpellCastContext.Defense != Spell.Defenses.None)
            {
                return SpellAreaAI.CreateSparingAI(Params.Owner, SpellToCast, SpellCastContext, ActionsSpent, Params.ActivationContext.Target);
            }

            return BarrierPlacementAI.CreatePlacedAI(Params.Owner, SpellToCast, Params.ActivationContext.Target);
        }

        // The spell on the weapon its holder strikes with, or on another it has when the spell can't be cast on that one: the holder is the target of the activation for
        // a spell cast on the weapon of its target, or else the spell user. The spell without a weapon, which can't be cast, when neither can take it.
        private static CastableSpell CreateOnAIWeapon(LifeSimCharacterParams Params, CastableSpell SpellToCast, int ActionsSpent)
        {
            PlayerCharacter WeaponHolder = Params.Owner;
            if (SpellToCast.TargetsWeaponHolder(ActionsSpent))
            {
                WeaponHolder = Params.ActivationContext.Target;
            }

            EnchantedWeapon AIWeapon = null;
            foreach (EnchantedWeapon WeaponChoice in SpellToCast.GetWeaponChoices(Params.Owner.Combat.CombatEncounter.Fight, ActionsSpent))
            {
                if (WeaponChoice.Holder == WeaponHolder && (AIWeapon == null || WeaponChoice.IsUsedBy(OverworldEncounter.GetEncounterStrikeWeapon(WeaponHolder))))
                {
                    AIWeapon = WeaponChoice;
                }
            }

            if (AIWeapon == null)
            {
                return SpellToCast;
            }

            return SpellToCast.CreateOnWeapon(AIWeapon);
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
