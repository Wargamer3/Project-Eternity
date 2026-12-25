using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 weapon editor: what that game reads of the files it shares with Dark Cloud.
    /// </summary>
    public static class DarkCloud2WeaponFields
    {
        private const int WideColumn = 340;
        private const int NumberColumn = 230;
        private const int ElementColumn = 190;
        private const int ListColumn = 210;
        private const int FileLabel = 110;
        private const int NumberLabel = 130;
        private const int ElementLabel = 90;

        private static readonly int[] ArrayOwnerNumber = { ActionCharacter.CharacterMax, ActionCharacter.CharacterMonica, ActionCharacter.CharacterRidepod };
        private static readonly string[] ArrayOwnerName = { "Max", "Monica", "Ridepod" };

        private static readonly int[] ArrayShotNumber =
        {
            ActionCharacter.ShotTypeGun, ActionCharacter.ShotTypeLauncher, ActionCharacter.ShotTypeGunSecond, ActionCharacter.ShotTypeLaser, ActionCharacter.ShotTypeMachineGun,
        };
        private static readonly string[] ArrayShotName = { "Bullet", "Grenade", "Second bullet", "Laser", "Machine gun" };

        /// <summary>
        /// What a fishing rod keeps in its attributes, in their order.
        /// </summary>
        private static readonly string[] ArrayRodAttribute =
        {
            nameof(WeaponAttributes.Fire), nameof(WeaponAttributes.Ice), nameof(WeaponAttributes.Thunder), nameof(WeaponAttributes.Wind), nameof(WeaponAttributes.Holy),
        };
        private static readonly string[] ArrayRodAbility = { "Flight", "Strength", "Resilience", "Potential", "Luck" };

        /// <summary>
        /// A fishing rod has its abilities in place of the elements, a piece of the ridepod a few values more.
        /// </summary>
        public static FieldPanel CreatePanel(Weapon EditedWeapon)
        {
            bool IsRidepodPiece = EditedWeapon.RidepodPart != Weapon.RidepodParts.None;
            FieldPanel pnlWeapon = new FieldPanel(typeof(Weapon));
            pnlWeapon.StartColumn(WideColumn);
            FieldGroup gbGeneral = pnlWeapon.AddGroup("General", FileLabel);
            gbGeneral.AddField("Name", nameof(Weapon.Name));
            gbGeneral.AddChoice("Owner", nameof(Weapon.Owner), new NamedNumberConverter(ArrayOwnerNumber, ArrayOwnerName));
            gbGeneral.AddField("Icon", nameof(Weapon.IconIndex));
            gbGeneral.AddFile("Model", nameof(Weapon.ModelPath), new DiskFile("Models", BrightSky2Content.ModelsPath, BrightSky2Content.ModelExtension, false));

            if (IsRidepodPiece)
            {
                AddRidepodGroup(pnlWeapon);
            }

            FieldGroup gbBuildUp = pnlWeapon.AddGroup("Builds up into", FileLabel);
            gbBuildUp.AddFileList(nameof(Weapon.ListBuildUpWeaponPath), new ContentFile(DarkCloud2FileList.WeaponRootPath, BrightSky2Content.WeaponsPath, Weapon.FileExtension));

            FieldGroup gbMonsters = pnlWeapon.AddGroup("Monsters to beat before building up into it", FileLabel);
            gbMonsters.AddChoice("First", nameof(Weapon.ArrayBuildUpMonster) + ".0", new DarkCloud2MonsterNumberConverter());
            gbMonsters.AddChoice("Second", nameof(Weapon.ArrayBuildUpMonster) + ".1", new DarkCloud2MonsterNumberConverter());
            gbMonsters.AddChoice("Third", nameof(Weapon.ArrayBuildUpMonster) + ".2", new DarkCloud2MonsterNumberConverter());

            pnlWeapon.StartColumn(NumberColumn);
            FieldGroup gbStats = pnlWeapon.AddGroup("Stats", NumberLabel);
            gbStats.AddField("WHP", nameof(Weapon.WHP));
            gbStats.AddField("Attack", nameof(Weapon.Attack));
            gbStats.AddField("Attack at most", nameof(Weapon.AttackMaximum));
            gbStats.AddField("Durable", nameof(Weapon.Endurance));
            gbStats.AddField("Durable at most", nameof(Weapon.EnduranceMaximum));

            FieldGroup gbLevel = pnlWeapon.AddGroup("Level up", NumberLabel);
            gbLevel.AddField("ABS", nameof(Weapon.AbsBase));
            gbLevel.AddField("Synth points", nameof(Weapon.SynthPoints));
            gbLevel.AddField("Added per level", nameof(Weapon.SynthPointsPerLevel));

            FieldGroup gbScript = pnlWeapon.AddGroup("Attacks", NumberLabel);
            gbScript.AddField("Combo", nameof(Weapon.ActionCode));
            gbScript.AddChoice("Shot", nameof(Weapon.ShotType), new NamedNumberConverter(ArrayShotNumber, ArrayShotName));
            gbScript.AddField("Laser", nameof(Weapon.LaserLook));
            gbScript.AddField("Trail color", nameof(Weapon.TrailPalette));

            pnlWeapon.StartColumn(ElementColumn);
            if (EditedWeapon.RelativePath.EndsWith("/" + DarkCloud2FishingContent.RodName) || EditedWeapon.RelativePath.EndsWith("/" + DarkCloud2FishingContent.LureRodName))
            {
                FieldGroup gbRod = pnlWeapon.AddGroup("Fishing rod", ElementLabel);
                for (int A = 0; A < ArrayRodAbility.Length; ++A)
                {
                    gbRod.AddField(ArrayRodAbility[A], nameof(Weapon.Attributes) + "." + ArrayRodAttribute[A]);
                }
            }
            else
            {
                FieldGroup gbElements = pnlWeapon.AddGroup("Elements", ElementLabel);
                DarkCloud2Elements.AddFields(gbElements, nameof(Weapon.ArrayElement));
                FieldGroup gbMaximums = pnlWeapon.AddGroup("Elements at most", ElementLabel);
                DarkCloud2Elements.AddFields(gbMaximums, nameof(Weapon.ArrayElementMaximum));
            }

            pnlWeapon.StartColumn(ListColumn);
            FieldGroup gbSpecial = pnlWeapon.AddGroup("Special abilities", FileLabel);
            gbSpecial.AddFileList(nameof(Weapon.ListEffectName), CreateEffectFile());
            return pnlWeapon;
        }

        public static ContentFile CreateEffectFile()
        {
            return new ContentFile(DarkCloud2FileList.WeaponEffectRootPath, BrightSky2Content.WeaponEffectsPath, WeaponEffect.FileExtension);
        }

        private static void AddRidepodGroup(FieldPanel pnlWeapon)
        {
            FieldGroup gbRidepod = pnlWeapon.AddGroup("Ridepod piece", FileLabel);
            gbRidepod.AddField("Piece", nameof(Weapon.RidepodPart));
            gbRidepod.AddField("Piece number", nameof(Weapon.PartOffset));
            gbRidepod.AddField("Type", nameof(Weapon.PartType));
            gbRidepod.AddField("Defense", nameof(Weapon.Defense));
            gbRidepod.AddField("Energy", nameof(Weapon.Energy));
            gbRidepod.AddField("Core capacity", nameof(Weapon.CapacityUse));
        }
    }
}
