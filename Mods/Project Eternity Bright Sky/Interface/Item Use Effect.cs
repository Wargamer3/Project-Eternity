using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The effect played over the item page where an item was used (CWeaponLevelUp::CureEffect): one motion of commenu/effect/menu_ex, then for
    /// some items a message that waits for a button. The screen loads the model and draws it.
    /// </summary>
    public class ItemUseEffect
    {
        public enum EffectKinds { None, HealHP, Drink, Repair, Status, Ailment, Revival, Gourd, FruitOfEden, Pocket }

        private const string ModelPack = "commenu/effect/menu_ex.chr";
        private const string ModelMember = "menu_ex.mds";
        private const int StatusMessage = 404;
        private const int FruitOfEdenMessage = 405;
        private const int GourdMessage = 406;
        private const int PocketMessage = 407;
        private const int RevivalMessage = 408;
        private const int PoisonCuredMessage = 418;
        private const int CurseCuredMessage = 419;
        private const int GooCuredMessage = 420;
        private const int AllCuredMessage = 421;

        /// <summary>
        /// A drink's chime comes once its drops have fallen.
        /// </summary>
        private const int DrinkChimeTick = 49;

        private int Ticks;
        private Vector2 Place;

        public EffectKinds Kind;
        public CharacterModel Model;

        /// <summary>
        /// The model still has to be loaded.
        /// </summary>
        public bool IsWaiting;

        /// <summary>
        /// The motion ended: the message shows until a button is pressed.
        /// </summary>
        public bool IsFinished;

        /// <summary>
        /// The message of allmenu.mes after the motion, or MenuMessages.NoMessage, with the character's name and what it gained.
        /// </summary>
        public int Message;
        public string Name;
        public int Value;

        public ItemUseEffect()
        {
            Kind = EffectKinds.None;
            Message = MenuMessages.NoMessage;
            Name = string.Empty;
        }

        public bool IsShown
        {
            get
            {
                return Kind != EffectKinds.None;
            }
        }

        public static string ModelPath
        {
            get
            {
                return BrightSkyContent.GetPackedModelPath(ModelPack, ModelMember);
            }
        }

        /// <summary>
        /// The effect of an item used on the character's panel: the last kind of its flags that has one, and the items the game handles one by one.
        /// None for the fruits that only bring an ailment.
        /// </summary>
        public static EffectKinds GetKind(Item UsedItem)
        {
            switch (UsedItem.SpecialEffect)
            {
                case Item.SpecialEffects.Revive:
                    return EffectKinds.Revival;

                case Item.SpecialEffects.AddMaximumWater:
                    return EffectKinds.Gourd;

                case Item.SpecialEffects.AddMaximumHP:
                    return EffectKinds.FruitOfEden;

                case Item.SpecialEffects.AddPackSlots:
                    return EffectKinds.Pocket;

                case Item.SpecialEffects.FavouriteFood:
                    return EffectKinds.Status;
            }

            Item.ItemUses AilmentUses = Item.ItemUses.CureFreeze | Item.ItemUses.CurePoison | Item.ItemUses.CureCurse | Item.ItemUses.CureGoo | Item.ItemUses.Stamina;
            if (UsedItem.HasKind(Item.ItemKinds.HasEffect) && (UsedItem.Uses & AilmentUses) != 0)
            {
                return EffectKinds.Ailment;
            }

            if (UsedItem.SpecialEffect == Item.SpecialEffects.HealWithThirst || (UsedItem.HasKind(Item.ItemKinds.Restores) && UsedItem.HasUse(Item.ItemUses.HealHP)))
            {
                return EffectKinds.HealHP;
            }

            if (UsedItem.HasKind(Item.ItemKinds.Restores) && UsedItem.HasUse(Item.ItemUses.Drink))
            {
                return EffectKinds.Drink;
            }

            return EffectKinds.None;
        }

        private static int GetCuredMessage(Item UsedItem)
        {
            Item.ItemUses AllCures = Item.ItemUses.CureFreeze | Item.ItemUses.CurePoison | Item.ItemUses.CureCurse | Item.ItemUses.CureGoo;
            if (UsedItem.HasUse(AllCures))
            {
                return AllCuredMessage;
            }

            if (UsedItem.HasUse(Item.ItemUses.CurePoison))
            {
                return PoisonCuredMessage;
            }

            if (UsedItem.HasUse(Item.ItemUses.CureCurse))
            {
                return CurseCuredMessage;
            }

            if (UsedItem.HasUse(Item.ItemUses.CureGoo))
            {
                return GooCuredMessage;
            }

            return MenuMessages.NoMessage;
        }

        /// <summary>
        /// An item was used on a character: Name is the character's, Value what the item raised.
        /// </summary>
        public void StartOnCharacter(Item UsedItem, string Name, int Value, DungeonSounds Sounds)
        {
            this.Name = Name;
            this.Value = Value;
            switch (GetKind(UsedItem))
            {
                case EffectKinds.HealHP:
                    Start(EffectKinds.HealHP, new Vector2(-5f, -6f), MenuMessages.NoMessage);
                    Sounds.Play(DungeonSoundNumbers.EffectChime);
                    break;

                case EffectKinds.Drink:
                    Start(EffectKinds.Drink, new Vector2(-5f, -3f), MenuMessages.NoMessage);
                    break;

                case EffectKinds.Status:
                    Start(EffectKinds.Status, new Vector2(-5f, -6f), StatusMessage);
                    Sounds.PlaySpecial(DungeonSoundNumbers.ItemUseSpecial);
                    break;

                case EffectKinds.Ailment:
                    Start(EffectKinds.Ailment, new Vector2(-6f, -2f), GetCuredMessage(UsedItem));
                    if (UsedItem.HasUse(Item.ItemUses.Stamina))
                    {
                        Sounds.Play(DungeonSoundNumbers.PowerUp);
                    }
                    else
                    {
                        Sounds.Play(DungeonSoundNumbers.EffectChime);
                    }
                    break;

                case EffectKinds.Revival:
                    Start(EffectKinds.Revival, new Vector2(-5f, -2f), RevivalMessage);
                    Sounds.PlaySpecial(DungeonSoundNumbers.ItemUseSpecial);
                    break;

                case EffectKinds.Gourd:
                    Start(EffectKinds.Gourd, new Vector2(-5f, -6f), GourdMessage);
                    Sounds.PlaySpecial(DungeonSoundNumbers.ItemUseSpecial);
                    break;

                case EffectKinds.FruitOfEden:
                    Start(EffectKinds.FruitOfEden, new Vector2(-5f, -6f), FruitOfEdenMessage);
                    Sounds.PlaySpecial(DungeonSoundNumbers.ItemUseSpecial);
                    break;

                case EffectKinds.Pocket:
                    Start(EffectKinds.Pocket, new Vector2(19f, 9f), PocketMessage);
                    Sounds.PlaySpecial(DungeonSoundNumbers.ItemUseSpecial);
                    break;

                default:
                    Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    break;
            }
        }

        /// <summary>
        /// A powder was used on the weapon the character's panel shows.
        /// </summary>
        public void StartOnEquippedWeapon(DungeonSounds Sounds)
        {
            Start(EffectKinds.Repair, new Vector2(-16f, 1f), MenuMessages.NoMessage);
            Sounds.Play(DungeonSoundNumbers.WeaponRepair);
        }

        /// <summary>
        /// A powder was used on a weapon of the board, in this column and visible row.
        /// </summary>
        public void StartOnBoardWeapon(int Column, int VisibleRow, DungeonSounds Sounds)
        {
            Start(EffectKinds.Repair, new Vector2((int)(4.3f + 3.2f * Column), (int)(6.7f - 3.2f * VisibleRow)), MenuMessages.NoMessage);
            Sounds.Play(DungeonSoundNumbers.WeaponRepair);
        }

        private void Start(EffectKinds NewKind, Vector2 NewPlace, int NewMessage)
        {
            Kind = NewKind;
            Place = NewPlace;
            Message = NewMessage;
            Ticks = 0;
            IsFinished = false;
            IsWaiting = true;
        }

        public void SetModel(CharacterModel Model)
        {
            this.Model = Model;
            IsWaiting = false;
        }

        public void Stop()
        {
            Kind = EffectKinds.None;
            Model = null;
            IsWaiting = false;
            IsFinished = false;
        }

        private int GetMotion()
        {
            switch (Kind)
            {
                case EffectKinds.HealHP:
                    return 0;

                case EffectKinds.Drink:
                    return 1;

                case EffectKinds.Status:
                    return 3;

                case EffectKinds.Ailment:
                case EffectKinds.Revival:
                    return 4;

                case EffectKinds.Gourd:
                    return 5;

                case EffectKinds.FruitOfEden:
                    return 6;

                default:
                    return 2;
            }
        }

        /// <summary>
        /// One tick. An effect without a message stops by itself at the end of its motion.
        /// </summary>
        public void Step(DungeonSounds Sounds)
        {
            if (IsWaiting || IsFinished)
            {
                return;
            }

            ++Ticks;
            if (Kind == EffectKinds.Drink && Ticks == DrinkChimeTick)
            {
                Sounds.Play(DungeonSoundNumbers.EffectChime);
            }

            if (Model != null && Ticks / DungeonPlayer.TicksPerSecond < Model.GetMotionDuration(GetMotion()))
            {
                return;
            }

            if (Message == MenuMessages.NoMessage)
            {
                Stop();
            }
            else
            {
                IsFinished = true;
            }
        }

        public void PoseModel()
        {
            Model.Pose(GetMotion(), Ticks / DungeonPlayer.TicksPerSecond, false);
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateTranslation(Place.X, Place.Y, 1f);
        }
    }
}
