using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StanceRepositionStrikeEffect : ActionEffect
    {
        private string _StancePath = "";
        private int _DistanceFeet = 10;
        private bool _AllowsThroughAttacker;

        public StanceRepositionStrikeEffect()
            : base("Stance Reposition Strike")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new RepositionStrike(_StancePath, _DistanceFeet, _AllowsThroughAttacker);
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
            BW.Write(_DistanceFeet);
            BW.Write(_AllowsThroughAttacker);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new StanceRepositionStrikeEffect
            {
                _StancePath = BR.ReadString(),
                _DistanceFeet = BR.ReadInt32(),
                _AllowsThroughAttacker = BR.ReadBoolean()
            };
        }

        private sealed class RepositionStrike : EncounterManeuver
        {
            private readonly string StancePath;
            private readonly int DistanceFeet;
            private readonly bool AllowsThroughAttacker;

            public RepositionStrike(string StancePath, int DistanceFeet, bool AllowsThroughAttacker)
                : base(true)
            {
                this.StancePath = StancePath;
                this.DistanceFeet = DistanceFeet;
                this.AllowsThroughAttacker = AllowsThroughAttacker;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return Character.Combat.IsInStance(StancePath) && !Character.Combat.IsRestrained() && Character.Combat.GetStanceStrikeWeapon(StancePath) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return CanUse(Character) && Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, Character.Combat.GetStanceStrikeWeapon(StancePath));
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon Attack = Character.Combat.GetStanceStrikeWeapon(StancePath);
                EncounterStrike RepositioningStrike = Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, Attack.Name, null, false, false);
                if (RepositioningStrike != null)
                {
                    Fight.StartSequence(new StrikeReposition(RepositioningStrike, DistanceFeet, AllowsThroughAttacker), Character);
                }
            }
        }

        // The Reposition offered to the attacker once the Strike has damaged its target.
        private sealed class StrikeReposition : EncounterSequence
        {
            private readonly EncounterStrike RepositioningStrike;
            private readonly int DistanceFeet;
            private readonly bool AllowsThroughAttacker;

            public StrikeReposition(EncounterStrike RepositioningStrike, int DistanceFeet, bool AllowsThroughAttacker)
            {
                this.RepositioningStrike = RepositioningStrike;
                this.DistanceFeet = DistanceFeet;
                this.AllowsThroughAttacker = AllowsThroughAttacker;
            }

            public override void PlayStages()
            {
                if (!RepositioningStrike.IsComplete)
                {
                    return;
                }

                IsComplete = true;
                StrikeContext Context = RepositioningStrike.Context;
                PlayerCharacter Character = Context.Attacker;
                PlayerCharacter Target = Context.Target;
                if (Context.Roll.Hit && Context.Roll.DamageDealt > 0 && Target.CurrentHP > 0)
                {
                    float Reach = PracticeMath.WeaponReach(Context.Attack) + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet);
                    Character.Combat.CombatEncounter.OfferCombatDisplacement(Character, Target, PracticeMath.ToUnits(DistanceFeet), Reach, AllowsThroughAttacker);
                }
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("Capability path for the stance that provides the Strike.")]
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

        [Category("Reposition")]
        [Description("Maximum distance a damaging hit can Reposition the target, in feet.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Reposition")]
        [Description("Allow the target's path to pass through the attacker while requiring a clear destination.")]
        [DefaultValue(false)]
        public bool AllowsThroughAttacker
        {
            get
            {
                return _AllowsThroughAttacker;
            }
            set
            {
                _AllowsThroughAttacker = value;
            }
        }

        #endregion
    }
}
