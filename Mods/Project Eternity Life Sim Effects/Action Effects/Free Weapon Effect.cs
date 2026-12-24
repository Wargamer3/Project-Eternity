using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character releases the melee weapon that has the capability: it fights on its own at the end of each turn of the character, until it falls to the ground.
    public sealed class FreeWeaponEffect : ActionEffect
    {
        public const string Name = "Free Weapon";
        // How many rounds of the fight the AI counts on.
        private const int ExpectedRoundsAI = 3;
        private const int ActionsPerTurn = 3;

        private int _AttackModifier = 24;
        private int _FlySpeedFeet = 40;
        private int _FallDifficulty = 6;
        private int _WaitMinutes = 10;

        public FreeWeaponEffect()
            : base(Name)
        {
        }

        private FreedWeaponRules CreateRules()
        {
            return new FreedWeaponRules(_AttackModifier, _FlySpeedFeet, _FallDifficulty, _WaitMinutes);
        }

        private FreeWeaponAction CreateAction(CharacterCapability Capability)
        {
            return new FreeWeaponAction(Capability, CreateRules());
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, CreateAction(Capability));
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, CreateAction(Capability));
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, CreateAction(Params.ActivationContext.ActivatedAction));
        }

        // The AI releases its weapon when the Strikes that weapon makes on its own are worth more than those the wielder gives up, now and with the other weapon it holds.
        public override bool PreviewForAI()
        {
            PlayerCharacter Wielder = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            FreeWeaponAction FreeAction = CreateAction(Capability);
            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAIWeaponTarget(Wielder.Combat.CombatEncounter, Wielder, Capability, FreeAction, Target);
            if (Selection == null)
            {
                return true;
            }

            Weapon OtherWeapon = GetAIOtherWeapon(Wielder, Selection.Weapon);
            if (OtherWeapon == null)
            {
                return true;
            }

            PlayerCharacter Striker = new FreedWeapon(Selection.Weapon, Wielder, CreateRules()).CreateStriker();
            string DamageType = StrikeChoiceAI.GetAIStrikeType(Striker, Selection.Weapon, Target);
            int FreedDamage = StrikeValueAI.GetAIHitDamage(Striker, Target, Selection.Weapon, DamageType) * CountAIFreedRounds();
            int DamageGivenUpNow = GetAIDamageGivenUp(Wielder, Target, Selection.Weapon, OtherWeapon, Wielder.Combat.ActionsLeft, Wielder.Combat.ActionsLeft - Capability.ActionCost);
            int DamageGivenUpLater = GetAIDamageGivenUp(Wielder, Target, Selection.Weapon, OtherWeapon, ActionsPerTurn, ActionsPerTurn);
            Params.AIActionPreview.ExpectedDamage = Math.Max(0, FreedDamage - DamageGivenUpNow - DamageGivenUpLater * (ExpectedRoundsAI - 1));
            return true;
        }

        // The rounds the weapon stays in the air on average, within those of the fight.
        private int CountAIFreedRounds()
        {
            return Math.Min(ExpectedRoundsAI, 20 / Math.Max(1, _FallDifficulty - 1));
        }

        private static int GetAIDamageGivenUp(PlayerCharacter Wielder, PlayerCharacter Target, Weapon ReleasedWeapon, Weapon OtherWeapon, int ActionsBefore, int ActionsAfter)
        {
            int DamageBefore = StrikeValueAI.GetAITurnDamage(Wielder, Target, ReleasedWeapon, ActionsBefore);
            return Math.Max(0, DamageBefore - StrikeValueAI.GetAITurnDamage(Wielder, Target, OtherWeapon, ActionsAfter));
        }

        // The weapon in its other hand, without which the AI keeps the one it would release. Null when it holds no other.
        private static Weapon GetAIOtherWeapon(PlayerCharacter Wielder, Weapon ReleasedWeapon)
        {
            foreach (Weapon HeldWeapon in Wielder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon != ReleasedWeapon)
                {
                    return HeldWeapon;
                }
            }

            return null;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackModifier);
            BW.Write(_FlySpeedFeet);
            BW.Write(_FallDifficulty);
            BW.Write(_WaitMinutes);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            FreeWeaponEffect NewEffect = new FreeWeaponEffect();

            NewEffect._AttackModifier = BR.ReadInt32();
            NewEffect._FlySpeedFeet = BR.ReadInt32();
            NewEffect._FallDifficulty = BR.ReadInt32();
            NewEffect._WaitMinutes = BR.ReadInt32();

            return NewEffect;
        }

        private sealed class FreeWeaponAction : EncounterWeaponAction
        {
            private readonly CharacterCapability Capability;
            private readonly FreedWeaponRules Rules;

            public FreeWeaponAction(CharacterCapability Capability, FreedWeaponRules Rules)
                : base(Targets.Own)
            {
                this.Capability = Capability;
                this.Rules = Rules;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm() && Fight.AllowsOtherAction(Character);
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (!Selection.Weapon.GivesCapability(Capability) || Selection.Weapon.WeaponType != Weapon.WeaponTypes.Melee)
                {
                    return false;
                }

                return WeaponGrip.CanLose(Character, Selection.Weapon) && Character.Combat.CombatEncounter.FreedWeapons.CanFree(Character, Selection.Weapon);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Encounter.FreedWeapons.Free(Character, Selection.Weapon, Rules);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" releases ").AddAction(Selection.Weapon.Name).AddText(", which fights on its own."));
            }
        }

        #region Properties

        [Category("Free Weapon")]
        [Description("Attack modifier of the weapon while it fights on its own, before the bonus of its potency.")]
        [DefaultValue(24)]
        public int AttackModifier
        {
            get
            {
                return _AttackModifier;
            }
            set
            {
                _AttackModifier = value;
            }
        }

        [Category("Free Weapon")]
        [Description("How far in feet the weapon flies with each of its two actions. It Strikes instead of its second flight when its enemy is within reach.")]
        [DefaultValue(40)]
        public int FlySpeedFeet
        {
            get
            {
                return _FlySpeedFeet;
            }
            set
            {
                _FlySpeedFeet = value;
            }
        }

        [Category("Free Weapon")]
        [Description("DC of the flat check the weapon makes after its actions of each round. It falls to the ground on a failure.")]
        [DefaultValue(6)]
        public int FallDifficulty
        {
            get
            {
                return _FallDifficulty;
            }
            set
            {
                _FallDifficulty = value;
            }
        }

        [Category("Free Weapon")]
        [Description("Minutes before the weapon can be released again once it fell to the ground.")]
        [DefaultValue(10)]
        public int WaitMinutes
        {
            get
            {
                return _WaitMinutes;
            }
            set
            {
                _WaitMinutes = value;
            }
        }

        #endregion
    }
}
