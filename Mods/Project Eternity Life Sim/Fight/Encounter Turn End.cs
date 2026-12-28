using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The end of the turn of the creature taking it, then of each of its minions, whose turn ends with it: for each, the turns of the weapons it released
    /// (EncounterFreedWeaponTurns), the departure of the beings it called (EncounterIncarnateDeparture), its saves against its conditions and afflictions (EncounterTurnEndSaves), what ends with its turn, then its persistent damage
    /// (EncounterPersistentDamage). Then the spells that last until the end of the turn in progress end, a dispersed creature re-forming in a space it chooses
    /// (SpaceChoice). The next turn starts once all that this started is over, such as a spell that asks at which creature it discharges.
    /// </summary>
    public sealed class EncounterTurnEnd : EncounterSequence
    {
        public enum Stages { EndCreatureTurns, EndSpellsWithTurn }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Who;
        // The creature taking the turn, then its minions once their turn ended with it.
        private readonly List<PlayerCharacter> ListTurnEnder;
        private int NextEnderIndex;
        private bool HasMinionTurnsEnded;
        private PlayerCharacter ActiveEnder;
        private EncounterFreedWeaponTurns FreedWeaponTurns;
        private EncounterIncarnateDeparture BeingDeparture;
        private EncounterTurnEndSaves TurnEndSaves;
        private EncounterPersistentDamage PersistentDamage;
        private List<ActiveSpell> ListEndingSpell;
        private int NextSpellIndex;
        private SpaceChoice ReformChoice;
        private Stages Stage;

        public EncounterTurnEnd(Skirmish Fight, PlayerCharacter Who)
        {
            this.Fight = Fight;
            this.Who = Who;
            ListTurnEnder = new List<PlayerCharacter>();
            ListTurnEnder.Add(Who);
            Stage = Stages.EndCreatureTurns;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.EndCreatureTurns && !EndCreatureTurns())
            {
                return;
            }

            if (Stage == Stages.EndSpellsWithTurn && !EndSpellsWithTurn())
            {
                return;
            }

            if (Who.Combat.CombatEncounter != null && Who.Combat.CombatEncounter.HasOtherActiveSequence(this))
            {
                return;
            }

            IsComplete = true;
            Fight.StartNextTurn();
        }

        // The turn of the creature ends, then those of its minions. False while a released weapon fights, while a being departs, or while a save or a persistent damage waits for its reactions.
        private bool EndCreatureTurns()
        {
            while (true)
            {
                if (FreedWeaponTurns != null)
                {
                    FreedWeaponTurns.PlayStages();
                    if (!FreedWeaponTurns.IsComplete)
                    {
                        return false;
                    }

                    FreedWeaponTurns = null;
                    BeingDeparture = new EncounterIncarnateDeparture(Fight, ActiveEnder);
                }

                if (BeingDeparture != null)
                {
                    BeingDeparture.PlayStages();
                    if (!BeingDeparture.IsComplete)
                    {
                        return false;
                    }

                    BeingDeparture = null;
                    TurnEndSaves = new EncounterTurnEndSaves(Fight, ActiveEnder);
                }

                if (TurnEndSaves != null)
                {
                    TurnEndSaves.PlayStages();
                    if (!TurnEndSaves.IsComplete)
                    {
                        return false;
                    }

                    TurnEndSaves = null;
                    string FlightResult = Fight.ApplyTurnEndEffects(ActiveEnder);
                    if (!string.IsNullOrEmpty(FlightResult))
                    {
                        Fight.LastResult = FlightResult;
                    }

                    if (ActiveEnder.Combat.Persistent.Count > 0 && !ActiveEnder.Combat.Dead && !ActiveEnder.Combat.HasFlag(ConditionRules.OutOfTimeFlag))
                    {
                        PersistentDamage = new EncounterPersistentDamage(Fight, ActiveEnder);
                    }
                }

                if (PersistentDamage != null)
                {
                    PersistentDamage.PlayStages();
                    if (!PersistentDamage.IsComplete)
                    {
                        return false;
                    }

                    PersistentDamage = null;
                }

                if (NextEnderIndex < ListTurnEnder.Count)
                {
                    ActiveEnder = ListTurnEnder[NextEnderIndex];
                    NextEnderIndex++;
                    FreedWeaponTurns = new EncounterFreedWeaponTurns(ActiveEnder);
                }
                else if (!HasMinionTurnsEnded)
                {
                    ListTurnEnder.AddRange(Fight.EndMinionTurns(Who));
                    HasMinionTurnsEnded = true;
                }
                else
                {
                    ListEndingSpell = new List<ActiveSpell>();
                    foreach (PlayerCharacter Body in Fight.Bodies)
                    {
                        ListEndingSpell.AddRange(Body.ActiveSpells.GetSpellsEndingWithTurnInProgress());
                    }

                    Stage = Stages.EndSpellsWithTurn;
                    return true;
                }
            }
        }

        // The spells that last until the end of the turn in progress end, each dispersed creature re-forming first. False while a creature chooses where.
        private bool EndSpellsWithTurn()
        {
            while (NextSpellIndex < ListEndingSpell.Count)
            {
                ActiveSpell EndingSpell = ListEndingSpell[NextSpellIndex];
                PlayerCharacter Reformer = EndingSpell.SpellUser;
                if (!Reformer.ActiveSpells.IsLasting(EndingSpell))
                {
                    NextSpellIndex++;
                    continue;
                }

                if (EndingSpell.ReformDistanceFeet > 0 && ReformChoice == null && Reformer.CurrentHP > 0)
                {
                    ReformChoice = Fight.AskSpace(new SpaceChoice(Reformer, "Choose where you re-form.", Reformer.Position, EndingSpell.ReformDistanceFeet, false));
                }

                if (ReformChoice != null)
                {
                    if (!ReformChoice.Answered)
                    {
                        return false;
                    }

                    Vector3 Offset = ReformChoice.Destination - Reformer.Position;
                    Offset.Z = 0f;
                    if (ReformChoice.HasDestination)
                    {
                        Reformer.Movement.PlaceAt(ReformChoice.Destination);
                        Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reformer).AddText(" re-forms ").AddNumber(Convert.ToInt32(Offset.Length() / PracticeMath.ToUnits(1f)))
                            .AddText(" feet away."));
                    }
                    else
                    {
                        Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reformer).AddText(" re-forms where it was."));
                    }

                    ReformChoice = null;
                }

                Reformer.ActiveSpells.EndSpell(EndingSpell);
                NextSpellIndex++;
            }

            return true;
        }
    }
}
