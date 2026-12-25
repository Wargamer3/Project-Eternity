using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What conditions and penalties would take from one turn of a creature, for the AI: the share of what it does with the turn, and how much more its foes deal it. What the
    // creature suffers from already isn't counted again, as penalties of the same type don't add up.
    public sealed class HinderedTurnAI
    {
        // The share of a turn, in percent, that goes with one, two or three lost actions: the first one lost is a step or a guard, then come the Strikes.
        private static readonly int[] ArrayLostActionPercent = new int[] { 0, 10, 50, 100 };
        private const int FlatCheckFaces = 20;
        // Each point turns a hit into a miss or a critical hit into a hit once in 10 rolls, about.
        private const int PercentPerPoint = 10;
        private const int LostReactionPercent = 10;
        private const int FeetPerPercent = 5;

        private readonly PlayerCharacter Creature;
        // The attribute of its attacks, whose penalties lower them too.
        private readonly string AttackAttribute;
        private int StatusAttackPenalty;
        private int CircumstanceAttackPenalty;
        private int StatusArmorPenalty;
        private int CircumstanceArmorPenalty;
        private int LostActions;
        // The share of its attacks and spells that a flat check would waste.
        private int WastedPercent;
        private int OtherLossPercent;
        private bool LosesTurn;

        public HinderedTurnAI(PlayerCharacter Creature, Weapon StrikeWeapon)
        {
            this.Creature = Creature;
            AttackAttribute = "STR";
            if (StrikeWeapon != null && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                AttackAttribute = "DEX";
            }
        }

        // Value: the value the condition has on that turn, which goes down for some.
        public void AddCondition(RollCondition GivenCondition, int Value)
        {
            int AddedValue = Value;
            ActiveCondition HeldCondition = Creature.Combat.FindCondition(GivenCondition.Name);
            if (HeldCondition != null)
            {
                AddedValue -= HeldCondition.Value;
            }

            // A condition that only has the creature behave otherwise, as fleeing, shows by its weight.
            bool HasWeight = GivenCondition.Asset != null && GivenCondition.Asset.Weight > 0f;
            if (AddedValue <= 0 || GivenCondition.Help || (!HasWeight && !BattleCondition.Harms(GivenCondition)))
            {
                return;
            }

            int StatusPenalty = Value;
            if (GivenCondition.StatusAmount > 0)
            {
                StatusPenalty = GivenCondition.StatusAmount;
            }

            int CircumstancePenalty = Value;
            if (GivenCondition.CircumstanceValue > 0)
            {
                CircumstancePenalty = GivenCondition.CircumstanceValue;
            }

            AddStatusPenalty(GivenCondition.Status, StatusPenalty);
            AddCircumstancePenalty(GivenCondition.Circumstance, CircumstancePenalty);
            LostActions += Math.Min(GivenCondition.Actions, AddedValue);
            LosesTurn |= GivenCondition.PreventsActions;
            AddFlatCheck(GivenCondition.SightCheck);
            if (GivenCondition.CastCheck > 0 && CastsSpells())
            {
                AddFlatCheck(GivenCondition.CastCheck);
            }

            if (GivenCondition.LosesReaction && !Creature.Combat.LosesReaction())
            {
                OtherLossPercent += LostReactionPercent;
            }

            OtherLossPercent += GivenCondition.Speed / FeetPerPercent;
            if (HasWeight)
            {
                OtherLossPercent += Convert.ToInt32(GivenCondition.Asset.Weight * AddedValue);
            }
        }

        public void AddLostShare(int LostPercent)
        {
            OtherLossPercent += LostPercent;
        }

        public void AddModifier(ActiveSpellModifier GivenModifier)
        {
            if (GivenModifier.Value >= 0)
            {
                return;
            }

            if (GivenModifier.Kind == "Circumstance")
            {
                AddCircumstancePenalty(GivenModifier.Rolls, -GivenModifier.Value);
            }
            else
            {
                AddStatusPenalty(GivenModifier.Rolls, -GivenModifier.Value);
            }
        }

        // False for what takes nothing from a turn of a fight, as a penalty to Perception.
        public bool TakesSomething()
        {
            return GetLostPercent() > 0 || GetExposedPercent() > 0;
        }

        // The share of its turn the creature loses, in percent.
        public int GetLostPercent()
        {
            if (Creature.Combat.PreventsActions())
            {
                return 0;
            }

            if (LosesTurn)
            {
                return 100;
            }

            int HeldStatusPenalty = Math.Max(Creature.Combat.StatusPenalty(RollNames.Attack), Creature.Combat.StatusPenalty(AttackAttribute));
            int AttackPoints = Math.Max(0, StatusAttackPenalty - HeldStatusPenalty);
            AttackPoints += Math.Max(0, CircumstanceAttackPenalty - Creature.Combat.CircumstancePenalty(RollNames.Attack));
            int LostPercent = AttackPoints * PercentPerPoint + WastedPercent + ArrayLostActionPercent[Math.Min(LostActions, ArrayLostActionPercent.Length - 1)] + OtherLossPercent;
            return Math.Min(100, LostPercent);
        }

        // How much more the attacks of its foes deal it, in percent.
        public int GetExposedPercent()
        {
            int ArmorPoints = Math.Max(0, StatusArmorPenalty - Creature.Combat.StatusPenalty("AC"));
            ArmorPoints += Math.Max(0, CircumstanceArmorPenalty - Creature.Combat.CircumstancePenalty("AC"));
            return ArmorPoints * PercentPerPoint;
        }

        private void AddStatusPenalty(string Rolls, int Penalty)
        {
            if (BattleCondition.AffectsRoll(Rolls, RollNames.Attack) || BattleCondition.Listed(Rolls, AttackAttribute))
            {
                StatusAttackPenalty = Math.Max(StatusAttackPenalty, Penalty);
            }

            if (BattleCondition.AffectsRoll(Rolls, "AC"))
            {
                StatusArmorPenalty = Math.Max(StatusArmorPenalty, Penalty);
            }
        }

        private void AddCircumstancePenalty(string Rolls, int Penalty)
        {
            if (BattleCondition.Listed(Rolls, RollNames.Attack))
            {
                CircumstanceAttackPenalty = Math.Max(CircumstanceAttackPenalty, Penalty);
            }

            if (BattleCondition.Listed(Rolls, "AC"))
            {
                CircumstanceArmorPenalty = Math.Max(CircumstanceArmorPenalty, Penalty);
            }
        }

        private void AddFlatCheck(int Difficulty)
        {
            WastedPercent = Math.Max(WastedPercent, Math.Max(0, Difficulty - 1) * 100 / FlatCheckFaces);
        }

        private bool CastsSpells()
        {
            foreach (Spell OwnedSpell in Creature.GetKnownAndPreparedSpells())
            {
                if (!OwnedSpell.IsAction())
                {
                    return true;
                }
            }

            return false;
        }
    }
}
