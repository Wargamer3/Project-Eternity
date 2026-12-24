using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum AreaStrikeShapes { Cone, Line }

    /// <summary>
    /// Strikes every character in a cone or a line with the Strike of a stance. Holds the whole action: who can use it, who it hits and how the Strikes are made.
    /// </summary>
    public sealed class StanceAreaStrike
    {
        private readonly string StancePath;
        private readonly int ConeFeet;
        private readonly int LineFeet;
        private readonly int LineWidthFeet;

        public StanceAreaStrike(string StancePath, int ConeFeet, int LineFeet, int LineWidthFeet)
        {
            this.StancePath = StancePath;
            this.ConeFeet = ConeFeet;
            this.LineFeet = LineFeet;
            this.LineWidthFeet = LineWidthFeet;
        }

        public float GetReachFeet(AreaStrikeShapes Shape)
        {
            switch (Shape)
            {
                case AreaStrikeShapes.Cone:
                    return ConeFeet;

                case AreaStrikeShapes.Line:
                    return LineFeet;

                default:
                    return 0f;
            }
        }

        private bool Contains(AreaStrikeShapes Shape, Vector3 AimDirection, Vector3 TargetOffset)
        {
            float Reach = PracticeMath.ToUnits(GetReachFeet(Shape));
            float Along = Vector3.Dot(TargetOffset, AimDirection);
            if (Along <= 0f || Along > Reach + .01f)
            {
                return false;
            }

            if (Shape == AreaStrikeShapes.Cone)
            {
                float DistanceSquared = TargetOffset.LengthSquared();

                return DistanceSquared <= Reach * Reach + .01f && Along * Along >= DistanceSquared * .5f;
            }

            float HalfWidth = PracticeMath.ToUnits(LineWidthFeet * .5f);

            return (TargetOffset - AimDirection * Along).LengthSquared() <= HalfWidth * HalfWidth;
        }

        public bool CanUse(PlayerCharacter Striker, CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;

            return Encounter.CanAct(Striker) && Encounter.HasEncounterCapability(Striker, Capability) && Striker.Combat.ActionsLeft >= Capability.ActionCost
                && !Striker.Combat.IsRestrained() && Striker.Combat.IsInStance(StancePath);
        }

        public List<PlayerCharacter> GetTargets(PlayerCharacter Striker, AreaStrikeShapes Shape, Vector3 AimPosition)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            Vector3 AimOffset = AimPosition - Striker.Position;
            float LengthSquared = AimOffset.LengthSquared();
            if (LengthSquared < .01f || !float.IsFinite(LengthSquared))
            {
                return ListTarget;
            }

            Skirmish Fight = Striker.Combat.CombatEncounter.Fight;
            Vector3 AimDirection = Vector3.Normalize(AimOffset);
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Striker && Combatant.CurrentHP > 0 && Contains(Shape, AimDirection, CombatFrame.PositionSeenBy(Striker, Combatant) - Striker.Position)
                    && Fight.HasLineOfEffect(Striker, Combatant))
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        public bool Use(PlayerCharacter Striker, CharacterCapability Capability, AreaStrikeShapes Shape, Vector3 AimPosition, bool UseLethalDamage)
        {
            if (!CanUse(Striker, Capability))
            {
                return false;
            }

            Vector3 AimOffset = AimPosition - Striker.Position;
            float LengthSquared = AimOffset.LengthSquared();
            float ReachFeet = GetReachFeet(Shape);
            Weapon StanceAttack = Striker.Combat.GetStanceStrikeWeapon(StancePath);
            if (ReachFeet <= 0f || LengthSquared < .01f || !float.IsFinite(LengthSquared) || StanceAttack == null || !Striker.Combat.AllowsStrike(StanceAttack))
            {
                return false;
            }

            List<PlayerCharacter> ListTarget = GetTargets(Striker, Shape, AimPosition);
            // Each Strike reveals the striker as it is rolled.
            Striker.Combat.SpendStealthyEncounterActions(Capability.ActionCost);
            Skirmish Fight = Striker.Combat.CombatEncounter.Fight;
            CreatureAction AreaAction = new CreatureAction(Fight, Striker, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(AreaAction, new AreaTargetStrikes(Fight, Striker, Capability.Name, StancePath, StanceAttack, ReachFeet, UseLethalDamage, ListTarget));

            return true;
        }

        /// <summary>
        /// One Strike per target, in order. The Strikes stop when the striker falls, is restrained or leaves the stance.
        /// </summary>
        private sealed class AreaTargetStrikes : EncounterSequence
        {
            public enum Stages { StartStrike, WaitForStrike }

            private readonly Skirmish Fight;
            private readonly PlayerCharacter Striker;
            private readonly string CapabilityName;
            private readonly string StancePath;
            private readonly Weapon StanceAttack;
            private readonly float ReachFeet;
            private readonly bool UseLethalDamage;
            private readonly List<PlayerCharacter> ListTarget;
            private Stages Stage;
            private int NextTargetIndex;
            private EncounterStrike AreaStrike;
            private int StrikeCount;
            private int TotalDamage;

            public AreaTargetStrikes(Skirmish Fight, PlayerCharacter Striker, string CapabilityName, string StancePath, Weapon StanceAttack, float ReachFeet, bool UseLethalDamage,
                List<PlayerCharacter> ListTarget)
            {
                this.Fight = Fight;
                this.Striker = Striker;
                this.CapabilityName = CapabilityName;
                this.StancePath = StancePath;
                this.StanceAttack = StanceAttack;
                this.ReachFeet = ReachFeet;
                this.UseLethalDamage = UseLethalDamage;
                this.ListTarget = ListTarget;
                Stage = Stages.StartStrike;
            }

            public override void PlayStages()
            {
                while (!IsComplete)
                {
                    if (Stage == Stages.StartStrike)
                    {
                        StartNextStrike();
                    }

                    if (Stage == Stages.WaitForStrike)
                    {
                        if (!AreaStrike.IsComplete)
                        {
                            return;
                        }

                        TotalDamage += AreaStrike.DamageDealt;
                        Stage = Stages.StartStrike;
                    }
                }
            }

            private void StartNextStrike()
            {
                if (NextTargetIndex == 0 && StrikeCount == 0)
                {
                    // The stance's action first, then each of its Strikes.
                    Fight.Report(new CombatLogLine().AddCombatant(Striker).AddText(" used ").AddAction(CapabilityName).AddText("."));
                }
                if (NextTargetIndex >= ListTarget.Count || Striker.CurrentHP <= 0 || Striker.Combat.IsRestrained() || !Striker.Combat.IsInStance(StancePath))
                {
                    Striker.Combat.StrikesThisTurn += StrikeCount;
                    Fight.LastDamage = TotalDamage;
                    IsComplete = true;
                    return;
                }

                PlayerCharacter AreaTarget = ListTarget[NextTargetIndex];
                NextTargetIndex++;
                if (AreaTarget.CurrentHP > 0 && Fight.HasLineOfEffect(Striker, AreaTarget))
                {
                    AreaStrike = Fight.Strikes.StartAreaStrike(Striker, AreaTarget, StanceAttack, RandomHelper.Next(20) + 1, CapabilityName, ReachFeet, UseLethalDamage);
                    StrikeCount++;
                    if (AreaStrike != null)
                    {
                        Stage = Stages.WaitForStrike;
                    }
                }
            }
        }
    }
}
