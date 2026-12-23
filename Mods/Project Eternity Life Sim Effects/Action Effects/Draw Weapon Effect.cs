using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character draws a weapon it carries, and puts away what it holds when its hands aren't free for it.
    public sealed class DrawWeaponEffect : ActionEffect
    {
        public const string Name = "Draw Weapon";

        public DrawWeaponEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, new DrawRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, new DrawRules());
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, new DrawRules());
        }

        public override bool PreviewForAI()
        {
            EncounterWeaponActionAI.PreviewAIWeaponInHand(Params, new DrawRules());
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new DrawWeaponEffect();
        }

        private sealed class DrawRules : EncounterWeaponAction
        {
            public DrawRules()
                : base(Targets.Carried)
            {
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                return CarriedWeapons.CanDraw(Character, Selection.Weapon, AthleticsManeuverRules.CountFreeHands(Fight, Character));
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                CombatLogLine DrawLine = new CombatLogLine().AddCombatant(Character);
                foreach (Weapon PutAwayWeapon in CarriedWeapons.Draw(Character, Selection.Weapon, AthleticsManeuverRules.CountFreeHands(Encounter.Fight, Character)))
                {
                    DrawLine.AddText(" puts away ").AddAction(PutAwayWeapon.Name).AddText(" and");
                }

                Encounter.Fight.Report(DrawLine.AddText(" draws ").AddAction(Selection.Weapon.Name).AddText("."));
            }
        }
    }
}
