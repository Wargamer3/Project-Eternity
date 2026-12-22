using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StanceGroundEmanationEffect : ActionEffect
    {
        private string _StancePath = "";
        private string _ClassDcProficiency = "";
        private string _CooldownKey = "";
        private int _CooldownDieFaces = 4;
        private int _RadiusFeet = 20;

        public StanceGroundEmanationEffect()
            : base("Stance Ground Emanation")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new GroundEmanationRules(_StancePath, _ClassDcProficiency, _CooldownKey, _CooldownDieFaces, _RadiusFeet);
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
            BW.Write(_ClassDcProficiency);
            BW.Write(_CooldownKey);
            BW.Write(_CooldownDieFaces);
            BW.Write(_RadiusFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new StanceGroundEmanationEffect
            {
                _StancePath = BR.ReadString(),
                _ClassDcProficiency = BR.ReadString(),
                _CooldownKey = BR.ReadString(),
                _CooldownDieFaces = BR.ReadInt32(),
                _RadiusFeet = BR.ReadInt32(),
            };
        }

        private sealed class GroundEmanationRules : EncounterManeuver
        {
            private readonly string StancePath;
            private readonly string ClassDcProficiency;
            private readonly string CooldownKey;
            private readonly int CooldownDieFaces;
            private readonly float Radius;

            public GroundEmanationRules(string StancePath, string ClassDcProficiency, string CooldownKey, int CooldownDieFaces, int RadiusFeet)
                : base(false)
            {
                this.StancePath = StancePath;
                this.ClassDcProficiency = ClassDcProficiency;
                this.CooldownKey = CooldownKey;
                this.CooldownDieFaces = CooldownDieFaces;
                Radius = PracticeMath.ToUnits(RadiusFeet);
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return Character.Combat.IsInStance(StancePath) && !Character.Combat.HasEncounterCooldown(CooldownKey)
                    && Character.DicProficiencyLevelByName.ContainsKey(ClassDcProficiency);
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return false;
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Cooldown = RandomHelper.Next(CooldownDieFaces) + 1;
                Character.Combat.StartEncounterCooldown(CooldownKey, Cooldown);
                int DC = Character.DicProficiencyLevelByName[ClassDcProficiency].GetValue(Character);
                Fight.StartSequence(new GroundEmanationSaves(Fight, Character, Radius, DC, Cooldown), Character);
            }
        }

        // One Fortitude save per grounded creature within the emanation, in order.
        private sealed class GroundEmanationSaves : EncounterSequence
        {
            public enum Stages { StartSave, WaitForSave }

            private readonly Skirmish Fight;
            private readonly PlayerCharacter EmanationUser;
            private readonly float Radius;
            private readonly int DC;
            private readonly int Cooldown;
            private readonly int BaseDamage;
            private readonly List<PlayerCharacter> ListCombatant;
            private Stages Stage;
            private int NextCombatantIndex;
            private PlayerCharacter SaveTarget;
            private DefensiveSave FortitudeSave;
            private int AffectedCount;

            public GroundEmanationSaves(Skirmish Fight, PlayerCharacter EmanationUser, float Radius, int DC, int Cooldown)
            {
                this.Fight = Fight;
                this.EmanationUser = EmanationUser;
                this.Radius = Radius;
                this.DC = DC;
                this.Cooldown = Cooldown;
                BaseDamage = Math.Max(0, EmanationUser.STR);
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
                        if (!FortitudeSave.HasResult())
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
                    if (Combatant == EmanationUser || Combatant.CurrentHP <= 0 || !Combatant.Movement.IsGroundedForCombat()
                        || CombatFrame.Distance(EmanationUser, Combatant) > Radius)
                    {
                        continue;
                    }

                    AffectedCount++;
                    int Penalty = Math.Max(Combatant.Combat.StatusPenalty("Fortitude"), Combatant.Combat.StatusPenalty("Save"));
                    Penalty += Math.Max(Combatant.Combat.CircumstancePenalty("Fortitude"), Combatant.Combat.CircumstancePenalty("Save"));
                    SaveTarget = Combatant;
                    List<string> ListConditionName = new List<string>();
                    ListConditionName.Add("Prone");
                    SaveEffect EmanationEffect = new SaveEffect(EmanationUser, "shaking ground", new List<string>(), ListConditionName, false, Combatant);
                    FortitudeSave = Fight.RollDefensiveSave(EmanationEffect, Combatant, "Fortitude", RandomHelper.Next(20) + 1, Combatant.Combat.Fortitude, Penalty, DC, 0);
                    Stage = Stages.WaitForSave;
                    return;
                }

                Fight.Report(new CombatLogLine().AddCombatant(EmanationUser).AddText(" shakes the ground under ").AddNumber(AffectedCount).AddText(" creatures. The action recovers in ").AddNumber(Cooldown).AddText(" rounds."));
                IsComplete = true;
            }

            private void ApplySave()
            {
                SavingThrowResult SaveResult = FortitudeSave.GetResult();
                int Damage = BaseDamage;
                switch (SaveResult.Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                        Damage = 0;
                        break;

                    case StrikeDegree.Success:
                        Damage /= 2;
                        break;

                    case StrikeDegree.CriticalFailure:
                        Damage *= 2;
                        break;
                }

                if (SaveResult.DamageDivisor > 1)
                {
                    Damage /= SaveResult.DamageDivisor;
                }

                LifeSimCombatOperations.ApplyDamage(SaveTarget, string.Empty, Damage);
                if (SaveResult.Degree == StrikeDegree.Failure || SaveResult.Degree == StrikeDegree.CriticalFailure)
                {
                    SaveTarget.Combat.Prone = true;
                }

                Stage = Stages.StartSave;
            }
        }

        #region Properties

        [Category("Ground Emanation")]
        [Description("Capability path for the stance required to use the emanation.")]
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

        [Category("Ground Emanation")]
        [Description("Proficiency used for the emanation’s saving throw DC.")]
        [DefaultValue("")]
        public string ClassDcProficiency
        {
            get
            {
                return _ClassDcProficiency;
            }
            set
            {
                _ClassDcProficiency = value;
            }
        }

        [Category("Ground Emanation")]
        [Description("Identifier shared by all uses of this cooldown.")]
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

        [Category("Ground Emanation")]
        [Description("Number of faces on the die used to roll the cooldown in rounds.")]
        [DefaultValue(4)]
        public int CooldownDieFaces
        {
            get
            {
                return _CooldownDieFaces;
            }
            set
            {
                _CooldownDieFaces = value;
            }
        }

        [Category("Ground Emanation")]
        [Description("Emanation radius in feet.")]
        [DefaultValue(20)]
        public int RadiusFeet
        {
            get
            {
                return _RadiusFeet;
            }
            set
            {
                _RadiusFeet = value;
            }
        }

        #endregion
    }
}
