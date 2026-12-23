using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What using an item does, as the game's ItemUseFunc does it from the menu and checkItemUsed and usedActiveItem do it from a quick-use slot.
    /// The game fills the HP and water gauges over a few frames; Bright Sky fills them at once.
    /// </summary>
    public static class ItemUse
    {
        /// <summary>
        /// The Mellow Banana costs 20 water.
        /// </summary>
        public const int HealWithThirstWaterCost = 20;

        /// <summary>
        /// Gourds raise the maximum water only while it is 90 or less.
        /// </summary>
        public const float GourdWaterLimit = 90f;

        private const float MenuDrinkMargin = 2f;
        private const float QuickDrinkMargin = 0.2f;

        private const DungeonPlayer.Ailments CurableAilments = DungeonPlayer.Ailments.Freeze | DungeonPlayer.Ailments.Poison
            | DungeonPlayer.Ailments.Curse | DungeonPlayer.Ailments.Goo;

        /// <summary>
        /// ItemUseFunc on the character panel. Returns true when the item was used and is spent; a refused item stays held.
        /// A fallen character only takes Revival Powder.
        /// </summary>
        public static bool UseOnCharacter(Item Definition, DungeonPlayer Player, ItemPack Pack, Random UseRandom)
        {
            if (Player.HP <= 0 || Player.State == DungeonPlayer.PlayerStates.Dead)
            {
                if (Definition.SpecialEffect != Item.SpecialEffects.Revive)
                {
                    return false;
                }

                Player.Revive();
                return true;
            }

            if (Definition.SpecialEffect == Item.SpecialEffects.HealWithThirst)
            {
                if (Player.HP >= Player.MaximumHP)
                {
                    return false;
                }

                Player.Heal(Definition.Amount);
                Player.Drink(-HealWithThirstWaterCost);
                return true;
            }

            if (Definition.HasKind(Item.ItemKinds.Restores) && Definition.HasUse(Item.ItemUses.HealHP))
            {
                if (Player.HP >= Player.MaximumHP)
                {
                    return false;
                }

                Player.Heal(Definition.Amount);
                return true;
            }

            if (Definition.HasKind(Item.ItemKinds.Restores) && Definition.HasUse(Item.ItemUses.Drink))
            {
                if (MenuDrinkMargin + (int)Player.Water >= Player.MaximumWater)
                {
                    return false;
                }

                Player.Drink(Definition.Amount);
                return true;
            }

            switch (Definition.SpecialEffect)
            {
                case Item.SpecialEffects.FavouriteFood:
                    if (Definition.RelativePath != Player.Character.FavouriteFoodPath)
                    {
                        return false;
                    }

                    int Bonus = Definition.Amount + UseRandom.Next(Math.Max(1, Definition.SecondAmount));
                    Player.Defense = Math.Min(DungeonPlayer.MaximumDefense, Player.Defense + Bonus);
                    return true;

                case Item.SpecialEffects.AddPackSlots:
                    return Pack.AddCells(Definition.Amount);

                case Item.SpecialEffects.AddMaximumHP:
                    if (Player.MaximumHP >= Player.Character.MaximumHPLimit)
                    {
                        return false;
                    }

                    Player.MaximumHP = Math.Min(Player.Character.MaximumHPLimit, Player.MaximumHP + Definition.Amount);
                    Player.HP = Player.MaximumHP;
                    return true;

                case Item.SpecialEffects.AddMaximumWater:
                    if (Player.MaximumWater > GourdWaterLimit)
                    {
                        return false;
                    }

                    Player.MaximumWater += Definition.Amount;
                    Player.Water = Player.MaximumWater;
                    return true;
            }

            // The throwing fruits have an effect too, but no cure: they go on to the ailment they bring.
            bool IsUsed = false;
            if (Definition.HasKind(Item.ItemKinds.HasEffect))
            {
                IsUsed = CureOrStrengthen(Definition, Player);
            }

            if (Definition.HasKind(Item.ItemKinds.Thrown) && !Player.IsInTown && InflictOnSelf(Definition, Player))
            {
                IsUsed = true;
            }

            return IsUsed;
        }

        /// <summary>
        /// The cures, each only when its ailment is there. Mighty Healing clears every ailment but stamina once any of the four is there.
        /// The Stamina Drink gives stamina unless the character is frozen, and only in a dungeon.
        /// </summary>
        private static bool CureOrStrengthen(Item Definition, DungeonPlayer Player)
        {
            DungeonPlayer.Ailments Before = Player.ActiveAilments;
            Item.ItemUses AllCures = Item.ItemUses.CureFreeze | Item.ItemUses.CurePoison | Item.ItemUses.CureCurse | Item.ItemUses.CureGoo;

            if (Definition.HasUse(AllCures))
            {
                if ((Player.ActiveAilments & CurableAilments) != 0)
                {
                    Player.ActiveAilments &= DungeonPlayer.Ailments.Stamina;
                }
            }
            else
            {
                Cure(Definition, Item.ItemUses.CureFreeze, DungeonPlayer.Ailments.Freeze, Player);
                Cure(Definition, Item.ItemUses.CurePoison, DungeonPlayer.Ailments.Poison, Player);
                Cure(Definition, Item.ItemUses.CureCurse, DungeonPlayer.Ailments.Curse, Player);
                Cure(Definition, Item.ItemUses.CureGoo, DungeonPlayer.Ailments.Goo, Player);
            }

            if (Definition.HasUse(Item.ItemUses.Stamina) && !Player.HasAilment(DungeonPlayer.Ailments.Freeze) && !Player.IsInTown)
            {
                Player.ActiveAilments |= DungeonPlayer.Ailments.Stamina;
                Player.AilmentTicks = DungeonPlayer.StaminaTicks;
                return true;
            }

            return Player.ActiveAilments != Before;
        }

        private static void Cure(Item Definition, Item.ItemUses CureUse, DungeonPlayer.Ailments Ailment, DungeonPlayer Player)
        {
            if (Definition.HasUse(CureUse))
            {
                Player.ActiveAilments &= ~Ailment;
            }
        }

        /// <summary>
        /// A throwing fruit eaten in the dungeon brings its ailment on the character: the cherry freezes (or thaws a frozen character)
        /// and clears stamina, poison and goo; the apple poisons unless frozen or strong, clearing goo; the peach covers in goo unless
        /// frozen, strong or poisoned. It only counts as used when the ailments changed.
        /// </summary>
        private static bool InflictOnSelf(Item Definition, DungeonPlayer Player)
        {
            DungeonPlayer.Ailments Before = Player.ActiveAilments;
            bool IsFrozen = Player.HasAilment(DungeonPlayer.Ailments.Freeze);
            bool IsStrong = Player.HasAilment(DungeonPlayer.Ailments.Stamina);

            if (Definition.HasUse(Item.ItemUses.Freeze))
            {
                if (IsFrozen)
                {
                    Player.ActiveAilments &= ~DungeonPlayer.Ailments.Freeze;
                }
                else
                {
                    Player.ActiveAilments &= ~(DungeonPlayer.Ailments.Stamina | DungeonPlayer.Ailments.Poison | DungeonPlayer.Ailments.Goo);
                    Player.ActiveAilments |= DungeonPlayer.Ailments.Freeze;
                    Player.AilmentTicks = DungeonPlayer.FreezeTicks;
                }
            }

            if (Definition.HasUse(Item.ItemUses.Poison) && !IsFrozen && !IsStrong)
            {
                Player.ActiveAilments &= ~DungeonPlayer.Ailments.Goo;
                Player.ActiveAilments |= DungeonPlayer.Ailments.Poison;
            }

            if (Definition.HasUse(Item.ItemUses.Curse))
            {
                Player.ActiveAilments |= DungeonPlayer.Ailments.Curse;
            }

            if (Definition.HasUse(Item.ItemUses.Goo) && !IsFrozen && !IsStrong && !Player.HasAilment(DungeonPlayer.Ailments.Poison))
            {
                Player.ActiveAilments |= DungeonPlayer.Ailments.Goo;
            }

            return Player.ActiveAilments != Before;
        }

        /// <summary>
        /// Repair Powder on a weapon that has lost WHP fills it. Powerup Powder raises a weapon a level and empties its sockets, but not
        /// a broken weapon, one at level 99, or one whose ABS is full (it levels up the normal way).
        /// Returns true when the item was used.
        /// </summary>
        public static bool UseOnWeapon(Item Definition, OwnedWeapon Weapon, Random UseRandom)
        {
            switch (Definition.SpecialEffect)
            {
                case Item.SpecialEffects.RepairWeapon:
                    if (Weapon.WHP >= Weapon.MaximumWHP)
                    {
                        return false;
                    }

                    Weapon.WHP = Weapon.MaximumWHP;
                    return true;

                case Item.SpecialEffects.PowerUpWeapon:
                    if (Weapon.IsBroken || Weapon.Level >= OwnedWeapon.MaximumLevel || Weapon.CanLevelUp)
                    {
                        return false;
                    }

                    Weapon.ListAttachment.Clear();
                    Weapon.LevelUp(UseRandom);
                    return true;
            }

            return false;
        }

        /// <summary>
        /// checkItemUsed: whether the item in a quick-use slot can be used now. Waters need room for water, heals need lost HP,
        /// the cures need their ailment; anything else passes.
        /// </summary>
        public static bool CanUseFromQuickSlot(Item Definition, DungeonPlayer Player)
        {
            if (Definition.HasKind(Item.ItemKinds.Restores) && Definition.HasUse(Item.ItemUses.Drink))
            {
                return Player.Water + QuickDrinkMargin < Player.MaximumWater;
            }

            if ((Definition.HasKind(Item.ItemKinds.Restores) && Definition.HasUse(Item.ItemUses.HealHP)) || Definition.SpecialEffect == Item.SpecialEffects.HealWithThirst)
            {
                return Player.HP < Player.MaximumHP;
            }

            Item.ItemUses AllCures = Item.ItemUses.CureFreeze | Item.ItemUses.CurePoison | Item.ItemUses.CureCurse | Item.ItemUses.CureGoo;
            if (Definition.HasUse(AllCures))
            {
                return (Player.ActiveAilments & CurableAilments) != 0;
            }

            if (Definition.HasUse(Item.ItemUses.CurePoison))
            {
                return Player.HasAilment(DungeonPlayer.Ailments.Poison);
            }

            if (Definition.HasUse(Item.ItemUses.CureGoo))
            {
                return Player.HasAilment(DungeonPlayer.Ailments.Goo);
            }

            return true;
        }

        /// <summary>
        /// usedActiveItem for an item drunk or eaten from a quick-use slot. Soap and the Antidote clear every ailment once theirs is there,
        /// unlike from the menu.
        /// </summary>
        public static void UseFromQuickSlot(Item Definition, DungeonPlayer Player)
        {
            if (Definition.SpecialEffect == Item.SpecialEffects.HealWithThirst)
            {
                Player.Heal(Definition.Amount);
                Player.Drink(-HealWithThirstWaterCost);
                return;
            }

            if (Definition.HasKind(Item.ItemKinds.Restores))
            {
                if (Definition.HasUse(Item.ItemUses.HealHP))
                {
                    Player.Heal(Definition.Amount);
                }

                if (Definition.HasUse(Item.ItemUses.Drink))
                {
                    int DrinkAmount = Definition.Amount;
                    if (Definition.HasUse(Item.ItemUses.HealHP))
                    {
                        DrinkAmount = Definition.SecondAmount;
                    }

                    Player.Drink(DrinkAmount);
                }
            }

            if (!Definition.HasKind(Item.ItemKinds.HasEffect))
            {
                return;
            }

            if (Definition.HasUse(Item.ItemUses.Stamina) && !Player.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                Player.ActiveAilments |= DungeonPlayer.Ailments.Stamina;
                Player.AilmentTicks = DungeonPlayer.StaminaTicks;
            }

            Item.ItemUses AllCures = Item.ItemUses.CureFreeze | Item.ItemUses.CurePoison | Item.ItemUses.CureCurse | Item.ItemUses.CureGoo;
            if (Definition.HasUse(AllCures))
            {
                Player.ActiveAilments = DungeonPlayer.Ailments.None;
                Player.AilmentTicks = 0;
                return;
            }

            bool CuresPoisonOrGoo = Definition.HasUse(Item.ItemUses.CurePoison) || Definition.HasUse(Item.ItemUses.CureGoo);
            if (CuresPoisonOrGoo && (Player.HasAilment(DungeonPlayer.Ailments.Poison) || Player.HasAilment(DungeonPlayer.Ailments.Goo)))
            {
                Player.ActiveAilments = DungeonPlayer.Ailments.None;
                Player.AilmentTicks = 0;
            }
        }
    }
}
