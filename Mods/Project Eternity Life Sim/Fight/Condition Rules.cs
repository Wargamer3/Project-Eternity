using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rules the content of a creature's conditions gives beyond penalties: the capabilities they forbid, the flat checks before some actions,
    // the behavior that takes the creature's turns, how a hostile action, a night's rest, an Interact action or the end of another condition ends them,
    // the Hit Points drained, the weaknesses they give, the hostile actions and penalties against the creature that gave them, and the dying value at which the creature dies.
    public static class ConditionRules
    {
        // The flags of conditions that change how the creature can arrest a fall: against the DC of the effect that gave the condition, not at all, or with doubled damage.
        public const string FallArrestAgainstSourceFlag = "FallArrestAgainstSource";
        public const string NoFallArrestFlag = "NoFallArrest";
        // The flag of a condition that keeps the creature on the ground: it can't Fly nor Leap.
        public const string CannotLeaveGroundFlag = "CannotLeaveGround";
        // The flag of a condition that makes every ground difficult terrain for the creature, as perpetually poor footing.
        public const string DifficultGroundFlag = "DifficultGround";
        // The clock of a condition that lasts until its bearer moves from where it stood when it got it, as feet bound in stone.
        public const string MoveClock = "Move";
        public const string DoubledFallDamageFlag = "DoubledFallDamage";
        // An action spent at recovering from the condition succeeds without a roll, as stuffed sickness that goes away when the creature tries.
        public const string AutomaticActionRecoveryFlag = "AutomaticActionRecovery";
        // An Interact action lowers the condition by 1 instead of ending it, as coral scraped off piece by piece.
        public const string InteractionLowersValueFlag = "InteractionLowersValue";
        // The creature becomes sickened, at the condition's value, each time it damages the creature that gave the condition, as a patron's warning.
        public const string SickenedOnDamagingSourceFlag = "SickenedOnDamagingSource";
        // A creature dispersed into air: it can't be attacked or targeted, it doesn't take up space, and its auras and emanations are suppressed.
        public const string UntargetableFlag = "Untargetable";
        // The creature can't use a hostile action against anybody, as one a spell calms.
        public const string PeacefulFlag = "Peaceful";
        public const string TakesNoSpaceFlag = "TakesNoSpace";
        public const string SuppressesEmanationsFlag = "SuppressesEmanations";
        // The creature isn't off-guard to the condition's source, as eyes that steal an attacker's power.
        public const string NotOffGuardToSourceFlag = "NotOffGuardToSource";
        // The creature trusts no one: it treats no other creature as its ally, but isn't hostile to its friends for that.
        public const string TrustsNoOneFlag = "TrustsNoOne";
        // The creature makes no sound: it can't cast a spell that doesn't have the subtle trait.
        public const string SilencedFlag = "Silenced";
        // Followed by a tradition, as Divine: the creature can't cast the spells of that tradition.
        public const string CannotCastFlag = "CannotCast";
        // The creature's frightened value doesn't go down while one of its allies is within 10 feet.
        public const string FearsAlliesFlag = "FearsAllies";
        // An Interact action at ending the condition can be used only once per round.
        public const string InteractionOncePerRoundFlag = "InteractionOncePerRound";
        // The creature can't be undetected, only hidden, as one that can't stop humming.
        public const string NeverUndetectedFlag = "NeverUndetected";
        // The next creature other than the source of the condition to attack the bearer has a circumstance bonus to its attack roll, the value of the condition, which then ends.
        public const string HelpsNextAttackerFlag = "HelpsNextAttacker";
        // The condition ends once the bearer is out of the reach of the empty hand of its source, as one a hand keeps off balance.
        public const string EndsOutOfSourceHandReachFlag = "EndsOutOfSourceHandReach";
        // The frightened value of the creature can't go below 1.
        public const string KeepsFrightenedFlag = "KeepsFrightened";
        private const string FrightenedName = "Frightened";
        private const float FearedAllyFeet = 10f;
        // The creature can't be flanked, is off-guard to the source of the condition, or gets nothing from flanking it.
        public const string NeverFlankedFlag = "NeverFlanked";
        public const string OffGuardToSourceFlag = "OffGuardToSource";
        // The creature is off-guard to every creature but the source of the condition, as one that watches it stumble.
        public const string OffGuardToOthersFlag = "OffGuardToOthers";
        public const string CannotFlankSourceFlag = "CannotFlankSource";
        // The creature flanks every enemy within its reach without an ally, as one whose shadow dances around them.
        public const string FlanksAloneFlag = "FlanksAlone";
        // The creature flanks nobody, nor helps its allies flank.
        public const string CannotFlankFlag = "CannotFlank";
        // A raised shield and a cover lower than greater give the creature no bonus to Armor Class.
        public const string ExposedDefenseFlag = "ExposedDefense";
        // The condition ends after the next attack of its source against the creature.
        public const string EndsAfterSourceAttackFlag = "EndsAfterSourceAttack";
        // The condition ends after the next attack of another creature than its source against the creature.
        public const string EndsAfterOtherAttackFlag = "EndsAfterOtherAttack";
        // The condition ends after the next attack of its bearer, if its own duration didn't end it before.
        public const string EndsAfterOwnAttackFlag = "EndsAfterOwnAttack";
        // The condition lasts for one action of the creature, the first of its turn, as a moment of confusion.
        public const string EndsAfterOwnActionFlag = "EndsAfterOwnAction";
        // Time doesn't pass for the creature: its other conditions, its afflictions, its persistent damage and its own spells wait.
        public const string OutOfTimeFlag = "OutOfTime";
        // The creature is a statue for good: nobody fights it anymore, and it is lost with its side.
        public const string TurnedToStoneFlag = "TurnedToStone";
        // No status or circumstance bonus counts for the creature, as one lost in its grief.
        public const string NoBonusesFlag = "NoBonuses";
        // The allies of the creature don't see it, as one a spell isolates, or don't perceive it at all.
        public const string UnseenByAlliesFlag = "UnseenByAllies";
        public const string UnknownToAlliesFlag = "UnknownToAllies";
        // A creature that succeeds at a check to Seek critically succeeds.
        public const string SeeksCriticallyFlag = "SeeksCritically";
        // The creature uses martial weapons with its proficiency in simple ones, when it is better.
        public const string MartialAsSimpleFlag = "MartialAsSimple";
        // The creature Escapes without a check, except from a spell of a higher rank than the one that gave it the condition.
        public const string EscapesFreelyFlag = "EscapesFreely";
        // The creature can't Strike, as one without a solid shape.
        public const string CannotStrikeFlag = "CannotStrike";
        // The creature can't Stand, as one that is held down.
        public const string CannotStandFlag = "CannotStand";
        // The creature uses no action but those the condition leaves allowed, and doesn't move, as one turned into a cannon. A Strike has its own flag (CannotStrike).
        public const string OnlyAllowedActionsFlag = "OnlyAllowedActions";
        // The source of the condition sees the creature through its invisibility, as one whose mark only it can see.
        public const string SeenBySourceFlag = "SeenBySource";
        // The creature sees the source of the condition through its invisibility, as the one a hunter lets see it.
        public const string SeesSourceFlag = "SeesSource";
        // Nothing lets another creature see through its invisibility, neither a spell nor a revealing light.
        public const string NeverRevealedFlag = "NeverRevealed";
        // The creature is concealed in a way that shows where it is: it can't Hide or Sneak with that.
        public const string ObviousLocationFlag = "ObviousLocation";
        // The Strikes of the creature are nonlethal and make nothing bleed.
        public const string HarmlessStrikesFlag = "HarmlessStrikes";
        // The actions that work at ending the condition are concentrate ones instead of Interact ones, as warding off an omen.
        public const string EndsWithConcentrationFlag = "EndsWithConcentration";
        // The creature doesn't treat the other creatures under the same condition from the same spell as allies.
        public const string DistrustsSharersFlag = "DistrustsSharers";
        // The creature that gave the condition makes the decisions of this one (ControlledCreature).
        public const string ControlledBySourceFlag = "ControlledBySource";
        // It only reaches the creatures with a condition of this flag from the same spell, and only they reach it (FightIsolation).
        public const string IsolatedFlag = "Isolated";

        private static readonly PlayerCharacter.CharacterStats[] ArrayAttribute = { PlayerCharacter.CharacterStats.STR, PlayerCharacter.CharacterStats.DEX, PlayerCharacter.CharacterStats.CON,
            PlayerCharacter.CharacterStats.INT, PlayerCharacter.CharacterStats.WIS, PlayerCharacter.CharacterStats.CHA };

        public static bool DisablesCapability(PlayerCharacter Creature, CharacterCapability Capability)
        {
            List<string> ListActionTrait = Creature.Combat.AddedActionTraits.GetTraitsWith(Capability);
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.DisablesCapability(Capability, ListActionTrait) && !Creature.ActiveSpells.LiftsRestrictionsOf(HeldCondition.Name))
                {
                    return true;
                }
            }

            return false;
        }

        // True when one of the creature's conditions forbids actions with one of the traits, such as the manipulate trait of a version of a spell.
        public static bool DisablesActionTraits(PlayerCharacter Creature, List<string> ListActionTrait)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.DisablesTraits(ListActionTrait) && !Creature.ActiveSpells.LiftsRestrictionsOf(HeldCondition.Name))
                {
                    return true;
                }
            }

            return false;
        }

        // What the menu says of an action that asks its user a flat check. Empty when it asks none.
        public static string GetFlatCheckWarning(CreatureAction CheckedAction)
        {
            ActiveCondition AskingCondition;
            int Difficulty = GetActionFlatCheck(CheckedAction, out AskingCondition);
            if (Difficulty <= 0)
            {
                return string.Empty;
            }

            return "Flat check DC " + Difficulty + " or the action is lost (" + AskingCondition.Name + "). ";
        }

        // The DC of the flat check a creature attempts before the action, such as an auditory action while deafened or a spell while stupefied, and the condition that asks it.
        // 0 and null when none does.
        public static int GetActionFlatCheck(CreatureAction CheckedAction, out ActiveCondition AskingCondition)
        {
            AskingCondition = null;
            int HighestDifficulty = 0;
            foreach (ActiveCondition HeldCondition in CheckedAction.ActingCreature.Combat.Conditions)
            {
                int Difficulty = 0;
                if (CheckedAction.Kind == CreatureAction.Kinds.Spell && HeldCondition.CastCheck > 0)
                {
                    Difficulty = HeldCondition.CastCheck - CheckedAction.ActingCreature.ActiveSpells.GetCastCheckReduction(HeldCondition.Name);
                }

                if (HeldCondition.Asset != null)
                {
                    Difficulty = Math.Max(Difficulty, HeldCondition.Asset.GetTraitFlatCheck(CheckedAction));
                }

                if (Difficulty > HighestDifficulty)
                {
                    HighestDifficulty = Difficulty;
                    AskingCondition = HeldCondition;
                }
            }

            return HighestDifficulty;
        }

        // The combat behavior that takes the creature's turns, such as fleeing. Empty when none does.
        public static string GetForcedBehaviorName(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.ForcedBehaviorName.Length > 0)
                {
                    return HeldCondition.Asset.ForcedBehaviorName;
                }
            }

            return string.Empty;
        }

        // The condition that forces the behavior, whose source a fleeing creature runs from. Null when no condition forces one.
        public static ActiveCondition GetForcingCondition(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.ForcedBehaviorName.Length > 0)
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // True when a condition such as confused leaves the creature without allies.
        public static bool HasNoAllies(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.HasNoAllies)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the creature treats no other creature as its ally, whether or not it is hostile to all of them.
        public static bool TreatsNoneAsAlly(PlayerCharacter Creature)
        {
            return HasNoAllies(Creature) || Creature.Combat.HasFlag(TrustsNoOneFlag);
        }

        // True when a condition keeps the creature from casting a spell with these traits, as a silenced creature that can't say the words of a spell that isn't subtle.
        public static bool SilencesSpell(PlayerCharacter Creature, List<string> ListSpellTrait)
        {
            return Creature.Combat.HasFlag(SilencedFlag) && !SaveEffect.HasTraitName(ListSpellTrait, "Subtle");
        }

        // A condition can keep the creature from casting the spells of one tradition, as a faith that wavers from casting divine ones.
        public static bool PreventsTradition(PlayerCharacter Creature, string Tradition)
        {
            return Tradition.Length > 0 && Creature.Combat.HasFlag(CannotCastFlag + Tradition);
        }

        // The weakness the creature's conditions give it to the damage type: the highest value of a condition weak to it, such as a spell's weakness to fire. 0 for none.
        public static int GetWeakness(PlayerCharacter Creature, string Type)
        {
            int HighestWeakness = 0;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Value > HighestWeakness && FightRoll.TypeListed(HeldCondition.WeaknessTypes, Type))
                {
                    HighestWeakness = HeldCondition.Value;
                }
            }

            return HighestWeakness;
        }

        // The circumstance penalty to the creature's roll against the target that its conditions give only against the creature that gave them, such as
        // a -1 penalty to attack rolls against the spell user.
        public static int GetCircumstancePenaltyAgainst(PlayerCharacter Creature, PlayerCharacter Target, string Roll)
        {
            int Worst = 0;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.PenaltiesAgainstSourceOnly && HeldCondition.OriginCreature == Target && BattleCondition.Listed(HeldCondition.Circumstance, Roll))
                {
                    int Amount = HeldCondition.CircumstanceValue;
                    if (Amount <= 0)
                    {
                        Amount = HeldCondition.Value;
                    }

                    Worst = Math.Max(Worst, Amount);
                }
            }

            return Worst;
        }

        // The attribute with the highest modifier the creature takes when an effect works from it, such as a curse that denies it. On a tie, the creature decides:
        // it keeps the key attributes of its class and takes the first other one, in the order of the attributes.
        public static PlayerCharacter.CharacterStats GetHighestAttributeChoice(PlayerCharacter Creature)
        {
            int HighestModifier = int.MinValue;
            foreach (PlayerCharacter.CharacterStats ComparedAttribute in ArrayAttribute)
            {
                HighestModifier = Math.Max(HighestModifier, Creature.GetAttributeModifier(ComparedAttribute));
            }

            PlayerCharacter.CharacterStats ChosenAttribute = PlayerCharacter.CharacterStats.Free;
            foreach (PlayerCharacter.CharacterStats TiedAttribute in ArrayAttribute)
            {
                if (Creature.GetAttributeModifier(TiedAttribute) < HighestModifier)
                {
                    continue;
                }

                if (Creature.Class == null || !Creature.Class.ListKeyAttribute.Contains(TiedAttribute))
                {
                    return TiedAttribute;
                }

                if (ChosenAttribute == PlayerCharacter.CharacterStats.Free)
                {
                    ChosenAttribute = TiedAttribute;
                }
            }

            return ChosenAttribute;
        }

        // The worst status penalty to the roll, such as an attack, that spells give the creature against the target, or its conditions only against the creature that gave them.
        public static int GetStatusPenaltyAgainst(PlayerCharacter Creature, PlayerCharacter Target, string Roll)
        {
            int Worst = Creature.ActiveSpells.GetPenaltyAgainst(Roll, Target);
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.PenaltiesAgainstSourceOnly && HeldCondition.StatusPenaltyTraitPaths.Length == 0 && HeldCondition.OriginCreature == Target
                    && BattleCondition.AffectsRoll(HeldCondition.Status, Roll))
                {
                    Worst = Math.Max(Worst, HeldCondition.GetStatusPenalty());
                }
            }

            return Worst;
        }

        // The creature that damaged the target becomes sickened, at the condition's value, for each of its conditions that warns it against harming the target.
        public static void SickenOnDamagingSource(PlayerCharacter Creature, PlayerCharacter Target)
        {
            List<ActiveCondition> ListWarning = new List<ActiveCondition>();
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.OriginCreature == Target && BattleCondition.Listed(HeldCondition.Flag, SickenedOnDamagingSourceFlag))
                {
                    ListWarning.Add(HeldCondition);
                }
            }

            foreach (ActiveCondition WarningCondition in ListWarning)
            {
                RollCondition Sickness = new RollCondition();
                Sickness.Name = "Sickened";
                Sickness.Value = WarningCondition.Value;
                Sickness.When = "Always";
                Sickness.SourceDifficulty = WarningCondition.SourceDifficulty;
                BattleCondition.Ensure(Sickness);
                Creature.Combat.TakeCondition(Sickness, Target);
            }
        }

        // The degree of what an Interact action at ending the condition rolls against the DC of its effect: a save, Athletics or Acrobatics.
        public static StrikeDegree GetInteractionDegree(PlayerCharacter Creature, ActiveCondition HeldCondition, int Natural)
        {
            string Check = HeldCondition.InteractionCheck;
            if (IsSave(Check))
            {
                return Creature.Combat.GetSaveResult(Check, Natural, Creature.Combat.GetSaveModifier(Check, 0), 0, HeldCondition.SourceDifficulty).Degree;
            }

            int Modifier = Creature.Combat.GetAthleticsModifier();
            if (Check == "Acrobatics")
            {
                Modifier = Creature.Combat.GetAcrobaticsModifier();
            }

            return FightRoll.RollCheck(Creature, CheckEvent.CheckKinds.Skill, Check, Natural, Modifier, 0, HeldCondition.SourceDifficulty);
        }

        public static bool IsSave(string Check)
        {
            return Check == "Fortitude" || Check == "Reflex" || Check == "Will";
        }

        // The creature used the Interact action of its round at ending the condition.
        public static void NoteInteraction(PlayerCharacter Creature, ActiveCondition HeldCondition)
        {
            Creature.Combat.StartEncounterCooldown(GetInteractionKey(HeldCondition), 1);
        }

        private static string GetInteractionKey(ActiveCondition HeldCondition)
        {
            return "Interact:" + HeldCondition.Name;
        }

        // True when the creature holds a quickened condition that gives it an extra action at the start of its turn, such as haste's.
        public static bool HasQuickenedCondition(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.QuickenedActions.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // True when one of the creature's quickened conditions lets its extra action be used for the action: Strike, Stride, or the path of a capability.
        // Several quickened conditions allow every action any of them lists.
        public static bool AllowsQuickenedAction(PlayerCharacter Creature, string ActionName)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                foreach (string AllowedAction in HeldCondition.QuickenedActions.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (string.Equals(AllowedAction, ActionName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The worst status penalty to the save that the creature's conditions give only against the effect: those against the creature that imposed them, and those
        // against effects with one of their traits, such as the spell user's emotion effects. The other status penalties are in the creature's save modifier.
        public static int GetSaveStatusPenaltyAgainst(PlayerCharacter Creature, PlayerCharacter EffectSource, string Save, IReadOnlyList<string> ListEffectTraitPath)
        {
            int Worst = 0;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (!HeldCondition.PenaltiesAgainstSourceOnly && HeldCondition.StatusPenaltyTraitPaths.Length == 0)
                {
                    continue;
                }

                bool CountsForSave = BattleCondition.AffectsRoll(HeldCondition.Status, Save) || BattleCondition.Listed(HeldCondition.Status, "Save");
                bool CountsForSource = !HeldCondition.PenaltiesAgainstSourceOnly || HeldCondition.OriginCreature == EffectSource;
                if (CountsForSave && CountsForSource && HasPenaltyTrait(HeldCondition, ListEffectTraitPath))
                {
                    Worst = Math.Max(Worst, HeldCondition.GetStatusPenalty());
                }
            }

            return Worst;
        }

        private static bool HasPenaltyTrait(ActiveCondition HeldCondition, IReadOnlyList<string> ListEffectTraitPath)
        {
            if (HeldCondition.StatusPenaltyTraitPaths.Length == 0)
            {
                return true;
            }

            foreach (string PenaltyTraitPath in HeldCondition.StatusPenaltyTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (string EffectTraitPath in ListEffectTraitPath)
                {
                    if (string.Equals(PenaltyTraitPath, EffectTraitPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when a condition keeps the creature from hostile actions against the target, the creature that gave it.
        public static bool ForbidsHostileActionAgainst(PlayerCharacter Creature, PlayerCharacter Target)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.NoHostileActionsAgainstSource && HeldCondition.OriginCreature == Target)
                {
                    return true;
                }
            }

            return Creature.Combat.HasFlag(PeacefulFlag);
        }

        // The first condition an Interact action works at ending, such as a spell's blindness, or a concentrate one, such as an omen. Null when none.
        public static ActiveCondition GetInteractEndableCondition(PlayerCharacter Creature, bool Concentrates)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                bool WaitsForNextRound = BattleCondition.Listed(HeldCondition.Flag, InteractionOncePerRoundFlag) && Creature.Combat.HasEncounterCooldown(GetInteractionKey(HeldCondition));
                bool NeedsConcentration = BattleCondition.Listed(HeldCondition.Flag, EndsWithConcentrationFlag);
                if (HeldCondition.InteractionsToEnd > 0 && NeedsConcentration == Concentrates && !WaitsForNextRound)
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // At the end of the creature's turn, or each round of the world outside an encounter, it attempts the save of each condition that has one: a success ends it,
        // or takes a round off one whose rounds go down, which a critical success ends.
        public static void AttemptRecoverySaves(PlayerCharacter Creature, Skirmish Fight)
        {
            bool SpeedChanged = false;
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = Creature.Combat.Conditions[C];
                bool WaitsForSourceTurn = Fight != null && HeldCondition.RecoveryAtSourceTurnStart && IsInFight(Fight, HeldCondition.OriginCreature);
                if (HeldCondition.RecoverySave.Length == 0 || WaitsForSourceTurn || !IsTimePassing(Creature.Combat, HeldCondition))
                {
                    continue;
                }

                if (RollRecoverySave(Creature, HeldCondition, Fight))
                {
                    SpeedChanged |= HeldCondition.Speed > 0;
                    Creature.Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Creature.Combat.RefreshSpeed();
            }
        }

        // At the start of the turn of the creature that imposed them, the creatures with a condition saved against then, such as a hex, attempt their save.
        public static void AttemptSourceTurnRecoverySaves(PlayerCharacter SourcePlayer, Skirmish Fight)
        {
            foreach (PlayerCharacter Bearer in Fight.Bodies)
            {
                bool SpeedChanged = false;
                for (int C = Bearer.Combat.Conditions.Count - 1; C >= 0; C--)
                {
                    ActiveCondition HeldCondition = Bearer.Combat.Conditions[C];
                    if (HeldCondition.RecoverySave.Length > 0 && HeldCondition.RecoveryAtSourceTurnStart && HeldCondition.OriginCreature == SourcePlayer
                        && RollRecoverySave(Bearer, HeldCondition, Fight))
                    {
                        SpeedChanged |= HeldCondition.Speed > 0;
                        Bearer.Combat.Conditions.RemoveAt(C);
                    }
                }

                if (SpeedChanged)
                {
                    Bearer.Combat.RefreshSpeed();
                }
            }
        }

        private static bool IsInFight(Skirmish Fight, PlayerCharacter Combatant)
        {
            return Combatant != null && Combatant.CurrentHP > 0 && Fight.Bodies.Contains(Combatant);
        }

        // Rolls the save against the condition and reports it. True when the condition ends; a success that takes a round off it lowers its rounds.
        private static bool RollRecoverySave(PlayerCharacter Creature, ActiveCondition HeldCondition, Skirmish Fight)
        {
            int Modifier = Creature.Combat.GetSaveModifier(HeldCondition.RecoverySave, 0);
            StrikeDegree Degree = Creature.Combat.GetSaveResult(HeldCondition.RecoverySave, RandomHelper.Next(20) + 1, Modifier, 0, HeldCondition.RecoveryDifficulty).Degree;
            if (HeldCondition.RecoveryIncapacitationRank > 0 && Creature.Level > HeldCondition.RecoveryIncapacitationRank * 2)
            {
                Degree = PracticeMath.Improve(Degree);
            }

            return ApplyRecoverySave(Creature, HeldCondition, Degree, Fight);
        }

        // The conditions whose save the creature attempts at the end of its turn in the fight, as one rolled with the reactions to it (EncounterTurnEndSaves).
        public static List<ActiveCondition> GetTurnEndRecoveryConditions(PlayerCharacter Creature, Skirmish Fight)
        {
            List<ActiveCondition> ListRecoveryCondition = new List<ActiveCondition>();
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                bool IsDueNow = !(HeldCondition.RecoveryAtSourceTurnStart && IsInFight(Fight, HeldCondition.OriginCreature)) && IsTimePassing(Creature.Combat, HeldCondition);
                if (HeldCondition.RecoverySave.Length > 0 && IsDueNow)
                {
                    ListRecoveryCondition.Add(HeldCondition);
                }
            }

            return ListRecoveryCondition;
        }

        // What the creature saves against to end the condition: the effect that imposed it, with its incapacitation and the traits of its spell.
        public static SaveEffect CreateRecoverySaveEffect(PlayerCharacter Creature, ActiveCondition HeldCondition)
        {
            IReadOnlyList<string> ListTraitPath = new List<string>();
            if (HeldCondition.OriginSpell != null)
            {
                ListTraitPath = HeldCondition.OriginSpell.CastSpell.ListTraitsRelativePath;
            }

            List<string> ListConditionName = new List<string>();
            ListConditionName.Add(HeldCondition.Name);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Creature);
            return new SaveEffect(HeldCondition.OriginCreature, HeldCondition.Name, ListTraitPath, ListConditionName, false, false, ListTarget,
                HeldCondition.RecoveryIncapacitationRank * 2, null, null, false, null);
        }

        // A condition the creature saved against ends.
        public static void EndRecoveredCondition(PlayerCharacter Creature, ActiveCondition HeldCondition)
        {
            Creature.Combat.Conditions.Remove(HeldCondition);
            if (HeldCondition.Speed > 0)
            {
                Creature.Combat.RefreshSpeed();
            }
        }

        // The degree of the save against the condition takes effect and is reported. True when the condition ends.
        public static bool ApplyRecoverySave(PlayerCharacter Creature, ActiveCondition HeldCondition, StrikeDegree Degree, Skirmish Fight)
        {
            bool Ends = Degree == StrikeDegree.CriticalSuccess || (Degree == StrikeDegree.Success && (!HeldCondition.RecoveryReducesRounds || HeldCondition.Rounds <= 1));
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(Creature).AddText(" rolled ").AddAction(HeldCondition.RecoverySave).AddText(" against ")
                .AddCondition(HeldCondition.Name).AddText(": ").AddDegree(Degree);
            if (Ends)
            {
                SaveLine.AddText(", it ends.");
            }
            else if (Degree == StrikeDegree.Success)
            {
                HeldCondition.Rounds--;
                SaveLine.AddText(", ").AddNumber(HeldCondition.Rounds).AddText(" rounds left.");
            }
            else
            {
                SaveLine.AddText(".");
            }

            if (Fight != null)
            {
                Fight.ReportOutcome(SaveLine);
            }
            else
            {
                Creature.Logs.AddLog(SaveLine.GetPlainText());
            }

            return Ends;
        }

        // A spell anchored to a condition, such as a curse that turns a creature into a tree while it stays rooted, affects a creature only while the creature holds that
        // condition from it. Its battle form starts once the creature gets the condition, if the creature has room for the form's size, and the spell ends for the creature
        // once the condition does. EndsUnanchored, at the end of the creature's turn, also releases a creature that never got the condition, as one that saved.
        public static void FollowSpellAnchors(PlayerCharacter Creature, bool EndsUnanchored)
        {
            if (!Creature.ActiveSpells.HasAnchoredSpell())
            {
                return;
            }

            foreach (ActiveSpell AnchoredSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                if (AnchoredSpell.AnchorCondition.Length == 0)
                {
                    continue;
                }

                bool HoldsAnchor = FindSpellCondition(Creature, AnchoredSpell) != null;
                bool WasAnchored = AnchoredSpell.ListAnchored.Contains(Creature);
                if (HoldsAnchor && !WasAnchored)
                {
                    AnchoredSpell.ListAnchored.Add(Creature);
                    StartAnchoredForm(Creature, AnchoredSpell);
                }
                else if (!HoldsAnchor && (WasAnchored || EndsUnanchored))
                {
                    AnchoredSpell.ListAnchored.Remove(Creature);
                    AnchoredSpell.SpellUser.ActiveSpells.EndForCreature(AnchoredSpell, Creature);
                }
            }
        }

        // The creature takes the spell's battle form. A form too big for the room around the creature fails, and the spell ends for the creature.
        private static void StartAnchoredForm(PlayerCharacter Creature, ActiveSpell AnchoredSpell)
        {
            if (AnchoredSpell.Form == null)
            {
                return;
            }

            if (AnchoredSpell.Form.HasSize && !SpellGrowth.MakeRoom(Creature, AnchoredSpell.Form.Size, AnchoredSpell.CastSpell.Name))
            {
                Creature.Combat.Conditions.Remove(FindSpellCondition(Creature, AnchoredSpell));
                AnchoredSpell.ListAnchored.Remove(Creature);
                AnchoredSpell.SpellUser.ActiveSpells.EndForCreature(AnchoredSpell, Creature);
                return;
            }

            Creature.BattleForm.Start(AnchoredSpell);
        }

        private static ActiveCondition FindSpellCondition(PlayerCharacter Creature, ActiveSpell OriginSpell)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.OriginSpell != OriginSpell)
                {
                    continue;
                }

                // The anchor can be one of several conditions, separated by commas, as immobilized or restrained.
                foreach (string AnchorName in OriginSpell.AnchorCondition.Split(','))
                {
                    if (string.Equals(AnchorName.Trim(), HeldCondition.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        return HeldCondition;
                    }
                }
            }

            return null;
        }

        // The conditions that last until their bearer moves end once it stands somewhere else, by a move of its own, a push or a teleportation, and those a hand gives once
        // it no longer reaches the bearer.
        public static void EndConditionsOnMove(List<PlayerCharacter> ListCombatant)
        {
            foreach (PlayerCharacter Bearer in ListCombatant)
            {
                if (Bearer.Combat.Incapacitated)
                {
                    TakenCover.End(Bearer);
                }

                bool SpeedChanged = false;
                for (int C = Bearer.Combat.Conditions.Count - 1; C >= 0; C--)
                {
                    ActiveCondition HeldCondition = Bearer.Combat.Conditions[C];
                    if (IsOutOfSourceHandReach(Bearer, HeldCondition))
                    {
                        Bearer.Combat.EndCondition(HeldCondition);
                        continue;
                    }

                    if (HeldCondition.Clock != MoveClock)
                    {
                        continue;
                    }

                    Vector3 Moved = CombatFrame.PositionIn(Bearer, HeldCondition.StartFrame) - HeldCondition.StartPosition;
                    if (Moved.Length() > PracticeMath.ToUnits(2.5f))
                    {
                        SpeedChanged |= HeldCondition.Speed > 0;
                        Bearer.Combat.Conditions.RemoveAt(C);
                    }
                }

                if (SpeedChanged)
                {
                    Bearer.Combat.RefreshSpeed();
                }
            }
        }

        private static bool IsOutOfSourceHandReach(PlayerCharacter Bearer, ActiveCondition HeldCondition)
        {
            PlayerCharacter HandOwner = HeldCondition.OriginCreature;
            return BattleCondition.Listed(HeldCondition.Flag, EndsOutOfSourceHandReachFlag)
                && CombatFrame.Distance(HandOwner, Bearer) > OverworldEncounter.GetMeleeReachUnits(HandOwner, Bearer, null);
        }

        // How the creature can arrest a fall it takes now: DC 15, unless one of its conditions sets the DC to that of its effect, forbids the arrest or doubles the damage.
        public static FallArrest GetFallArrest(PlayerCharacter Creature)
        {
            int Difficulty = FallArrest.DefaultDifficulty;
            bool CanArrest = true;
            int DamageMultiplier = 1;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (BattleCondition.Listed(HeldCondition.Flag, FallArrestAgainstSourceFlag) && HeldCondition.SourceDifficulty > 0)
                {
                    Difficulty = Math.Max(Difficulty, HeldCondition.SourceDifficulty);
                }

                if (BattleCondition.Listed(HeldCondition.Flag, NoFallArrestFlag))
                {
                    CanArrest = false;
                }

                if (BattleCondition.Listed(HeldCondition.Flag, DoubledFallDamageFlag))
                {
                    DamageMultiplier = 2;
                }
            }

            return new FallArrest(Difficulty, CanArrest, DamageMultiplier);
        }

        // The value below which the condition can't go: the floor a spell keeps on it, which may hold only while its origin creature sees the bearer.
        public static int GetFloor(PlayerCharacter Bearer, ActiveCondition HeldCondition)
        {
            if (HeldCondition.FloorNeedsSourceSight && !SeesCreature(HeldCondition.OriginCreature, Bearer))
            {
                return 0;
            }

            if (HeldCondition.Name == FrightenedName && Bearer.Combat.HasFlag(FearsAlliesFlag) && HasAllyWithin(Bearer, FearedAllyFeet))
            {
                return Math.Max(HeldCondition.Floor, HeldCondition.Value);
            }

            if (HeldCondition.Name == FrightenedName && Bearer.Combat.HasFlag(KeepsFrightenedFlag))
            {
                return Math.Max(HeldCondition.Floor, 1);
            }

            return HeldCondition.Floor;
        }

        private static bool HasAllyWithin(PlayerCharacter Creature, float RangeFeet)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Encounter.Fight.Relations.IsAllied(Creature, Combatant) && CombatFrame.Distance(Creature, Combatant) <= PracticeMath.ToUnits(RangeFeet))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the creature doesn't treat the other as an ally because the same spell set them against each other.
        public static bool DistrustsAsSharer(PlayerCharacter Creature, PlayerCharacter Other)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.OriginSpell != null && BattleCondition.Listed(HeldCondition.Flag, DistrustsSharersFlag) && HeldCondition.OriginSpell.RemembersSaveDegree(Other))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the creature holds the invisible condition, or a spell keeps it invisible until it moves and it hasn't moved on its own turn yet.
        public static bool IsInvisible(PlayerCharacter Creature)
        {
            if (Creature.Combat.HasFlag(EncounterSight.InvisibleFlag))
            {
                return true;
            }

            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null || !Creature.ActiveSpells.HasInvisibilityUntilMoveAction())
            {
                return false;
            }

            return Encounter.Fight.Acting != Creature || !Creature.Combat.TookMoveAction;
        }

        // True when the observer sees the creature: nothing solid stands between them and the creature isn't hidden from it. A concealed creature is still seen.
        public static bool SeesCreature(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (Observer == null || Observer.CurrentHP <= 0)
            {
                return false;
            }

            if (!RangedCover.HasSightOf(Observer, Creature))
            {
                return false;
            }

            OverworldEncounter Encounter = Observer.Combat.CombatEncounter;
            return Encounter == null || EncounterSight.GetSightDifficulty(Encounter.Fight, Observer, Creature, false) < EncounterSight.HiddenDifficulty;
        }

        // The first condition of the creature it can spend an action on to recover from, as retching from sickened: one whose content gives a save for it,
        // that came from an effect of known DC and not from an affliction's stage, and whose value is above its floor. Null for none.
        public static ActiveCondition GetActionRecoverableCondition(PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.ActionRecoverySave.Length > 0 && HeldCondition.SourceDifficulty > 0 && HeldCondition.SourceAffliction == null
                    && HeldCondition.Value > GetFloor(Creature, HeldCondition))
                {
                    return HeldCondition;
                }
            }

            return null;
        }

        // The creature spends an action to attempt the save of the condition: a success lowers the condition by 1 and a critical success by 2.
        public static void AttemptActionRecoverySave(PlayerCharacter Creature, ActiveCondition HeldCondition, Skirmish Fight, int Natural)
        {
            AttemptActionRecoverySave(Creature, HeldCondition, Fight, Natural, 2, 1, 0);
        }

        // The creature attempts the save of the condition against the DC of its effect. Each degree lowers the condition by its amount, a critical failure by none, never
        // below its floor, and the condition ends at 0.
        public static void AttemptActionRecoverySave(PlayerCharacter Creature, ActiveCondition HeldCondition, Skirmish Fight, int Natural, int CriticalSuccessAmount,
            int SuccessAmount, int FailureAmount)
        {
            string Save = HeldCondition.Asset.ActionRecoverySave;
            int Modifier = Creature.Combat.GetSaveModifier(Save, 0);
            StrikeDegree Degree = Creature.Combat.GetSaveResult(Save, Natural, Modifier, 0, HeldCondition.SourceDifficulty).Degree;
            if (BattleCondition.Listed(HeldCondition.Flag, AutomaticActionRecoveryFlag))
            {
                Degree = StrikeDegree.Success;
            }
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(Creature).AddText(" rolled ").AddAction(Save).AddText(" to recover from ").AddCondition(HeldCondition.Name)
                .AddText(": ").AddDegree(Degree);
            int Lowered = 0;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Lowered = CriticalSuccessAmount;
            }
            else if (Degree == StrikeDegree.Success)
            {
                Lowered = SuccessAmount;
            }
            else if (Degree == StrikeDegree.Failure)
            {
                Lowered = FailureAmount;
            }

            int Value = Math.Max(GetFloor(Creature, HeldCondition), HeldCondition.Value - Lowered);
            if (Value <= 0)
            {
                Creature.Combat.EndCondition(HeldCondition);
                SaveLine.AddText(", it ends.");
            }
            else
            {
                HeldCondition.Value = Value;
                SaveLine.AddText(", ").AddCondition(HeldCondition.Name).AddText(" ").AddNumber(Value).AddText(".");
            }

            Fight.ReportOutcome(SaveLine);
        }

        // The conditions that last as long as another condition end once the creature no longer has it, and so does persistent damage that lasts with one.
        public static void EndConditionsWithoutAnchor(PlayerCharacter Creature)
        {
            for (int P = Creature.Combat.Persistent.Count - 1; P >= 0; P--)
            {
                string AnchorName = Creature.Combat.Persistent[P].LastsWithCondition;
                if (AnchorName.Length > 0 && !Creature.Combat.HasConditionOrHold(AnchorName))
                {
                    Creature.Combat.RemovePersistentDamageAt(P);
                }
            }

            bool SpeedChanged = false;
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition LinkedCondition = Creature.Combat.Conditions[C];
                if (LinkedCondition.LastsWithCondition.Length > 0 && !Creature.Combat.HasConditionOrHold(LinkedCondition.LastsWithCondition))
                {
                    SpeedChanged |= LinkedCondition.Speed > 0;
                    Creature.Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Creature.Combat.RefreshSpeed();
            }
        }

        // How much lower than 4 the dying value at which the creature dies is: its doomed value.
        public static int GetDyingThresholdReduction(PlayerCharacter Creature)
        {
            int Reduction = 0;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.ReducesDyingThreshold)
                {
                    Reduction = Math.Max(Reduction, HeldCondition.Value);
                }
            }

            return Reduction;
        }

        // The conditions under the Attack clock last for the creature's next attack roll and end once it rolled one, as a penalty to the attack that triggered a reaction.
        public static void EndConditionsAfterAttackRoll(PlayerCharacter Attacker)
        {
            TakenCover.End(Attacker);
            for (int C = Attacker.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                if (Attacker.Combat.Conditions[C].Clock == "Attack" || BattleCondition.Listed(Attacker.Combat.Conditions[C].Flag, EndsAfterOwnAttackFlag))
                {
                    Attacker.Combat.EndCondition(Attacker.Combat.Conditions[C]);
                }
            }
        }

        // The creature completed an action of its turn: the conditions that last for one action end.
        public static void EndConditionsAfterOwnAction(PlayerCharacter Creature)
        {
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                if (BattleCondition.Listed(Creature.Combat.Conditions[C].Flag, EndsAfterOwnActionFlag))
                {
                    Creature.Combat.EndCondition(Creature.Combat.Conditions[C]);
                }
            }
        }

        // False for a condition of a creature out of time, unless it is the one that holds the creature so.
        public static bool IsTimePassing(CharacterCombat Combat, ActiveCondition HeldCondition)
        {
            return !Combat.HasFlag(OutOfTimeFlag) || BattleCondition.Listed(HeldCondition.Flag, OutOfTimeFlag);
        }

        // True when the creature gets nothing from its bonuses of the kind.
        public static bool IgnoresBonuses(PlayerCharacter Creature, string Kind)
        {
            return (Kind == "Status" || Kind == "Circumstance") && Creature.Combat.HasFlag(NoBonusesFlag);
        }

        // True when a condition with the flag keeps the creature from the senses of the observer, one of its allies.
        public static bool IsHiddenFromAlly(PlayerCharacter Creature, PlayerCharacter Observer, string HidingFlag)
        {
            if (!Creature.Combat.HasFlag(HidingFlag) || Creature.Combat.CombatEncounter == null)
            {
                return false;
            }

            return Creature.Combat.CombatEncounter.Fight.Relations.IsAllied(Creature, Observer);
        }

        // The conditions under the Attacked clock last for the next attack against the creature and end once that attack is resolved, as off-guard against
        // the attack that triggered a reaction, and so do those that help the attack of another creature than their source.
        public static void EndConditionsAfterAttackAgainst(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            for (int C = Target.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = Target.Combat.Conditions[C];
                bool EndsAfterSource = HeldCondition.OriginCreature == Attacker && BattleCondition.Listed(HeldCondition.Flag, EndsAfterSourceAttackFlag);
                bool EndsAfterOther = HeldCondition.OriginCreature != Attacker && BattleCondition.Listed(HeldCondition.Flag, EndsAfterOtherAttackFlag);
                if (HeldCondition.Clock == "Attacked" || EndsAfterSource || EndsAfterOther || HelpsAttack(HeldCondition, Attacker))
                {
                    Target.Combat.EndCondition(HeldCondition);
                }
            }
        }

        public static bool IsOffGuardToOther(PlayerCharacter Target, PlayerCharacter Attacker)
        {
            foreach (ActiveCondition HeldCondition in Target.Combat.Conditions)
            {
                if (HeldCondition.OriginCreature != Attacker && BattleCondition.Listed(HeldCondition.Flag, OffGuardToOthersFlag))
                {
                    return true;
                }
            }

            return false;
        }

        // The circumstance bonus the conditions of the target give to the attack roll of the creature against it.
        public static int GetAttackerCircumstanceBonus(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            int Bonus = 0;
            foreach (ActiveCondition HeldCondition in Target.Combat.Conditions)
            {
                if (HelpsAttack(HeldCondition, Attacker))
                {
                    Bonus = Math.Max(Bonus, HeldCondition.Value);
                }
            }

            return Bonus;
        }

        private static bool HelpsAttack(ActiveCondition HeldCondition, PlayerCharacter Attacker)
        {
            return BattleCondition.Listed(HeldCondition.Flag, HelpsNextAttackerFlag) && HeldCondition.OriginCreature != Attacker;
        }

        // The status penalty the attacker's conditions give to its attacks with the source, a weapon, spell or ability and its range (ReactionTrigger.GetAttackSource),
        // as a recoil does to the weapon whose attack triggered it.
        public static int GetSameAttackPenalty(PlayerCharacter Attacker, string AttackSource)
        {
            int Worst = 0;
            foreach (ActiveCondition HeldCondition in Attacker.Combat.Conditions)
            {
                if (HeldCondition.AttackSource == AttackSource && BattleCondition.Listed(HeldCondition.Status, "Same Attack") && HeldCondition.GetStatusPenalty() > Worst)
                {
                    Worst = HeldCondition.GetStatusPenalty();
                }
            }

            return Worst;
        }

        // The same for a circumstance penalty, as that of a weapon covered with sap.
        public static int GetSameAttackCircumstancePenalty(PlayerCharacter Attacker, string AttackSource)
        {
            int Worst = 0;
            foreach (ActiveCondition HeldCondition in Attacker.Combat.Conditions)
            {
                if (HeldCondition.AttackSource == AttackSource && BattleCondition.Listed(HeldCondition.Circumstance, "Same Attack"))
                {
                    Worst = Math.Max(Worst, Math.Max(HeldCondition.CircumstanceValue, HeldCondition.Value));
                }
            }

            return Worst;
        }

        // A hostile action used against the creature ends its conditions that last until then, such as fascinated.
        public static void EndOnHostileAction(PlayerCharacter Creature)
        {
            bool SpeedChanged = false;
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = Creature.Combat.Conditions[C];
                if (HeldCondition.Asset != null && HeldCondition.Asset.EndsOnHostileAction)
                {
                    SpeedChanged |= HeldCondition.Speed > 0;
                    Creature.Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Creature.Combat.RefreshSpeed();
            }

            EndConditionsWithoutAnchor(Creature);
        }

        // A full night's rest: each condition whose content says so loses 1 value, ending at 0, or ends. A creature that recovers fast from it loses more.
        // Drained gives back the maximum Hit Points it took.
        public static void RecoverFromNightRest(PlayerCharacter Creature)
        {
            bool SpeedChanged = false;
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition RestedCondition = Creature.Combat.Conditions[C];
                if (RestedCondition.Asset == null || RestedCondition.Asset.RestRecovery == Condition.RestRecoveries.None)
                {
                    continue;
                }

                int LostValue = 1 + Creature.Combat.GetRestRecovery(RestedCondition.Name);
                if (RestedCondition.Asset.RestRecovery == Condition.RestRecoveries.DecreaseByOne && RestedCondition.Value > LostValue)
                {
                    RestedCondition.Value -= LostValue;
                    continue;
                }

                SpeedChanged |= RestedCondition.Speed > 0;
                Creature.Combat.Conditions.RemoveAt(C);
            }

            if (SpeedChanged)
            {
                Creature.Combat.RefreshSpeed();
            }

            RefreshDrainedHitPoints(Creature);
        }

        // The creature loses the Hit Points its draining conditions take, its level (at least 1) times their value, and its maximum Hit Points are as much lower.
        // When the conditions lessen or end, its maximum Hit Points come back, but not the Hit Points it lost.
        public static void RefreshDrainedHitPoints(PlayerCharacter Creature)
        {
            int DrainedHitPoints = GetDrainedHitPoints(Creature);
            int Change = DrainedHitPoints - Creature.Combat.DrainedHitPoints;
            if (Change == 0)
            {
                return;
            }

            Creature.Combat.DrainedHitPoints = DrainedHitPoints;
            Creature.MaxHP -= Change;
            if (Change > 0)
            {
                FightRoll.Hurt(Creature, Change, false, null);
            }
        }

        // A loaded character's draining conditions lower its maximum Hit Points again; the Hit Points they took are already gone from the saved ones.
        public static void RestoreDrainedHitPoints(PlayerCharacter Creature)
        {
            int DrainedHitPoints = GetDrainedHitPoints(Creature);
            Creature.MaxHP -= DrainedHitPoints - Creature.Combat.DrainedHitPoints;
            Creature.Combat.DrainedHitPoints = DrainedHitPoints;
        }

        private static int GetDrainedHitPoints(PlayerCharacter Creature)
        {
            int DrainedHitPoints = 0;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (HeldCondition.Asset != null && HeldCondition.Asset.HitPointsLostPerLevel > 0)
                {
                    int CountedValue = Math.Max(0, HeldCondition.Value - Creature.Combat.GetConditionSoftening(HeldCondition.Name));
                    DrainedHitPoints = Math.Max(DrainedHitPoints, HeldCondition.Asset.HitPointsLostPerLevel * CountedValue * Math.Max(1, Creature.Level));
                }
            }

            return DrainedHitPoints;
        }
    }
}
