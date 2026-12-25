using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 monster and character editors: what that game reads of the files it shares with Dark Cloud.
    /// </summary>
    public static class DarkCloud2CharacterFields
    {
        private const int WideColumn = 360;
        private const int NumberColumn = 230;
        private const int ListColumn = 210;
        private const int FileLabel = 110;
        private const int NumberLabel = 130;
        private const int NoDungeon = -1;
        private const string ScriptExtension = ".stb";

        /// <summary>
        /// The groups of attack kinds, in the order of a monster's rates (ext_param).
        /// </summary>
        private static readonly string[] ArrayAttackName =
        {
            "Max's wrench", "Max's gun", "Laser gun", "Grenade", "Monica's sword", "Monica's magic", "Ridepod punch", "Ridepod sword", "Ridepod gun", "Ridepod other",
            "Monster", "Item",
        };

        /// <summary>
        /// DamageKind and its names.
        /// </summary>
        private static readonly int[] ArrayKindNumber = { 0, 1, 2, 3, 4, 5, 10, 11, 12, 13, 14, 20, 21, 25 };
        private static readonly string[] ArrayKindName =
        {
            "Max's wrench", "Max's gun", "Laser gun", "Grenade", "Monica's sword", "Monica's magic", "Check without damage", "Ridepod punch", "Ridepod sword", "Ridepod gun",
            "Ridepod other", "Monster", "Monster other", "Item",
        };

        /// <summary>
        /// DamageSource and its names.
        /// </summary>
        private static readonly int[] ArraySourceNumber = { 0, 1, 2, 3, 8 };
        private static readonly string[] ArraySourceName = { "Monster", "Main weapon", "Second weapon", "Item", "Named attack" };

        private static readonly int[] ArrayGroupNumber = { 0, 1, 2, 3, 4 };
        private static readonly string[] ArrayGroupName = { "Lock-on target", "Shadow", "Touched by hits", "Frame of the attacks", "Body" };

        public static FieldPanel CreateMonsterPanel()
        {
            FieldPanel pnlMonster = new FieldPanel(typeof(Monster));
            pnlMonster.StartColumn(WideColumn);
            FieldGroup gbGeneral = pnlMonster.AddGroup("General", FileLabel);
            gbGeneral.AddField("Name", nameof(Monster.Name));
            gbGeneral.AddFile("Model", nameof(Monster.ModelPath), CreateModelFile());
            gbGeneral.AddField("Shadow model", nameof(Monster.ShadowModelName));
            gbGeneral.AddFile("Script", nameof(Monster.ScriptPath), CreateScriptFile());
            gbGeneral.AddField("Sound bank", nameof(Monster.SoundBank));
            gbGeneral.AddField("Boss", nameof(Monster.IsBoss));

            FieldGroup gbRewards = pnlMonster.AddGroup("Rewards", FileLabel);
            gbRewards.AddField("ABS", nameof(Monster.Abs));
            gbRewards.AddField("Money", nameof(Monster.Money));
            gbRewards.AddChoice("First item", nameof(Monster.ArrayDropItem) + ".0", new DarkCloud2ItemNumberConverter());
            gbRewards.AddChoice("Second item", nameof(Monster.ArrayDropItem) + ".1", new DarkCloud2ItemNumberConverter());
            gbRewards.AddChoice("Third item", nameof(Monster.ArrayDropItem) + ".2", new DarkCloud2ItemNumberConverter());
            gbRewards.AddField("Badge", nameof(Monster.BadgeNumber));
            gbRewards.AddField("Gift row", nameof(Monster.GiftType));

            FieldGroup gbBook = pnlMonster.AddGroup("Monster notes", FileLabel);
            gbBook.AddChoice("Dungeon", nameof(Monster.BookArea), CreateDungeonConverter());
            gbBook.AddField("Page", nameof(Monster.BookNumber));

            pnlMonster.StartColumn(NumberColumn);
            FieldGroup gbStats = pnlMonster.AddGroup("Stats", NumberLabel);
            gbStats.AddField("HP", nameof(Monster.MaximumHP));
            gbStats.AddField("Attack", nameof(Monster.Attack));
            gbStats.AddField("Defense", nameof(Monster.Defense));
            gbStats.AddField("Weapon wear", nameof(Monster.Hardness));
            gbStats.AddField("Body width", nameof(Monster.BodyWidth));
            gbStats.AddField("Body height", nameof(Monster.BodyHeight));

            FieldGroup gbBehavior = pnlMonster.AddGroup("Behavior", NumberLabel);
            gbBehavior.AddField("Grade", nameof(Monster.Grade));
            gbBehavior.AddField("Guards %", nameof(Monster.GuardRate));
            gbBehavior.AddField("Dodges %", nameof(Monster.EscapeRate));
            gbBehavior.AddField("Dodges ambush %", nameof(Monster.MurderousEscapeRate));
            gbBehavior.AddField("Stagger to flinch", nameof(Monster.StaggerLimit));
            gbBehavior.AddField("Hits to rage", nameof(Monster.RageHits));
            gbBehavior.AddField("Weapon trails", nameof(Monster.SwordEffectCount));
            gbBehavior.AddField("Cannot be lifted", nameof(Monster.CannotBeLifted));

            FieldGroup gbReactions = pnlMonster.AddGroup("When hit", NumberLabel);
            gbReactions.AddFlagList(nameof(Monster.ReactionFlags), typeof(DarkCloud2Reactions));

            pnlMonster.StartColumn(NumberColumn);
            FieldGroup gbAttackRates = pnlMonster.AddGroup("Damage taken %", NumberLabel);
            for (int A = 0; A < ArrayAttackName.Length; ++A)
            {
                gbAttackRates.AddField(ArrayAttackName[A], nameof(Monster.ArrayAttackKindRate) + "." + A);
            }

            FieldGroup gbElements = pnlMonster.AddGroup("Damage of elements %", NumberLabel);
            DarkCloud2Elements.AddFields(gbElements, nameof(Monster.ArrayElementResist));

            pnlMonster.StartColumn(NumberColumn);
            FieldGroup gbConditions = pnlMonster.AddGroup("Conditions", NumberLabel);
            gbConditions.AddField("Chance %", nameof(Monster.StatusChance));
            gbConditions.AddField("Life share %", nameof(Monster.LifeShareRate));
            FieldGroup gbResists = pnlMonster.AddGroup("Resists", NumberLabel);
            gbResists.AddFlagList(nameof(Monster.ConditionResists), typeof(DarkCloud2ResistedConditions));
            return pnlMonster;
        }

        public static FieldPanel CreateCharacterPanel()
        {
            FieldPanel pnlCharacter = new FieldPanel(typeof(PlayerCharacter));
            pnlCharacter.StartColumn(WideColumn);
            FieldGroup gbGeneral = pnlCharacter.AddGroup("General", FileLabel);
            gbGeneral.AddField("Name", nameof(PlayerCharacter.Name));
            gbGeneral.AddFile("Model", nameof(PlayerCharacter.ModelPath), CreateModelFile());
            gbGeneral.AddField("Shadow model", nameof(PlayerCharacter.ShadowModelName));
            gbGeneral.AddFile("Script", nameof(PlayerCharacter.ActionScriptPath), CreateScriptFile());
            gbGeneral.AddField("Sound bank", nameof(PlayerCharacter.SoundBank));

            FieldGroup gbWeapons = pnlCharacter.AddGroup("Weapons", FileLabel);
            gbWeapons.AddFile("Main weapon", nameof(PlayerCharacter.StartingWeaponPath), CreateWeaponFile());
            gbWeapons.AddField("Main frame", nameof(PlayerCharacter.MainWeaponFrame));
            gbWeapons.AddFile("Second weapon", nameof(PlayerCharacter.StartingSubWeaponPath), CreateWeaponFile());
            gbWeapons.AddField("Second frame", nameof(PlayerCharacter.SubWeaponFrame));

            pnlCharacter.StartColumn(NumberColumn);
            FieldGroup gbStats = pnlCharacter.AddGroup("Stats", NumberLabel);
            gbStats.AddField("HP", nameof(PlayerCharacter.MaximumHP));
            gbStats.AddField("Defense", nameof(PlayerCharacter.Defense));
            gbStats.AddField("Body width", nameof(PlayerCharacter.BodyWidth));
            gbStats.AddField("Body height", nameof(PlayerCharacter.Height));

            FieldGroup gbScript = pnlCharacter.AddGroup("Read by the script", NumberLabel);
            gbScript.AddField("Move type", nameof(PlayerCharacter.MoveType));
            gbScript.AddField("Attack type", nameof(PlayerCharacter.AttackType));
            gbScript.AddField("Part name", nameof(PlayerCharacter.PartName));
            return pnlCharacter;
        }

        public static FieldPanel CreateMotionPanel()
        {
            FieldPanel pnlMotion = new FieldPanel(typeof(DarkCloud2Motion));
            pnlMotion.StartColumn(WideColumn);
            FieldGroup gbMotion = pnlMotion.AddGroup("Motion", FileLabel);
            gbMotion.AddField("Name", nameof(DarkCloud2Motion.Name));
            gbMotion.AddField("First key", nameof(DarkCloud2Motion.Start));
            gbMotion.AddField("Last key", nameof(DarkCloud2Motion.End));
            gbMotion.AddField("Speed", nameof(DarkCloud2Motion.Speed));
            return pnlMotion;
        }

        public static FieldPanel CreateHitPanel()
        {
            FieldPanel pnlHit = new FieldPanel(typeof(ActionHit));
            pnlHit.StartColumn(WideColumn);
            FieldGroup gbGeneral = pnlHit.AddGroup("Hit", FileLabel);
            gbGeneral.AddField("Name", nameof(ActionHit.Name));
            gbGeneral.AddChoice("Kind", nameof(ActionHit.Kind), new NamedNumberConverter(ArrayKindNumber, ArrayKindName));
            gbGeneral.AddChoice("Made by", nameof(ActionHit.Source), new NamedNumberConverter(ArraySourceNumber, ArraySourceName));
            gbGeneral.AddField("Damage", nameof(ActionHit.Damage));
            gbGeneral.AddField("Shared over hits", nameof(ActionHit.HitCount));
            gbGeneral.AddField("Hits again", nameof(ActionHit.IsMultiHit));
            gbGeneral.AddField("Stagger", nameof(ActionHit.Stagger));
            gbGeneral.AddField("Guarded %", nameof(ActionHit.GuardRate));
            gbGeneral.AddField("Safe ticks after", nameof(ActionHit.StunTime));

            FieldGroup gbElements = pnlHit.AddGroup("Elements", FileLabel);
            DarkCloud2Elements.AddFields(gbElements, nameof(ActionHit.ArrayElement));

            pnlHit.StartColumn(ListColumn);
            FieldGroup gbFlags = pnlHit.AddGroup("Effect on the target", FileLabel);
            gbFlags.AddFlagList(nameof(ActionHit.HitFlags), typeof(DarkCloud2HitFlags));
            FieldGroup gbShape = pnlHit.AddGroup("Shape", FileLabel);
            gbShape.AddFlagList(nameof(ActionHit.Shape), typeof(DarkCloud2HitShapes));
            FieldGroup gbTarget = pnlHit.AddGroup("Touches", FileLabel);
            gbTarget.AddFlagList(nameof(ActionHit.Target), typeof(DarkCloud2HitTargets));
            FieldGroup gbStatus = pnlHit.AddGroup("Conditions", FileLabel);
            gbStatus.AddFlagList(nameof(ActionHit.Status), typeof(DarkCloud2HitConditions));
            return pnlHit;
        }

        public static FieldPanel CreateSoundCuePanel()
        {
            FieldPanel pnlCue = new FieldPanel(typeof(ActionSoundCue));
            pnlCue.StartColumn(WideColumn);
            FieldGroup gbCue = pnlCue.AddGroup("Sound", FileLabel);
            gbCue.AddField("Motion", nameof(ActionSoundCue.MotionName));
            gbCue.AddField("Kind", nameof(ActionSoundCue.Kind));
            gbCue.AddField("Sound", nameof(ActionSoundCue.SoundNumber));
            gbCue.AddField("Key", nameof(ActionSoundCue.Frame));
            gbCue.AddField("Last key of a loop", nameof(ActionSoundCue.EndFrame));
            gbCue.AddField("Loop ticks", nameof(ActionSoundCue.LoopTicks));
            return pnlCue;
        }

        public static FieldPanel CreateEntryObjectPanel()
        {
            FieldPanel pnlFrame = new FieldPanel(typeof(ActionEntryObject));
            pnlFrame.StartColumn(WideColumn);
            FieldGroup gbFrame = pnlFrame.AddGroup("Frame", FileLabel);
            gbFrame.AddChoice("Use", nameof(ActionEntryObject.Group), new NamedNumberConverter(ArrayGroupNumber, ArrayGroupName));
            gbFrame.AddField("Frame", nameof(ActionEntryObject.FrameName));
            gbFrame.AddField("Size", nameof(ActionEntryObject.Size));
            return pnlFrame;
        }

        public static FieldPanel CreateEffectPanel()
        {
            FieldPanel pnlEffect = new FieldPanel(typeof(MonsterEffect));
            pnlEffect.StartColumn(WideColumn);
            FieldGroup gbEffect = pnlEffect.AddGroup("Effect", FileLabel);
            gbEffect.AddField("Name", nameof(MonsterEffect.Name));
            gbEffect.AddFile("Model", nameof(MonsterEffect.ModelPath), CreateModelFile());
            gbEffect.AddFile("Script", nameof(MonsterEffect.ScriptPath), CreateScriptFile());
            gbEffect.AddField("Picture folder", nameof(MonsterEffect.TextureFolder));
            return pnlEffect;
        }

        public static FieldPanel CreatePartPanel()
        {
            FieldPanel pnlPart = new FieldPanel(typeof(PlayerCharacterPart));
            pnlPart.StartColumn(WideColumn);
            FieldGroup gbPart = pnlPart.AddGroup("Part", FileLabel);
            gbPart.AddField("Name", nameof(PlayerCharacterPart.Name));
            gbPart.AddFile("Model", nameof(PlayerCharacterPart.ModelPath), CreateModelFile());
            gbPart.AddField("Hangs from", nameof(PlayerCharacterPart.ParentFrame));
            gbPart.AddField("Moved frame", nameof(PlayerCharacterPart.MovedFrame));
            gbPart.AddField("Moved to", nameof(PlayerCharacterPart.PlaceFrame));
            gbPart.AddField("Piece number", nameof(PlayerCharacterPart.Offset));
            gbPart.AddField("Body height", nameof(PlayerCharacterPart.Height));
            gbPart.AddField("Body width", nameof(PlayerCharacterPart.BodyWidth));
            return pnlPart;
        }

        private static ContentFile CreateModelFile()
        {
            return new DiskFile("Models", BrightSky2Content.ModelsPath, BrightSky2Content.ModelExtension, false);
        }

        private static ContentFile CreateScriptFile()
        {
            return new DiskFile("Scripts", BrightSky2Content.DataPath, ScriptExtension, true);
        }

        private static ContentFile CreateWeaponFile()
        {
            return new ContentFile(DarkCloud2FileList.WeaponRootPath, BrightSky2Content.WeaponsPath, Weapon.FileExtension);
        }

        /// <summary>
        /// The monster notes count the dungeons from 0.
        /// </summary>
        private static NamedNumberConverter CreateDungeonConverter()
        {
            int[] ArrayNumber = new int[GridDungeon.ArrayDungeon.Length + 1];
            string[] ArrayName = new string[ArrayNumber.Length];
            ArrayNumber[0] = NoDungeon;
            ArrayName[0] = "None";
            for (int D = 0; D < GridDungeon.ArrayDungeon.Length; ++D)
            {
                ArrayNumber[D + 1] = GridDungeon.ArrayDungeon[D].Number - 1;
                ArrayName[D + 1] = GridDungeon.ArrayDungeon[D].Title;
            }

            return new NamedNumberConverter(ArrayNumber, ArrayName);
        }
    }
}
