using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Weapon
    {
        public enum HandTypes { OneHand, TwoHands }
        public enum WeaponTypes { Melee, Range }
        public enum WeaponCategories { Martial, Ammunition, Simple, Advanced, Unarmed }
        public enum WeaponGroups { Sword, Firearm, Brawling, Bow, Club, Axe, Bomb, Crossbow, Dart, Flail, Hammer, Knife, Pick, Polearm, Shield, Sling, Spear }

        public readonly string RelativePath = string.Empty;
        // The weapon it has the shape of, as one with a shifting rune, relative to Life Sim/Weapons. Empty in its own shape.
        public readonly string ShapePath = string.Empty;
        // The ordinary weapon it is made from, as the longsword that a smoking sword is, relative to Life Sim/Weapons. Empty for one that is a type of its own.
        public string BaseWeaponPath = string.Empty;
        public string Name;
        public string Description;
        public WeaponVisual Visual;
        // The file of the technique it is used with, relative to Life Sim/Weapon Techniques. Empty for one that is used as the weapon it is made from, or as those of its group.
        public string TechniqueName = string.Empty;

        public List<Trait> ListTraits;
        public List<string> ListTraitsRelativePath;

        public string Damage;
        public string DamageType = "Slashing";
        // The type of damage its holder set the weapon to, as a modular one, which replaces the usual one. Empty when it was never set.
        public string ConfiguredDamageType;
        public string Bulk;

        // How it is held now. Only a weapon with a choice of grip changes it.
        public HandTypes HandType;
        // Its holder chooses to hold it in one hand or in both, as a bastard sword.
        public bool HasGripChoice;
        // It is worn on the hand and leaves it free, as a gauntlet.
        public bool IsWornOnHand;
        public WeaponTypes WeaponType;
        public WeaponCategories WeaponCategory;
        public WeaponGroups WeaponGroup;
        public string GroupName;

        public string Range;
        public float NearRange = 2f;
        public float FarRange = 2f;
        // The range increment of the weapon when it is thrown, 0 for one that isn't made to be.
        public float ThrownRangeFeet;
        // Thrown and missed, the weapon comes back to the hand, as a boomerang.
        public bool ReturnsAfterMiss;
        // Thrown, the weapon always comes back to the hand once its Strike is over.
        public bool ReturnsAfterThrow;
        // Its holder draws the next copy it carries as part of the Strike that throws one, as with shuriken.
        public bool IsDrawnWithStrike;
        // Its holder is quickened, with an extra action that only Strikes with the weapon.
        public bool GivesQuickenedStrike;
        public float MaximumStrikeRangeFeet;
        // How clumsy the weapon makes the creature that wields it, as one built for a larger creature. 0 for a weapon that doesn't.
        public int WielderClumsiness;
        public bool IgnoresCover;
        public bool IgnoresConcealment;
        public int DamageAmount;
        // The actions it takes to load a shot again, 0 for a weapon whose shot is drawn with the Strike.
        public byte Reload;
        public readonly WeaponLoad Load;
        // The hour of the world from which the weapon can be released again, once it fell from fighting on its own.
        public double FreedWaitEndHour;
        // What the weapon, or the projectile it fires, is made of, as Steel for a sword or an arrow or Wood for a club, which joins the materials of its Strikes.
        // Empty for an attack of the body, as a fist or jaws.
        public string Material;
        // A bestiary strike carries its printed attack modifier, which replaces ability, level and proficiency.
        public bool HasPrintedAttackBonus;
        public int PrintedAttackBonus;
        bool TraitsReady;

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;
        // The other use of a combination weapon, once something asked for it.
        private Weapon OtherUse;
        // The same weapon in the first shape it had, null for one that never changed.
        private Weapon FirstShape;
        private bool HasReadGroupVisual;
        private WeaponVisual GroupVisual;
        // How it is used, once something asked for it.
        private WeaponTechnique Technique;

        public Weapon()
        {
            Name = string.Empty;
            Description = string.Empty;
            Material = string.Empty;
            ConfiguredDamageType = string.Empty;
            Load = new WeaponLoad(this);

            ListTraitsRelativePath = new List<string>();
        }

        public Weapon(string WeaponPath, ContentManager Content)
        {
            RelativePath = WeaponPath;
            ConfiguredDamageType = string.Empty;
            Load = new WeaponLoad(this);
            using FileStream FS = new FileStream("Content/Life Sim/Weapons/" + WeaponPath + ".pew", FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
        
            Name = BR.ReadString();
            Description = BR.ReadString();
        
            byte ListTraitsCount = BR.ReadByte();
            ListTraits = new List<Trait>(ListTraitsCount);
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }
        
        
            Damage = BR.ReadString();
            Bulk = BR.ReadString();
        
            HandType = (HandTypes)BR.ReadByte();
            WeaponType = (WeaponTypes)BR.ReadByte();
            WeaponCategory = (WeaponCategories)BR.ReadByte();
            WeaponGroup = (WeaponGroups)BR.ReadByte();
        
            Range = BR.ReadString();
            Reload = BR.ReadByte();
            Material = BR.ReadString();
            BaseWeaponPath = BR.ReadString();
        
            float ParsedRange;
            if (float.TryParse(Range, NumberStyles.Float, CultureInfo.InvariantCulture, out ParsedRange) && ParsedRange > 0f)
            {
                NearRange = ParsedRange;
                FarRange = ParsedRange;
            }
        
        
            byte CapabilityCount = BR.ReadByte();
            ArrayCapability = new CharacterCapability[CapabilityCount];
            ArrayCapabilityPath = new string[CapabilityCount];
        
            for (int S = 0; S < CapabilityCount; ++S)
            {
                string CapabilityName = BR.ReadString();
                ArrayCapabilityPath[S] = CapabilityName;
                ArrayCapability[S] = new CharacterCapability(CapabilityName, Content);
            }
        
        
            Visual = WeaponVisual.Read(BR);
            TechniqueName = BR.ReadString();
        }

        // The weapon in the shape of another one. An empty path gives it its own shape.
        public Weapon(string WeaponPath, string ShapePath, ContentManager Content)
            : this(WeaponPath, Content)
        {
            this.ShapePath = ShapePath;
            if (ShapePath.Length > 0)
            {
                TakeShape(new Weapon(ShapePath, Content));
            }
        }

        // It keeps its material, its capabilities and the traits that do not come from its shape, as its runes.
        private void TakeShape(Weapon Shape)
        {
            Name += " (" + Shape.Name + ")";
            BaseWeaponPath = Shape.GetBaseWeaponPath();
            Damage = Shape.Damage;
            Bulk = Shape.Bulk;
            HandType = Shape.HandType;
            WeaponType = Shape.WeaponType;
            WeaponCategory = Shape.WeaponCategory;
            WeaponGroup = Shape.WeaponGroup;
            Range = Shape.Range;
            NearRange = Shape.NearRange;
            FarRange = Shape.FarRange;
            Reload = Shape.Reload;
            Visual = Shape.Visual;
            TechniqueName = Shape.TechniqueName;

            List<string> ListShapedTraitPath = new List<string>();
            foreach (string ShapeTraitPath in Shape.ListTraitsRelativePath)
            {
                if (new Trait(ShapeTraitPath).IsInGroup(Trait.WeaponGroup))
                {
                    ListShapedTraitPath.Add(ShapeTraitPath);
                }
            }

            foreach (string OwnTraitPath in ListTraitsRelativePath)
            {
                if (!new Trait(OwnTraitPath).IsInGroup(Trait.WeaponGroup))
                {
                    ListShapedTraitPath.Add(OwnTraitPath);
                }
            }

            ListTraitsRelativePath = ListShapedTraitPath;
        }

        // The same weapon once it takes another shape, or its own again for an empty path.
        public Weapon CreateShape(string NewShapePath)
        {
            Weapon ShapedWeapon = new Weapon(RelativePath, NewShapePath, null);
            ShapedWeapon.FirstShape = GetFirstShape();
            ShapedWeapon.FreedWaitEndHour = FreedWaitEndHour;
            return ShapedWeapon;
        }

        // How long it still can't be released to fight on its own, 0 when it can be.
        public double GetFreedWaitHours(double WorldHour)
        {
            return Math.Max(0d, FreedWaitEndHour - WorldHour);
        }

        private Weapon GetFirstShape()
        {
            if (FirstShape == null)
            {
                return this;
            }

            return FirstShape;
        }

        public void EnsureTraits()
        {
            if (TraitsReady)
            {
                return;
            }

            if ((ListTraits == null || ListTraits.Count == 0) && ListTraitsRelativePath != null && ListTraitsRelativePath.Count > 0)
            {
                ListTraits = new List<Trait>(ListTraitsRelativePath.Count);
                foreach (string ActivePath in ListTraitsRelativePath)
                {
                    if (!LifeSimCharacterParams.Rules.IgnoresWeaponTrait(ActivePath))
                    {
                        ListTraits.Add(new Trait(ActivePath));
                    }
                }
            }

            if (ListTraits != null)
            {
                foreach (Trait ActiveTrait in ListTraits)
                {
                    ApplyTraitProperties(ActiveTrait);
                }
            }

            if (ConfiguredDamageType.Length > 0)
            {
                DamageType = ConfiguredDamageType;
            }

            TraitsReady = true;
        }

        private void ApplyTraitProperties(Trait WeaponTrait)
        {
            LifeSimWeaponPropertiesContext PropertiesContext = LifeSimCharacterParams.GlobalParams.WeaponPropertiesContext;
            foreach (BaseAutomaticSkill ActiveSkill in WeaponTrait.ListActiveSkill)
            {
                // Written before each skill: an effect can read the traits of another weapon.
                PropertiesContext.Weapon = this;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.ApplyWeaponPropertiesRequirementName);
            }
        }

        // Gives a trait to a weapon already in use, for as long as it exists, as to the jaws of a rage.
        public void AddTrait(string TraitPath)
        {
            EnsureTraits();
            if (!HasTraitAsset(TraitPath))
            {
                Trait AddedTrait = new Trait(TraitPath);
                ListTraitsRelativePath.Add(TraitPath);
                ListTraits.Add(AddedTrait);
                ApplyTraitProperties(AddedTrait);
            }
        }

        // Takes a trait away from a weapon already in use, as the one that keeps a fist from killing.
        public void RemoveTrait(string TraitPath)
        {
            EnsureTraits();
            for (int T = ListTraitsRelativePath.Count - 1; T >= 0; T--)
            {
                if (string.Equals(ListTraitsRelativePath[T], TraitPath, StringComparison.OrdinalIgnoreCase))
                {
                    ListTraitsRelativePath.RemoveAt(T);
                }
            }

            for (int T = ListTraits.Count - 1; T >= 0; T--)
            {
                if (string.Equals(ListTraits[T].AssetPath, TraitPath, StringComparison.OrdinalIgnoreCase))
                {
                    ListTraits.RemoveAt(T);
                }
            }
        }

        // The range of an attack made from afar. One that has a greatest range keeps it at the same distance.
        public void SetRange(int RangeFeet)
        {
            EnsureTraits();
            FarRange = RangeFeet * PracticeMath.FeetToMeters;
            NearRange = FarRange;
            if (MaximumStrikeRangeFeet > 0f)
            {
                MaximumStrikeRangeFeet = RangeFeet;
            }
        }

        public WeaponTechnique GetTechnique()
        {
            if (Technique == null)
            {
                Technique = WeaponTechniqueChoice.GetTechnique(this);
            }

            return Technique;
        }

        // How it is shot or thrown. One that is only used in reach is thrown as anything else.
        public WeaponTechnique GetShotTechnique()
        {
            if (GetTechnique().Shot.HasGesture())
            {
                return GetTechnique();
            }

            return WeaponTechnique.Get(WeaponTechnique.ThrownWeaponName);
        }

        // How the hand throws it, whatever it is made for.
        public WeaponTechnique GetThrowTechnique()
        {
            if (GetTechnique().Shot.ThrowsWeapon)
            {
                return GetTechnique();
            }

            return WeaponTechnique.Get(WeaponTechnique.ThrownWeaponName);
        }

        public bool IsBow()
        {
            return WeaponType == WeaponTypes.Range && GetShotTechnique().Shot.DrawsArrow;
        }

        // True for what is shot with both hands, even when nothing says that it takes more than one.
        public bool IsShotWithBothHands()
        {
            return WeaponType == WeaponTypes.Range && GetShotTechnique().GetShotHandsName(this) == "Two Handed";
        }

        // True for a sling and a bola in the hand, which hang from it by their cords.
        public bool HangsFromHand()
        {
            bool IsInRightHand = GetShownVisual() != null && GetShownVisual().IsInRightHand();
            return WeaponType == WeaponTypes.Range && IsInRightHand && GetShotTechnique().Shot.HangsFromHand;
        }

        // A melee weapon that goes up as its holder leaps to strike, and comes down on the target.
        public bool IsRaisedInLeap()
        {
            return WeaponType == WeaponTypes.Melee && GetTechnique().Blow.RaisesWeaponInLeap;
        }

        // What it looks like in a hand, in the air and on the ground: its own model, or a common one of its group. Null for what has neither, as an attack of the body.
        public WeaponVisual GetShownVisual()
        {
            if (Visual != null && !string.IsNullOrWhiteSpace(Visual.ModelPath))
            {
                return Visual;
            }

            if (!HasReadGroupVisual)
            {
                HasReadGroupVisual = true;
                GroupVisual = WeaponGroupLook.CreateVisual(this);
            }

            return GroupVisual;
        }

        public void ConfigureDamageType(string ChosenType)
        {
            ConfiguredDamageType = ChosenType;
            DamageType = ChosenType;
        }

        public bool HasTraitAsset(string RelativePath)
        {
            if (ListTraitsRelativePath == null || string.IsNullOrWhiteSpace(RelativePath))
            {
                return false;
            }

            foreach (string ActivePath in ListTraitsRelativePath)
            {
                if (string.Equals(ActivePath.Replace('\\', '/'), RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        // The other use of a combination weapon, as the pistol of a dagger pistol. Each use keeps its own shots.
        public Weapon GetOtherUse(string OtherUsePath)
        {
            if (OtherUse == null)
            {
                OtherUse = new Weapon(OtherUsePath, null);
                OtherUse.OtherUse = this;
            }

            return OtherUse;
        }

        // The very same weapon in the hand of its holder, whichever of its uses is ready and whichever shape it has.
        public bool IsSameObjectAs(Weapon OtherWeapon)
        {
            if (OtherWeapon == null)
            {
                return false;
            }

            return OtherWeapon == OtherUse || OtherWeapon.GetFirstShape() == GetFirstShape();
        }

        public void RefillShots()
        {
            Load.Refill();
            if (OtherUse != null)
            {
                OtherUse.Load.Refill();
            }
        }

        public bool GivesCapability(CharacterCapability Capability)
        {
            if (ArrayCapabilityPath == null)
            {
                return false;
            }

            foreach (string CapabilityPath in ArrayCapabilityPath)
            {
                if (string.Equals(CapabilityPath, Capability.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // One of its traits gives its holder a capability, after the ones the weapon has already.
        public void AddCapability(CharacterCapability AddedCapability)
        {
            if (GivesCapability(AddedCapability))
            {
                return;
            }

            List<CharacterCapability> ListCapability = new List<CharacterCapability>();
            List<string> ListCapabilityPath = new List<string>();
            if (ArrayCapability != null)
            {
                ListCapability.AddRange(ArrayCapability);
                ListCapabilityPath.AddRange(ArrayCapabilityPath);
            }

            ListCapability.Add(AddedCapability);
            ListCapabilityPath.Add(AddedCapability.RelativePath);
            ArrayCapability = ListCapability.ToArray();
            ArrayCapabilityPath = ListCapabilityPath.ToArray();
        }

        // The file of the ordinary weapon it counts as: the one it is made from or has the shape of, or else its own.
        public string GetBaseWeaponPath()
        {
            if (BaseWeaponPath.Length > 0)
            {
                return BaseWeaponPath;
            }

            return RelativePath;
        }

        // Two weapons made from the same ordinary one, as each of a pair of twin blades, whatever their magic. An attack without a file is of no type.
        public bool IsSameTypeAs(Weapon OtherWeapon)
        {
            return RelativePath.Length > 0 && string.Equals(GetBaseWeaponPath(), OtherWeapon.GetBaseWeaponPath(), StringComparison.OrdinalIgnoreCase);
        }

        // The traits of a weapon are read by EnsureTraits.
        public bool HasTraitNamed(string TraitName)
        {
            if (ListTraits == null)
            {
                return false;
            }

            foreach (Trait ActiveTrait in ListTraits)
            {
                if (ActiveTrait.Name == TraitName)
                {
                    return true;
                }
            }

            return false;
        }

        // The printed strikes of a creature already count what a throw adds, and never run out.
        public bool CanBeThrown()
        {
            EnsureTraits();
            return ThrownRangeFeet > 0f && !HasPrintedAttackBonus;
        }

        public bool IsRangedStrike(StrikeChoice Choice)
        {
            return WeaponType == WeaponTypes.Range || Choice.ThrowsWeapon;
        }

        // The printed strikes of a creature already count how it holds its weapons.
        public bool CanChangeGrip()
        {
            EnsureTraits();
            return HasGripChoice && !HasPrintedAttackBonus;
        }

        // The hands it takes to pick it up and hold it.
        public int GetRequiredHandCount()
        {
            EnsureTraits();
            if (IsWornOnHand)
            {
                return 0;
            }

            if (CanChangeGrip())
            {
                return 1;
            }

            if (HandType == HandTypes.TwoHands)
            {
                return 2;
            }

            return 1;
        }

        // How far it is thrown or shot without a penalty.
        public float GetRangeIncrementFeet()
        {
            if (ThrownRangeFeet > 0f)
            {
                return ThrownRangeFeet;
            }

            return FarRange / PracticeMath.FeetToMeters;
        }

        public void Init(LifeSimCharacterParams Params)
        {
        }
    }
}
