using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum CombatDisposition { Neutral, Allied, Hostile, }

    public sealed class CombatFactionDispositionRule
    {
        public readonly string FirstFaction;
        public readonly string SecondFaction;
        public readonly CombatDisposition Disposition;

        public CombatFactionDispositionRule(string FirstFaction, string SecondFaction, CombatDisposition Disposition)
        {
            this.FirstFaction = FirstFaction;
            this.SecondFaction = SecondFaction;
            this.Disposition = Disposition;
        }
    }

    public sealed class CombatRelations
    {
        private readonly Dictionary<string, Dictionary<string, CombatDisposition>> DispositionByFaction;

        public CombatRelations()
        {
            DispositionByFaction = new Dictionary<string, Dictionary<string, CombatDisposition>>(StringComparer.OrdinalIgnoreCase);
            SetFactionDisposition("Hero", "Monster", CombatDisposition.Hostile);
        }

        public void SetFactionDisposition(string FirstFaction, string SecondFaction, CombatDisposition Disposition)
        {
            FirstFaction = NormalizeFactionId(FirstFaction);
            SecondFaction = NormalizeFactionId(SecondFaction);
            if (!Enum.IsDefined(typeof(CombatDisposition), Disposition))
            {
                throw new ArgumentOutOfRangeException(nameof(Disposition));
            }

            SetDirectedDisposition(FirstFaction, SecondFaction, Disposition);
            SetDirectedDisposition(SecondFaction, FirstFaction, Disposition);
        }

        public void LoadFromFile(string FilePath)
        {
            Load(File.ReadAllLines(FilePath));
        }

        public void Load(IEnumerable<string> Lines)
        {
            IList<CombatFactionDispositionRule> ListRules = ParseRules(Lines);
            DispositionByFaction.Clear();
            SetFactionDisposition("Hero", "Monster", CombatDisposition.Hostile);
            foreach (CombatFactionDispositionRule ActiveRule in ListRules)
            {
                SetFactionDisposition(ActiveRule.FirstFaction, ActiveRule.SecondFaction, ActiveRule.Disposition);
            }
        }

        public static IList<CombatFactionDispositionRule> ParseRules(IEnumerable<string> Lines)
        {
            if (Lines == null)
            {
                throw new ArgumentNullException(nameof(Lines));
            }

            List<CombatFactionDispositionRule> ListRules = new List<CombatFactionDispositionRule>();
            int LineNumber = 0;
            foreach (string ActiveLine in Lines)
            {
                LineNumber++;
                if (string.IsNullOrWhiteSpace(ActiveLine) || ActiveLine.TrimStart().StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] ArrayValues = ActiveLine.Split(',');
                if (ArrayValues.Length != 3)
                {
                    throw new FormatException("Combat relation line " + LineNumber + " must contain two faction IDs and a disposition.");
                }

                string FirstFaction = NormalizeFactionId(ArrayValues[0]);
                string SecondFaction = NormalizeFactionId(ArrayValues[1]);
                CombatDisposition Disposition;
                if (!Enum.TryParse(ArrayValues[2].Trim(), true, out Disposition) || !Enum.IsDefined(typeof(CombatDisposition), Disposition))
                {
                    throw new FormatException("Combat relation line " + LineNumber + " has an invalid disposition.");
                }

                ListRules.Add(new CombatFactionDispositionRule(FirstFaction, SecondFaction, Disposition));
            }

            return ListRules;
        }

        public static string LoadCharacterFactionId(string CharacterFilePath)
        {
            string FactionFilePath = Path.ChangeExtension(CharacterFilePath, ".pfc");
            if (!File.Exists(FactionFilePath))
            {
                return string.Empty;
            }

            string FactionId = File.ReadAllText(FactionFilePath).Trim();
            if (string.IsNullOrEmpty(FactionId))
            {
                return string.Empty;
            }
            else
            {
                return NormalizeFactionId(FactionId);
            }
        }

        public static void SaveCharacterFactionId(string CharacterFilePath, string FactionId)
        {
            string FactionFilePath = Path.ChangeExtension(CharacterFilePath, ".pfc");
            if (string.IsNullOrWhiteSpace(FactionId))
            {
                if (File.Exists(FactionFilePath))
                {
                    File.Delete(FactionFilePath);
                }

                return;
            }

            File.WriteAllText(FactionFilePath, NormalizeFactionId(FactionId));
        }

        public static string NormalizeFactionId(string FactionId)
        {
            if (string.IsNullOrWhiteSpace(FactionId))
            {
                throw new ArgumentException("Combat faction identifiers cannot be empty.", nameof(FactionId));
            }

            string NormalizedFactionId = FactionId.Trim();
            if (NormalizedFactionId.IndexOfAny(new[] { ',', '\r', '\n' }) >= 0)
            {
                throw new ArgumentException("Combat faction identifiers cannot contain commas or line breaks.", nameof(FactionId));
            }

            return NormalizedFactionId;
        }

        public CombatDisposition GetFactionDisposition(string FirstFaction, string SecondFaction)
        {
            if (string.IsNullOrWhiteSpace(FirstFaction) || string.IsNullOrWhiteSpace(SecondFaction))
            {
                return CombatDisposition.Neutral;
            }

            FirstFaction = NormalizeFactionId(FirstFaction);
            SecondFaction = NormalizeFactionId(SecondFaction);
            Dictionary<string, CombatDisposition> DicDispositionByOtherFaction;
            CombatDisposition Disposition;
            if (DispositionByFaction.TryGetValue(FirstFaction, out DicDispositionByOtherFaction) && DicDispositionByOtherFaction.TryGetValue(SecondFaction, out Disposition))
            {
                return Disposition;
            }

            if (string.Equals(FirstFaction, SecondFaction, StringComparison.OrdinalIgnoreCase))
            {
                return CombatDisposition.Allied;
            }
            else
            {
                return CombatDisposition.Neutral;
            }
        }

        // True when the creatures are enemies that can still fight each other: a creature at 0 Hit Points is no longer hostile.
        public bool IsHostile(PlayerCharacter First, PlayerCharacter Second)
        {
            if (First == null || Second == null || First.CurrentHP <= 0 || Second.CurrentHP <= 0)
            {
                return false;
            }

            if (First.Combat.HasFlag(ConditionRules.TurnedToStoneFlag) || Second.Combat.HasFlag(ConditionRules.TurnedToStoneFlag))
            {
                return false;
            }

            return IsEnemy(First, Second);
        }

        // True when the creatures are on opposing sides, whatever their Hit Points, as a foe that just fell.
        public bool IsEnemy(PlayerCharacter First, PlayerCharacter Second)
        {
            if (First == null || Second == null || First == Second)
            {
                return false;
            }

            // An image is nothing to one that sees through it.
            if (IllusionExamination.IsNothingTo(First, Second) || IllusionExamination.IsNothingTo(Second, First))
            {
                return false;
            }

            if (SpellDeceit.TakesForFriend(First, Second))
            {
                return false;
            }

            if (SpellDeceit.TakesForFoe(First, Second))
            {
                return true;
            }

            // A creature that treats no one as its ally, such as a confused one, is hostile to every other creature it acts against.
            if (ConditionRules.HasNoAllies(First))
            {
                return true;
            }

            CharacterRelationship FirstRelationship;
            if (First.DicRelationshipByCharacter.TryGetValue(Second, out FirstRelationship) && FirstRelationship.Status == RelationshipStatus.Hated)
            {
                return true;
            }

            CharacterRelationship SecondRelationship;
            if (Second.DicRelationshipByCharacter.TryGetValue(First, out SecondRelationship) && SecondRelationship.Status == RelationshipStatus.Hated)
            {
                return true;
            }

            return GetFactionDisposition(FactionOf(First), FactionOf(Second)) == CombatDisposition.Hostile;
        }

        // True when the creatures come from opposing sides, whoever controls them now.
        public bool AreSidesHostile(PlayerCharacter First, PlayerCharacter Second)
        {
            return GetFactionDisposition(OwnFactionOf(First), OwnFactionOf(Second)) == CombatDisposition.Hostile;
        }

        public bool IsAllied(PlayerCharacter First, PlayerCharacter Second)
        {
            if (First == null || Second == null || First.CurrentHP <= 0 || Second.CurrentHP <= 0)
            {
                return false;
            }

            return IsAlly(First, Second);
        }

        // True when the creatures are on the same side, whatever their Hit Points, as an ally that just fell.
        public bool IsAlly(PlayerCharacter First, PlayerCharacter Second)
        {
            if (First == null || Second == null || First == Second || ConditionRules.TreatsNoneAsAlly(First) || ConditionRules.DistrustsAsSharer(First, Second))
            {
                return false;
            }

            if (SpellDeceit.TakesForFoe(First, Second))
            {
                return false;
            }

            CharacterRelationship FirstRelationship;
            if (First.DicRelationshipByCharacter.TryGetValue(Second, out FirstRelationship) && FirstRelationship.Status == RelationshipStatus.Hated)
            {
                return false;
            }

            CharacterRelationship SecondRelationship;
            if (Second.DicRelationshipByCharacter.TryGetValue(First, out SecondRelationship) && SecondRelationship.Status == RelationshipStatus.Hated)
            {
                return false;
            }

            return GetFactionDisposition(FactionOf(First), FactionOf(Second)) == CombatDisposition.Allied;
        }

        public bool IsAlliedForSupport(PlayerCharacter First, PlayerCharacter Second)
        {
            if (First == null || Second == null || First == Second)
            {
                return false;
            }

            CharacterRelationship FirstRelationship;
            if (First.DicRelationshipByCharacter.TryGetValue(Second, out FirstRelationship) && FirstRelationship.Status == RelationshipStatus.Hated)
            {
                return false;
            }

            CharacterRelationship SecondRelationship;
            if (Second.DicRelationshipByCharacter.TryGetValue(First, out SecondRelationship) && SecondRelationship.Status == RelationshipStatus.Hated)
            {
                return false;
            }

            return GetFactionDisposition(FactionOf(First), FactionOf(Second)) == CombatDisposition.Allied;
        }

        private void SetDirectedDisposition(string Faction, string OtherFaction, CombatDisposition Disposition)
        {
            Dictionary<string, CombatDisposition> DicDispositionByOtherFaction;
            if (!DispositionByFaction.TryGetValue(Faction, out DicDispositionByOtherFaction))
            {
                DicDispositionByOtherFaction = new Dictionary<string, CombatDisposition>(StringComparer.OrdinalIgnoreCase);
                DispositionByFaction.Add(Faction, DicDispositionByOtherFaction);
            }

            DicDispositionByOtherFaction[OtherFaction] = Disposition;
        }

        private static string FactionOf(PlayerCharacter Character)
        {
            // A minion, such as an animal companion, belongs to its master's side.
            if (Character.Combat.Owner != null)
            {
                return FactionOf(Character.Combat.Owner);
            }

            // A creature under control sides with the one that controls it.
            PlayerCharacter Leader = ControlledCreature.GetLeader(Character);
            if (Leader != null)
            {
                return OwnFactionOf(Leader);
            }

            return OwnFactionOf(Character);
        }

        // The side of the creature, whoever controls it.
        private static string OwnFactionOf(PlayerCharacter Character)
        {
            if (Character.Combat.Owner != null)
            {
                return OwnFactionOf(Character.Combat.Owner);
            }

            if (string.IsNullOrWhiteSpace(Character.Combat.CombatFactionId))
            {
                return Character.Combat.Side.ToString();
            }
            else
            {
                return Character.Combat.CombatFactionId;
            }
        }
    }
}
