using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class TriangleShotEffect : ActionEffect
    {
        private string _StancePath = "";

        public TriangleShotEffect()
            : base("Triangle Shot")
        {
        }

        private EncounterManeuver CreateManeuver(CharacterCapability Capability)
        {
            return new TriangleShotRules(_StancePath, Capability.RelativePath);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver(Capability).CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(Capability), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(Capability), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver(Capability));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StancePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new TriangleShotEffect { _StancePath = BR.ReadString() };
        }

        #region Properties

        [Category("Strike")]
        [Description("Capability path of the stance that supplies the eligible bow.")]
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

        #endregion
    }

    internal sealed class TriangleShotRules : EncounterManeuver
    {
        private readonly string StancePath;
        private readonly string CapabilityPath;

        internal TriangleShotRules(string StancePath, string CapabilityPath)
            : base(true)
        {
            this.StancePath = StancePath;
            this.CapabilityPath = CapabilityPath;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained() && GetStanceBow(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon Bow = GetStanceBow(Character);
            return Bow != null && Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, Bow);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon Bow = GetStanceBow(Character);
            List<int> ListNatural = new List<int> { Natural, RandomHelper.Next(20) + 1, RandomHelper.Next(20) + 1 };
            EncounterCombinedStrikes Shots = Fight.Strikes.StartCombinedStrikes(Character, Target, Bow, ListNatural, "Triangle Shot", 2, 2, true);
            Fight.StartSequence(new TriangleShotHitEffects(Fight, Character, Target, Shots, ListNatural.Count, CapabilityPath), Character);
        }

        private Weapon GetStanceBow(PlayerCharacter Character)
        {
            if (!Character.Combat.IsInStance(StancePath))
            {
                return null;
            }
            Weapon Bow = Character.Combat.GetStanceStrikeWeapon(StancePath);
            if (Bow != null && Bow.WeaponType == Weapon.WeaponTypes.Range && Bow.FarRange > 0f && (Bow.Reload <= 0 || Character.Combat.Loaded))
            {
                return Bow;
            }
            return null;
        }

        // What Triangle Shot adds once its three Strikes are made.
        private sealed class TriangleShotHitEffects : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly PlayerCharacter Attacker;
            private readonly PlayerCharacter Target;
            private readonly EncounterCombinedStrikes Shots;
            private readonly int ShotCount;
            private readonly string CapabilityPath;

            public TriangleShotHitEffects(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, EncounterCombinedStrikes Shots, int ShotCount, string CapabilityPath)
            {
                this.Fight = Fight;
                this.Attacker = Attacker;
                this.Target = Target;
                this.Shots = Shots;
                this.ShotCount = ShotCount;
                this.CapabilityPath = CapabilityPath;
            }

            public override void PlayStages()
            {
                if (!Shots.IsComplete)
                {
                    return;
                }

                IsComplete = true;
                int Hits = 0;
                int HitDamage = 0;
                foreach (StrikeRoll ShotRoll in Shots.ListRoll)
                {
                    if (ShotRoll.Hit)
                    {
                        Hits++;
                        HitDamage += ShotRoll.DamageDealt;
                    }
                }

                if (Hits > 0)
                {
                    // The shots count as a pair of Strikes on one target, named after this capability.
                    Fight.ActivateStrikePairSkills(Attacker, Target, Target, HitDamage, CapabilityPath);
                }

                if (Hits == ShotCount && !Target.Combat.Dead)
                {
                    if (LifeSimCombatOperations.AddPersistentDamage(Target, new DamagePacket { Type = "Bleed", Count = 3, Faces = 6, When = "Persistent" }, Attacker))
                    {
                        Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" takes ").AddNumber("3d6").AddText(" persistent bleed damage."));
                    }
                }
            }
        }
    }
}
