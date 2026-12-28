using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActiveCondition
    {
        // The creature already ignored it for a time, which it can do only once.
        public bool WasSuspended;
        public string Name = "";
        public int Value = 1;
        public int Floor;
        public string Status = "";
        public int StatusAmount;
        public string Circumstance = "";
        public int CircumstanceValue;
        public int Actions;
        public string ActionLossOverlap = "";
        public int FlatCheck;
        public int CastCheck;
        public int SightCheck;
        public int EscapeDifficulty;
        public string Clock = "";
        public int Rounds;
        public string Flag = "";
        public int Speed;
        public bool LosesReaction;
        public bool PreventsActions;
        public bool EndsOnDamage;
        public bool Help;
        public float Weight;
        // The damage types the creature is weak to, by the condition's value. Empty for none.
        public string WeaknessTypes = "";
        // How many Interact actions still end the condition. 0 when no action ends it.
        public int InteractionsToEnd;
        // The condition ends once the creature no longer has a condition of this name. Empty for none.
        public string LastsWithCondition = "";
        // The creature can't use hostile actions against its origin creature, and the penalties may count only against it.
        public bool NoHostileActionsAgainstSource;
        public bool PenaltiesAgainstSourceOnly;
        // The save the creature attempts at the end of each of its turns to end the condition, or to take a round off it. Empty for none.
        public string RecoverySave = "";
        public int RecoveryDifficulty;
        public bool RecoveryReducesRounds;
        public int RecoveryIncapacitationRank;
        // The recovery save comes at the start of each turn of the creature that imposed the condition instead of at the end of the bearer's turns, as a hex's.
        public bool RecoveryAtSourceTurnStart;
        // The condition's status penalty counts only against effects with one of these traits, separated by |, such as the emotion effects of its origin creature.
        // Empty for any effect.
        public string StatusPenaltyTraitPaths = "";
        // The DC of the effect that gave the condition, which a save to recover from it is against, as retching from sickened. 0 when it isn't known.
        public int SourceDifficulty;
        // The spell's floor on the condition holds only while the creature that imposed it sees the bearer, as an envious gaze.
        public bool FloorNeedsSourceSight;
        // The skill check or the save against the DC of the effect each Interact action at ending the condition needs, such as Athletics to pull out a spear. Empty for none.
        public string InteractionCheck = "";
        // The actions the extra action of a quickened condition can be used for, separated by |: Strike, Stride, or the path of a capability such as
        // Encounter Actions/Step. Empty for a condition that gives no extra action.
        public string QuickenedActions = "";
        // The rolls the bearer makes twice, keeping the worse, separated by commas: Attack, Perception, or a skill such as Athletics. Only its next such roll: the
        // condition ends once it is used (FightRoll.RollCheckNatural). Empty for none.
        public string Misfortune = "";
        // The misfortune applies to each of those rolls while the condition lasts. Not saved: such a condition lasts no longer than the encounter.
        public bool MisfortuneLasts;
        // An effect made it last longer already, which it does once. Not saved: such a condition lasts no longer than the encounter.
        public bool IsProlonged;
        // What the attack that triggered the reaction giving the condition is made with, which a status penalty to the Same Attack counts for. Not saved:
        // it lasts no longer than the encounter. Empty for a condition given otherwise.
        public string AttackSource = "";
        // Where its bearer stood when it got a condition that lasts until it moves, and the map that point is in. Not saved: such a condition ends once loaded.
        public Vector3 StartPosition;
        public MapInfo StartFrame;
        public PlayerCharacter Source;
        // The spell the condition belongs to: under the Spell clock the condition ends with it, and its floor lasts while it lasts. Null for another condition.
        public ActiveSpell SourceSpell;
        // The effect that imposed the condition, which a counteract check reads: its spell, or else the creature that imposed it. Both null for a natural state.
        public ActiveSpell OriginSpell;
        public PlayerCharacter OriginCreature;
        // The content of the condition, whose rules it follows. Null for a condition a spell names after itself.
        public Condition Asset;
        internal bool Independent;
        internal DamagePacket PersistentDamage;
        // The affliction whose stage gives the condition: the condition ends with the stage. Null for another condition.
        internal ActiveAffliction SourceAffliction;

        public static ActiveCondition From(RollCondition Incoming, PlayerCharacter Source)
        {
            ActiveCondition Made = new ActiveCondition();
            Made.Copy(Incoming, Source);
            return Made;
        }

        // A condition saved with its character: its rules, value and clock. The creature, the spell and the affliction it came from aren't kept; its content is found again by name.
        public static ActiveCondition Read(BinaryReader BR)
        {
            ActiveCondition Loaded = new ActiveCondition();
            Loaded.Name = BR.ReadString();
            Loaded.Value = BR.ReadInt32();
            Loaded.Floor = BR.ReadInt32();
            Loaded.Status = BR.ReadString();
            Loaded.StatusAmount = BR.ReadInt32();
            Loaded.Circumstance = BR.ReadString();
            Loaded.CircumstanceValue = BR.ReadInt32();
            Loaded.Actions = BR.ReadInt32();
            Loaded.ActionLossOverlap = BR.ReadString();
            Loaded.FlatCheck = BR.ReadInt32();
            Loaded.CastCheck = BR.ReadInt32();
            Loaded.SightCheck = BR.ReadInt32();
            Loaded.EscapeDifficulty = BR.ReadInt32();
            Loaded.Clock = BR.ReadString();
            Loaded.Rounds = BR.ReadInt32();
            Loaded.Flag = BR.ReadString();
            Loaded.Speed = BR.ReadInt32();
            Loaded.LosesReaction = BR.ReadBoolean();
            Loaded.PreventsActions = BR.ReadBoolean();
            Loaded.EndsOnDamage = BR.ReadBoolean();
            Loaded.Help = BR.ReadBoolean();
            Loaded.Weight = BR.ReadSingle();
            Loaded.WeaknessTypes = BR.ReadString();
            Loaded.InteractionsToEnd = BR.ReadInt32();
            Loaded.LastsWithCondition = BR.ReadString();
            Loaded.NoHostileActionsAgainstSource = BR.ReadBoolean();
            Loaded.PenaltiesAgainstSourceOnly = BR.ReadBoolean();
            Loaded.RecoverySave = BR.ReadString();
            Loaded.RecoveryDifficulty = BR.ReadInt32();
            Loaded.RecoveryReducesRounds = BR.ReadBoolean();
            Loaded.RecoveryIncapacitationRank = BR.ReadInt32();
            Loaded.RecoveryAtSourceTurnStart = BR.ReadBoolean();
            Loaded.StatusPenaltyTraitPaths = BR.ReadString();
            Loaded.SourceDifficulty = BR.ReadInt32();
            Loaded.FloorNeedsSourceSight = BR.ReadBoolean();
            Loaded.InteractionCheck = BR.ReadString();
            Loaded.QuickenedActions = BR.ReadString();
            Loaded.Independent = BR.ReadBoolean();
            Loaded.Misfortune = BR.ReadString();
            Condition SavedAsset;
            if (LifeSimCharacterParams.DicConditionByName.TryGetValue(Loaded.Name, out SavedAsset))
            {
                Loaded.Asset = SavedAsset;
            }

            return Loaded;
        }

        public void Copy(RollCondition Incoming, PlayerCharacter Source)
        {
            Name = Incoming.Name;
            Value = Incoming.Value;
            Floor = Incoming.Floor;
            Status = Incoming.Status;
            StatusAmount = Incoming.StatusAmount;
            Circumstance = Incoming.Circumstance;
            CircumstanceValue = Incoming.CircumstanceValue;
            Actions = Incoming.Actions;
            ActionLossOverlap = Incoming.ActionLossOverlap;
            FlatCheck = Incoming.FlatCheck;
            CastCheck = Incoming.CastCheck;
            SightCheck = Incoming.SightCheck;
            EscapeDifficulty = Incoming.EscapeDifficulty;
            Clock = Incoming.Clock;
            Rounds = Incoming.Rounds;
            Flag = Incoming.Flag;
            Speed = Incoming.Speed;
            LosesReaction = Incoming.LosesReaction;
            PreventsActions = Incoming.PreventsActions;
            EndsOnDamage = Incoming.EndsOnDamage;
            Help = Incoming.Help;
            Weight = Incoming.Weight;
            WeaknessTypes = Incoming.WeaknessTypes;
            InteractionsToEnd = Incoming.InteractionsToEnd;
            LastsWithCondition = Incoming.LastsWithCondition;
            NoHostileActionsAgainstSource = Incoming.NoHostileActionsAgainstSource;
            PenaltiesAgainstSourceOnly = Incoming.PenaltiesAgainstSourceOnly;
            RecoverySave = Incoming.RecoverySave;
            RecoveryDifficulty = Incoming.RecoveryDifficulty;
            RecoveryReducesRounds = Incoming.RecoveryReducesRounds;
            RecoveryIncapacitationRank = Incoming.RecoveryIncapacitationRank;
            RecoveryAtSourceTurnStart = Incoming.RecoveryAtSourceTurnStart;
            StatusPenaltyTraitPaths = Incoming.StatusPenaltyTraitPaths;
            SourceDifficulty = Incoming.SourceDifficulty;
            FloorNeedsSourceSight = Incoming.FloorNeedsSourceSight;
            InteractionCheck = Incoming.InteractionCheck;
            QuickenedActions = Incoming.QuickenedActions;
            Misfortune = Incoming.Misfortune;
            MisfortuneLasts = Incoming.MisfortuneLasts;
            AttackSource = Incoming.AttackSource;
            StartPosition = Incoming.StartPosition;
            StartFrame = Incoming.StartFrame;
            if (Incoming.Clock == "Source" || BattleCondition.IsTimedBySource(Incoming.Clock))
            {
                this.Source = Source;
            }

            if (Incoming.SourceSpell != null)
            {
                SourceSpell = Incoming.SourceSpell;
            }

            OriginSpell = Incoming.OriginSpell;
            OriginCreature = Source;
            Asset = Incoming.Asset;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Value);
            BW.Write(Floor);
            BW.Write(Status);
            BW.Write(StatusAmount);
            BW.Write(Circumstance);
            BW.Write(CircumstanceValue);
            BW.Write(Actions);
            BW.Write(ActionLossOverlap);
            BW.Write(FlatCheck);
            BW.Write(CastCheck);
            BW.Write(SightCheck);
            BW.Write(EscapeDifficulty);
            BW.Write(Clock);
            BW.Write(Rounds);
            BW.Write(Flag);
            BW.Write(Speed);
            BW.Write(LosesReaction);
            BW.Write(PreventsActions);
            BW.Write(EndsOnDamage);
            BW.Write(Help);
            BW.Write(Weight);
            BW.Write(WeaknessTypes);
            BW.Write(InteractionsToEnd);
            BW.Write(LastsWithCondition);
            BW.Write(NoHostileActionsAgainstSource);
            BW.Write(PenaltiesAgainstSourceOnly);
            BW.Write(RecoverySave);
            BW.Write(RecoveryDifficulty);
            BW.Write(RecoveryReducesRounds);
            BW.Write(RecoveryIncapacitationRank);
            BW.Write(RecoveryAtSourceTurnStart);
            BW.Write(StatusPenaltyTraitPaths);
            BW.Write(SourceDifficulty);
            BW.Write(FloorNeedsSourceSight);
            BW.Write(InteractionCheck);
            BW.Write(QuickenedActions);
            BW.Write(Independent);
            BW.Write(Misfortune);
        }

        // The size of the status penalty the condition gives.
        public int GetStatusPenalty()
        {
            if (StatusAmount > 0)
            {
                return StatusAmount;
            }

            return Value;
        }
    }

    public class TypedDefense
    {
        public string Type = "";
        public int Resistance;
        // What gets through the resistance, and whether it is twice as high against damage that isn't magical (DamageResistance).
        public string ResistanceExceptions = "";
        public bool DoubledAgainstNonmagical;
        public int Weakness;
        public bool Immune;

        public TypedDefense Copy()
        {
            TypedDefense CopyDefense = new TypedDefense();
            CopyDefense.Type = Type;
            CopyDefense.Resistance = Resistance;
            CopyDefense.ResistanceExceptions = ResistanceExceptions;
            CopyDefense.DoubledAgainstNonmagical = DoubledAgainstNonmagical;
            CopyDefense.Weakness = Weakness;
            CopyDefense.Immune = Immune;
            return CopyDefense;
        }
    }

    public static class BattleCondition
    {
        // The roll name of a penalty to every check and DC, as frightened gives.
        private const string ChecksRollName = "Checks";

        private static readonly string[] ArrayAttributeName = { "STR", "DEX", "CON", "INT", "WIS", "CHA" };

        internal static bool IsTimedBySource(string Clock)
        {
            return Clock == "SourceEnd" || Clock == "SourceStart";
        }

        // A condition without its own clock loses its rounds at the end of its bearer's turns. Start counts them at the start of its bearer's turns instead.
        // A condition under the Spell clock has no rounds: it ends with its spell.
        public static bool TicksAtTurnEnd(string Clock)
        {
            return !IsTimedBySource(Clock) && Clock != "Start" && Clock != ConditionRules.MoveClock;
        }

        // At the start of the bearer's turn, the conditions that last until then lose a round.
        public static void TickTurnStart(CharacterCombat Combat)
        {
            bool SpeedChanged = false;
            for (int C = Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition Condition = Combat.Conditions[C];
                if (Condition.Clock != "Start" || Condition.Rounds <= 0 || !ConditionRules.IsTimePassing(Combat, Condition))
                {
                    continue;
                }

                Condition.Rounds--;
                if (Condition.Rounds == 0)
                {
                    SpeedChanged |= Condition.Speed > 0;
                    Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Combat.RefreshSpeed();
            }
        }

        // The flat check the creature must pass to aim at others, from the conditions that blur its sight. One that ignores concealment ignores DC 5.
        public static int GetSightCheck(List<ActiveCondition> ListCondition, bool IgnoreConcealment)
        {
            int Highest = 0;
            foreach (ActiveCondition SightCondition in ListCondition)
            {
                if (SightCondition.SightCheck > Highest && (!IgnoreConcealment || SightCondition.SightCheck > 5))
                {
                    Highest = SightCondition.SightCheck;
                }
            }

            return Highest;
        }

        // Gives a condition the rules of the content of its name when it carries none of its own, and links it to that content in any case.
        // A duration the condition carries, such as the rounds of a spell, is kept.
        public static void Ensure(RollCondition GivenCondition)
        {
            if (GivenCondition == null)
            {
                return;
            }

            Condition Asset;
            if (!LifeSimCharacterParams.DicConditionByName.TryGetValue(GivenCondition.Name, out Asset))
            {
                return;
            }

            GivenCondition.Asset = Asset;
            if (HasMechanics(GivenCondition))
            {
                return;
            }

            Asset.ApplyRules(GivenCondition);
        }

        // Whether what gives the condition says itself what it does, apart from how long it lasts, the flags it adds and the creature it protects.
        public static bool HasMechanics(RollCondition Condition)
        {
            return !string.IsNullOrEmpty(Condition.Status) || !string.IsNullOrEmpty(Condition.Circumstance) || Condition.CircumstanceValue > 0 || Condition.Actions > 0 || Condition.FlatCheck > 0
                || Condition.CastCheck > 0 || Condition.SightCheck > 0 || Condition.Speed > 0 || Condition.LosesReaction || Condition.Help
                || Condition.PreventsActions || Condition.EndsOnDamage || Condition.Weight > 0f || !string.IsNullOrEmpty(Condition.WeaknessTypes);
        }

        public static bool Listed(string List, string Name)
        {
            if (string.IsNullOrEmpty(List) || string.IsNullOrEmpty(Name))
            {
                return false;
            }

            string[] ArrayParts = List.Split(',');
            for (int P = 0; P < ArrayParts.Length; P++)
            {
                if (string.Equals(ArrayParts[P].Trim(), Name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // True when a condition's list of rolls counts for the roll: it names the roll, or it names every check and the roll isn't an attribute, whose penalty also lowers damage.
        public static bool AffectsRoll(string List, string Roll)
        {
            return Listed(List, Roll) || (Listed(List, ChecksRollName) && !IsAttribute(Roll));
        }

        public static bool IsAttribute(string Roll)
        {
            return Array.IndexOf(ArrayAttributeName, Roll) >= 0;
        }

        public static bool Harms(RollCondition Condition)
        {
            Ensure(Condition);
            if (Condition.Scope == "Sight" || Condition.Help)
            {
                return false;
            }

            return !string.IsNullOrEmpty(Condition.Status) || !string.IsNullOrEmpty(Condition.Circumstance) || !string.IsNullOrEmpty(Condition.Flag) || Condition.Actions > 0 || Condition.Speed > 0
                || Condition.FlatCheck > 0 || Condition.CastCheck > 0 || Condition.SightCheck > 0 || Condition.LosesReaction || Condition.PreventsActions;
        }
    }
}
