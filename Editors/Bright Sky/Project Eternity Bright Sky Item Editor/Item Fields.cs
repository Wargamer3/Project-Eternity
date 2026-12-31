using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The fields of the weapon, item and attachment editors.
    /// </summary>
    public static class ItemFields
    {
        /// <summary>
        /// Everything a Dark Cloud weapon uses. Dark Cloud 2's values go to the page of the other values.
        /// </summary>
        public static FieldPanel CreateWeaponPanel()
        {
            FieldPanel pnlWeapon = new FieldPanel(typeof(Weapon));
            pnlWeapon.StartColumn(330);
            FieldGroup gbGeneral = pnlWeapon.AddGroup("General", 100);
            gbGeneral.AddField("Name", nameof(Weapon.Name));
            gbGeneral.AddLongText("Description", nameof(Weapon.Description));
            gbGeneral.AddField("Owner", nameof(Weapon.Owner));
            gbGeneral.AddField("Icon", nameof(Weapon.IconIndex));
            gbGeneral.AddFile("Model", nameof(Weapon.ModelPath), new ModelFile());

            FieldGroup gbShop = pnlWeapon.AddGroup("Shop", 110);
            gbShop.AddField("Buy price", nameof(Weapon.BuyPrice));
            gbShop.AddField("Sell price", nameof(Weapon.SellPrice));

            FieldGroup gbLevel = pnlWeapon.AddGroup("ABS to level up", 110);
            gbLevel.AddField("First level", nameof(Weapon.AbsBase));
            gbLevel.AddField("Added per level", nameof(Weapon.AbsPerLevel));

            FieldGroup gbBuildUp = pnlWeapon.AddGroup("Builds up into", 100);
            gbBuildUp.AddFileList(nameof(Weapon.ListBuildUpWeaponPath), new ContentFile(EditorHelper.GUIRootPathBrightSkyWeapons, Weapon.ContentPath, Weapon.FileExtension));

            FieldGroup gbPower = pnlWeapon.AddGroup("Powers", 100);
            gbPower.AddFileList(nameof(Weapon.ListEffectName), new ContentFile(WeaponPowerEditor.RootPath, BrightSkyContent.WeaponEffectsPath, WeaponEffect.FileExtension));

            pnlWeapon.StartColumn(200);
            FieldGroup gbStats = pnlWeapon.AddGroup("Stats", 110);
            gbStats.AddField("WHP", nameof(Weapon.WHP));
            gbStats.AddField("Attack", nameof(Weapon.Attack));
            gbStats.AddField("Attack at most", nameof(Weapon.AttackMaximum));
            gbStats.AddField("Endurance", nameof(Weapon.Endurance));
            gbStats.AddField("Speed", nameof(Weapon.Speed));
            gbStats.AddField("Magic", nameof(Weapon.Magic));
            gbStats.AddField("Magic at most", nameof(Weapon.MagicMaximum));

            FieldGroup gbSlots = pnlWeapon.AddGroup("Slots", 60);
            gbSlots.AddField("1", nameof(Weapon.Slot1));
            gbSlots.AddField("2", nameof(Weapon.Slot2));
            gbSlots.AddField("3", nameof(Weapon.Slot3));
            gbSlots.AddField("4", nameof(Weapon.Slot4));
            gbSlots.AddField("5", nameof(Weapon.Slot5));
            gbSlots.AddField("6", nameof(Weapon.Slot6));

            pnlWeapon.StartColumn(170);
            FieldGroup gbAbilities = pnlWeapon.AddGroup("Special abilities", 60);
            gbAbilities.AddField("Big Bucks", nameof(Weapon.BigBucks));
            gbAbilities.AddField("Poor", nameof(Weapon.Poor));
            gbAbilities.AddField("Quench", nameof(Weapon.Quench));
            gbAbilities.AddField("Thirst", nameof(Weapon.Thirst));
            gbAbilities.AddField("Poison", nameof(Weapon.Poison));
            gbAbilities.AddField("Stop", nameof(Weapon.Stop));
            gbAbilities.AddField("Steal", nameof(Weapon.Steal));
            gbAbilities.AddField("Fragile", nameof(Weapon.Fragile));
            gbAbilities.AddField("Durable", nameof(Weapon.Durable));
            gbAbilities.AddField("Drain", nameof(Weapon.Drain));
            gbAbilities.AddField("Heal", nameof(Weapon.Heal));
            gbAbilities.AddField("Critical", nameof(Weapon.Critical));
            gbAbilities.AddField("ABS Up", nameof(Weapon.AbsUp));

            FieldGroup gbGun = pnlWeapon.AddGroup("Gun", 60);
            gbGun.AddField("Kind", nameof(Weapon.GunKind));
            gbGun.AddField("Shot", nameof(Weapon.ShotIndex));

            pnlWeapon.StartColumn(210);
            FieldGroup gbAttributes = pnlWeapon.AddGroup("Attributes and anti-monster", 110);
            gbAttributes.AddField("Fire", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Fire));
            gbAttributes.AddField("Ice", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Ice));
            gbAttributes.AddField("Thunder", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Thunder));
            gbAttributes.AddField("Wind", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Wind));
            gbAttributes.AddField("Holy", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Holy));
            gbAttributes.AddField("Dinosaur", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Dinosaur));
            gbAttributes.AddField("Undead", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Undead));
            gbAttributes.AddField("Sea", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Sea));
            gbAttributes.AddField("Stone", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Stone));
            gbAttributes.AddField("Plant", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Plant));
            gbAttributes.AddField("Beast", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Beast));
            gbAttributes.AddField("Sky", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Sky));
            gbAttributes.AddField("Metal", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Metal));
            gbAttributes.AddField("Mimic", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Mimic));
            gbAttributes.AddField("Mage", nameof(Weapon.Attributes) + "." + nameof(WeaponAttributes.Mage));
            return pnlWeapon;
        }

        public static FieldPanel CreateItemPanel()
        {
            FieldPanel pnlItem = new FieldPanel(typeof(Item));
            pnlItem.StartColumn(330);
            FieldGroup gbGeneral = pnlItem.AddGroup("General", 100);
            gbGeneral.AddField("Name", nameof(Item.Name));
            gbGeneral.AddLongText("Description", nameof(Item.Description));
            gbGeneral.AddField("Category", nameof(Item.Category));
            gbGeneral.AddField("Icon", nameof(Item.IconIndex));

            FieldGroup gbShop = pnlItem.AddGroup("Shop", 100);
            gbShop.AddField("Buy price", nameof(Item.BuyPrice));
            gbShop.AddField("Sell price", nameof(Item.SellPrice));

            FieldGroup gbSlot = pnlItem.AddGroup("Quick slot", 100);
            gbSlot.AddField("In a slot", nameof(Item.QuickSlotRule));
            gbSlot.AddField("Use", nameof(Item.QuickUse));

            pnlItem.StartColumn(290);
            FieldGroup gbKinds = pnlItem.AddGroup("Kinds", 100);
            gbKinds.AddFlagList(nameof(Item.Kinds));

            FieldGroup gbUses = pnlItem.AddGroup("Uses", 100);
            gbUses.AddFlagList(nameof(Item.Uses));

            FieldGroup gbEffect = pnlItem.AddGroup("Effect", 120);
            gbEffect.AddField("Amount", nameof(Item.Amount));
            gbEffect.AddField("Second amount", nameof(Item.SecondAmount));
            gbEffect.AddField("Special effect", nameof(Item.SpecialEffect));

            pnlItem.StartColumn(330);
            FieldGroup gbThrow = pnlItem.AddGroup("Thrown", 130);
            gbThrow.AddField("Effect", nameof(Item.ThrowEffect));
            gbThrow.AddField("Damage", nameof(Item.ThrowDamage));
            gbThrow.AddField("Burst ticks", nameof(Item.ThrowTicks));
            gbThrow.AddField("Wait after a hit", nameof(Item.ThrowWait));
            gbThrow.AddField("Hurts only Undead", nameof(Item.HurtsOnlyUndead));
            gbThrow.AddFile("Burst model", nameof(Item.ThrowModelPath), new ModelFile());

            FieldGroup gbThrowMotion = pnlItem.AddGroup("Motion of the burst model", 130);
            gbThrowMotion.AddField("Motion", nameof(Item.ThrowMotionIndex));
            gbThrowMotion.AddField("First key", nameof(Item.ThrowMotion) + "." + nameof(MonsterMotion.Start));
            gbThrowMotion.AddField("Last key", nameof(Item.ThrowMotion) + "." + nameof(MonsterMotion.End));
            gbThrowMotion.AddField("Speed", nameof(Item.ThrowMotion) + "." + nameof(MonsterMotion.Speed));

            FieldGroup gbAging = pnlItem.AddGroup("Aging in the pack", 130);
            gbAging.AddField("Rule", nameof(Item.AgingRule));
            gbAging.AddFile("Becomes", nameof(Item.AgedItemPath), new ContentFile(EditorHelper.GUIRootPathBrightSkyItems, Item.ContentPath, Item.FileExtension));
            return pnlItem;
        }

        public static FieldPanel CreateAttachmentPanel()
        {
            FieldPanel pnlAttachment = new FieldPanel(typeof(Attachment));
            pnlAttachment.StartColumn(330);
            FieldGroup gbGeneral = pnlAttachment.AddGroup("General", 100);
            gbGeneral.AddField("Name", nameof(Attachment.Name));
            gbGeneral.AddLongText("Description", nameof(Attachment.Description));
            gbGeneral.AddField("Category", nameof(Attachment.Category));
            gbGeneral.AddField("Icon", nameof(Attachment.IconIndex));

            FieldGroup gbShop = pnlAttachment.AddGroup("Shop", 100);
            gbShop.AddField("Buy price", nameof(Attachment.BuyPrice));
            gbShop.AddField("Sell price", nameof(Attachment.SellPrice));

            FieldGroup gbStats = pnlAttachment.AddGroup("Stats", 100);
            gbStats.AddField("Attack", nameof(Attachment.Attack));
            gbStats.AddField("Endurance", nameof(Attachment.Endurance));
            gbStats.AddField("Speed", nameof(Attachment.Speed));
            gbStats.AddField("Magic", nameof(Attachment.Magic));

            pnlAttachment.StartColumn(210);
            FieldGroup gbAttributes = pnlAttachment.AddGroup("Attributes and anti-monster", 110);
            gbAttributes.AddField("Fire", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Fire));
            gbAttributes.AddField("Ice", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Ice));
            gbAttributes.AddField("Thunder", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Thunder));
            gbAttributes.AddField("Wind", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Wind));
            gbAttributes.AddField("Holy", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Holy));
            gbAttributes.AddField("Dinosaur", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Dinosaur));
            gbAttributes.AddField("Undead", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Undead));
            gbAttributes.AddField("Sea", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Sea));
            gbAttributes.AddField("Stone", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Stone));
            gbAttributes.AddField("Plant", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Plant));
            gbAttributes.AddField("Beast", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Beast));
            gbAttributes.AddField("Sky", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Sky));
            gbAttributes.AddField("Metal", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Metal));
            gbAttributes.AddField("Mimic", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Mimic));
            gbAttributes.AddField("Mage", nameof(Attachment.Attributes) + "." + nameof(WeaponAttributes.Mage));
            return pnlAttachment;
        }
    }
}
