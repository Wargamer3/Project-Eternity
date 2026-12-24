using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DragonRoarEffect : ActionEffect
    {
        private string _StancePath = "";
        private string _IntimidationProficiency = "";
        private string _CooldownKey = "";

        public DragonRoarEffect()
            : base("Dragon Roar")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new DragonRoarManeuver(_StancePath, _IntimidationProficiency, _CooldownKey);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_IntimidationProficiency);
            BW.Write(_CooldownKey);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new DragonRoarEffect
            {
                _StancePath = BR.ReadString(),
                _IntimidationProficiency = BR.ReadString(),
                _CooldownKey = BR.ReadString(),
            };
        }

        #region Properties

        [Category("Dragon Roar")]
        [Description("Capability path of the required stance. A fused stance that includes it also qualifies.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Dragon Roar")]
        [Description("Skill proficiency used to calculate the roar's saving throw DC.")]
        [DefaultValue("")]
        public string IntimidationProficiency
        {
            get
            {
                return _IntimidationProficiency;
            }
            set
            {
                _IntimidationProficiency = value;
            }
        }

        [Category("Dragon Roar")]
        [Description("Shared identifier for this action's recovery and target immunity.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        #endregion
    }

    internal sealed class DragonRoarManeuver : EncounterManeuver
    {
        private readonly string StancePath;
        private readonly string IntimidationProficiency;
        private readonly string CooldownKey;
        private readonly string ImmunityKey;

        public DragonRoarManeuver(string StancePath, string IntimidationProficiency, string CooldownKey)
            : base(false)
        {
            this.StancePath = StancePath;
            this.IntimidationProficiency = IntimidationProficiency;
            this.CooldownKey = CooldownKey;
            ImmunityKey = CooldownKey + " Immunity";
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return Character.Combat.IsInStance(StancePath) && !Character.Combat.HasAbilityCooldown(CooldownKey);
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return false;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            int Cooldown = RandomHelper.Next(4) + 1;
            Character.Combat.StartAbilityCooldown(CooldownKey, Cooldown, Cooldown / 600d);
            DragonRoarState State = new DragonRoarState(Character, StancePath);
            Character.Combat.AddStanceEffect(State);
            Fight.StartSequence(new DragonRoarSaves(Fight, Character, State, StancePath, ImmunityKey, GetIntimidationDC(Character), Cooldown), Character);
        }

        private int GetIntimidationDC(PlayerCharacter Character)
        {
            int Modifier = Character.CHA + Character.GetProficiencyItemBonus(IntimidationProficiency);
            if (Character.DicProficiencyLevelByName.TryGetValue(IntimidationProficiency, out ProficiencyLink Training)
                && Training.ProficiencyRank > Proficiency.ProficiencyRanks.None)
            {
                Modifier = Training.GetValue(Character);
            }
            int StatusPenalty = Math.Max(Character.Combat.StatusPenalty("CHA"), Character.Combat.StatusPenalty(IntimidationProficiency));
            StatusPenalty = Math.Max(StatusPenalty, Character.Combat.Frightened);
            return 10 + Modifier + Character.ActiveSpells.GetSkillBonus("Intimidation") - StatusPenalty - Character.Combat.CircumstancePenalty(IntimidationProficiency);
        }

        // One Will save per enemy within the roar, in order. The saves stop when the user leaves the stance.
        private sealed class DragonRoarSaves : EncounterSequence
        {
            public enum Stages { StartSave, WaitForSave }

            private readonly Skirmish Fight;
            private readonly PlayerCharacter RoarUser;
            private readonly DragonRoarState State;
            private readonly string StancePath;
            private readonly string ImmunityKey;
            private readonly int DC;
            private readonly int Cooldown;
            private readonly float Radius;
            private readonly List<PlayerCharacter> ListCombatant;
            private Stages Stage;
            private int NextCombatantIndex;
            private PlayerCharacter SaveTarget;
            private DefensiveSave WillSave;
            private int FrightenedCount;

            public DragonRoarSaves(Skirmish Fight, PlayerCharacter RoarUser, DragonRoarState State, string StancePath, string ImmunityKey, int DC, int Cooldown)
            {
                this.Fight = Fight;
                this.RoarUser = RoarUser;
                this.State = State;
                this.StancePath = StancePath;
                this.ImmunityKey = ImmunityKey;
                this.DC = DC;
                this.Cooldown = Cooldown;
                Radius = PracticeMath.ToUnits(15);
                ListCombatant = new List<PlayerCharacter>(Fight.Bodies);
                Stage = Stages.StartSave;
            }

            public override void PlayStages()
            {
                while (!IsComplete)
                {
                    if (Stage == Stages.StartSave)
                    {
                        StartNextSave();
                    }

                    if (Stage == Stages.WaitForSave)
                    {
                        if (!WillSave.HasResult())
                        {
                            return;
                        }

                        ApplySave();
                    }
                }
            }

            private void StartNextSave()
            {
                while (NextCombatantIndex < ListCombatant.Count)
                {
                    PlayerCharacter Combatant = ListCombatant[NextCombatantIndex];
                    NextCombatantIndex++;
                    if (Combatant == RoarUser || Combatant.CurrentHP <= 0 || CombatFrame.Distance(RoarUser, Combatant) > Radius
                        || Combatant.Combat.HasAbilityCooldown(ImmunityKey) || !Fight.HasLineOfEffect(RoarUser, Combatant))
                    {
                        continue;
                    }

                    Combatant.Combat.StartAbilityCooldown(ImmunityKey, 10, 1d / 60d);
                    if (!Fight.Relations.IsHostile(RoarUser, Combatant) || Combatant.Combat.FindCondition("Deafened") != null
                        || Combatant.Combat.IsImmune("Fear") || Combatant.Combat.IsImmune("Mental") || Combatant.Combat.IsImmune("Emotion") || Combatant.Combat.IsImmune("Frightened"))
                    {
                        continue;
                    }

                    int Penalty = Math.Max(Combatant.Combat.StatusPenalty("Will"), Combatant.Combat.StatusPenalty("Save"));
                    Penalty += Math.Max(Combatant.Combat.CircumstancePenalty("Will"), Combatant.Combat.CircumstancePenalty("Save"));
                    SaveTarget = Combatant;
                    List<string> ListConditionName = new List<string>();
                    ListConditionName.Add("Frightened");
                    SaveEffect RoarEffect = new SaveEffect(RoarUser, "Dragon Roar", new List<string>(), ListConditionName, true, Combatant);
                    WillSave = Fight.RollDefensiveSave(RoarEffect, Combatant, "Will", RandomHelper.Next(20) + 1, Combatant.Combat.Will, Penalty, DC, 0);
                    Stage = Stages.WaitForSave;
                    return;
                }

                EndRoar();
            }

            private void ApplySave()
            {
                if (!RoarUser.Combat.IsInStance(StancePath))
                {
                    EndRoar();
                    return;
                }

                switch (WillSave.GetResult().Degree)
                {
                    case StrikeDegree.CriticalFailure:
                        State.AddFear(SaveTarget, 2);
                        FrightenedCount++;
                        break;

                    case StrikeDegree.Failure:
                        State.AddFear(SaveTarget, 1);
                        FrightenedCount++;
                        break;
                }

                Stage = Stages.StartSave;
            }

            private void EndRoar()
            {
                Fight.Report(new CombatLogLine().AddCombatant(RoarUser).AddText(" used ").AddAction("Dragon Roar").AddText(" and frightens ").AddNumber(FrightenedCount).AddText(" enemies. It recovers in ").AddNumber(Cooldown).AddText(" rounds."));
                IsComplete = true;
            }
        }
    }

    internal sealed class DragonRoarTarget
    {
        public readonly PlayerCharacter Creature;
        public readonly ActiveCondition Fear;

        public DragonRoarTarget(PlayerCharacter Creature, ActiveCondition Fear)
        {
            this.Creature = Creature;
            this.Fear = Fear;
        }
    }

    internal sealed class DragonRoarState : ActiveStanceEffect
    {
        private readonly PlayerCharacter RoaringCharacter;
        private readonly List<DragonRoarTarget> ListFrightenedTarget;
        private int DamageBonusTurns = 2;

        public override bool IsFinished
        {
            get
            {
                return DamageBonusTurns == 0 && ListFrightenedTarget.Count == 0;
            }
        }

        public DragonRoarState(PlayerCharacter RoaringCharacter, string StancePath)
            : base(StancePath)
        {
            this.RoaringCharacter = RoaringCharacter;
            ListFrightenedTarget = new List<DragonRoarTarget>();
        }

        public void AddFear(PlayerCharacter Target, int Frightened)
        {
            ActiveCondition Fear = Target.Combat.AddIndependentCondition(new RollCondition { Name = "Frightened", Value = Frightened }, RoaringCharacter);
            ListFrightenedTarget.Add(new DragonRoarTarget(Target, Fear));
        }

        public override void OnTurnStart(PlayerCharacter Combatant)
        {
            if (CombatFrame.Distance(RoaringCharacter, Combatant) > PracticeMath.ToUnits(5))
            {
                return;
            }
            foreach (DragonRoarTarget FrightenedTarget in ListFrightenedTarget)
            {
                if (FrightenedTarget.Creature == Combatant)
                {
                    FrightenedTarget.Fear.Floor = 1;
                }
            }
        }

        public override void OnTurnEnd(PlayerCharacter Combatant)
        {
            if (Combatant == RoaringCharacter && DamageBonusTurns > 0)
            {
                DamageBonusTurns--;
            }

            for (int T = ListFrightenedTarget.Count - 1; T >= 0; T--)
            {
                DragonRoarTarget FrightenedTarget = ListFrightenedTarget[T];
                if (FrightenedTarget.Creature == Combatant)
                {
                    FrightenedTarget.Fear.Floor = 0;
                    if (!Combatant.Combat.Conditions.Contains(FrightenedTarget.Fear))
                    {
                        ListFrightenedTarget.RemoveAt(T);
                    }
                }
            }
        }

        public override void AlterHitDamage(PlayerCharacter Target, StrikeRoll Roll)
        {
            if (DamageBonusTurns > 0 && Target.Combat.Frightened > 0)
            {
                Roll.CircumstanceDamageBonus = Math.Max(Roll.CircumstanceDamageBonus, 4);
                DamageBonusTurns = 0;
            }
        }

        public override void End()
        {
            foreach (DragonRoarTarget FrightenedTarget in ListFrightenedTarget)
            {
                FrightenedTarget.Creature.Combat.EndCondition(FrightenedTarget.Fear);
            }
            ListFrightenedTarget.Clear();
            DamageBonusTurns = 0;
        }
    }
}
