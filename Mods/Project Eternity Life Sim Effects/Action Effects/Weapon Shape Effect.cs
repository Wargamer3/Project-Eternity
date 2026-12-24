using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character gives the weapon that gives this action the shape of another one, which takes as many hands. The weapon keeps it until it changes again.
    public sealed class WeaponShapeEffect : ActionEffect
    {
        public const string Name = "Weapon Shape";

        private string _OneHandShapePaths = "";
        private string _TwoHandsShapePaths = "";

        public WeaponShapeEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, new ShapeRules(Capability, string.Empty, false));
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            List<ActionPanel> ListShapeChoice = new List<ActionPanel>();
            foreach (string ShapePath in GetShapePaths(Capability))
            {
                ListShapeChoice.Add(new ActionPanelOverworldEncounterWeaponShape(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Params.Owner,
                    Capability, new ShapeRules(Capability, ShapePath, true), ShapePath));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Params.Owner, Capability.Name + "    Choose a shape", ListShapeChoice));
        }

        // The own shape of a weapon that changed comes first, as an empty path.
        public List<string> GetShapePaths(CharacterCapability Capability)
        {
            List<string> ListShapePath = new List<string>();
            foreach (Weapon HeldWeapon in Params.Owner.Combat.GetHeldWeapons())
            {
                if (!HeldWeapon.GivesCapability(Capability))
                {
                    continue;
                }

                if (HeldWeapon.ShapePath.Length > 0)
                {
                    AddShapePath(ListShapePath, string.Empty);
                }

                string ShapePaths = _OneHandShapePaths;
                if (HeldWeapon.GetRequiredHandCount() == 2)
                {
                    ShapePaths = _TwoHandsShapePaths;
                }

                foreach (string ShapePath in ShapePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (ShapePath != HeldWeapon.ShapePath)
                    {
                        AddShapePath(ListShapePath, ShapePath);
                    }
                }
            }

            return ListShapePath;
        }

        private static void AddShapePath(List<string> ListShapePath, string ShapePath)
        {
            if (!ListShapePath.Contains(ShapePath))
            {
                ListShapePath.Add(ShapePath);
            }
        }

        // The AI keeps the shape its weapon has.
        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_OneHandShapePaths);
            BW.Write(_TwoHandsShapePaths);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new WeaponShapeEffect { _OneHandShapePaths = BR.ReadString(), _TwoHandsShapePaths = BR.ReadString() };
        }

        private sealed class ShapeRules : EncounterWeaponAction
        {
            private readonly CharacterCapability Capability;
            private readonly string ShapePath;
            // False until the shape is chosen.
            private readonly bool HasShape;

            public ShapeRules(CharacterCapability Capability, string ShapePath, bool HasShape)
                : base(Targets.Own)
            {
                this.Capability = Capability;
                this.ShapePath = ShapePath;
                this.HasShape = HasShape;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (!Selection.Weapon.GivesCapability(Capability))
                {
                    return false;
                }

                return !HasShape || Selection.Weapon.ShapePath != ShapePath;
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Weapon ShapedWeapon = Selection.Weapon.CreateShape(ShapePath);
                CombinationWeapon.Switch(Character, Selection.Weapon, ShapedWeapon);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" shifts a weapon into ").AddAction(ShapedWeapon.Name).AddText("."));
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Paths of the weapons that a weapon held in one hand can take the shape of, relative to the Weapons folder, without their extension, separated by |.")]
        [DefaultValue("")]
        public string OneHandShapePaths
        {
            get
            {
                return _OneHandShapePaths;
            }
            set
            {
                _OneHandShapePaths = value;
            }
        }

        [Category("Weapon Action")]
        [Description("Paths of the weapons that a weapon held in two hands can take the shape of, relative to the Weapons folder, without their extension, separated by |.")]
        [DefaultValue("")]
        public string TwoHandsShapePaths
        {
            get
            {
                return _TwoHandsShapePaths;
            }
            set
            {
                _TwoHandsShapePaths = value;
            }
        }

        #endregion
    }
}
