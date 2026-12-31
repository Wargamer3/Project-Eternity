using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Something a defeated monster leaves on the floor: money, the floor's gate key, its rare item or an attachment.
    /// The choice follows MonstorUnit's death in the game (SetKey, then SelectAttachi).
    /// </summary>
    public class DungeonDrop
    {
        public enum DropKinds { Money, Key, Item, Attachment, Treasure }

        /// <summary>
        /// CRandomItem's states: a drop rises out of the monster, then waits to be taken; taken money hops once more before it goes.
        /// </summary>
        public enum DropStates { Rising, Waiting, Taken }

        /// <summary>
        /// CRandomItem::CheckPosition: Toan's feet within 5 of the drop take it. The drop stands 1.75 over where it fell (CRandomItem::Set), and a
        /// drop refused for want of room waits until he is 8.5 away to be offered again.
        /// </summary>
        public const float PickUpRadius = 5f;
        public const float PickUpHeight = 1.75f;
        public const float RefusedDistance = 8.5f;

        /// <summary>
        /// CRandomItem::Step and Draw: the phase grows by Pi / 30 a tick, the drop drawn 8 x sin(phase) higher, as a 3.5 cell of the dungeon's
        /// gatekey sheet. Rising ends past Pi; taken money is gone past 0.8 Pi. The game leaves a drop more than 200 away undrawn.
        /// </summary>
        public const float PhaseStep = 0.10471976f;
        public const float TakenPhaseEnd = 2.5132742f;
        public const float HopHeight = 8f;
        public const float DrawSize = 3.5f;
        public const float DrawDistance = 200f;
        public const int CellSize = 0x40;
        public const string SheetNameStart = "gatekey0";

        private const int RareItemChance = 10;
        private const int AttachmentChance = 70;
        private const int ElementAttachmentChance = 30;
        private const float StolenMoneyOffset = 3f;
        private const string ShinyStoneName = "Shiny Stone";
        private const string RedBerryName = "Red Berry";

        public readonly DropKinds Kind;
        public readonly Vector3 Position;
        public readonly int Money;
        public readonly string ItemName;
        public readonly Attachment DroppedAttachment;

        /// <summary>
        /// What a champion leaves, for the Treasure kind.
        /// </summary>
        public readonly DungeonBoxItem Treasure;
        public DropStates State;
        public float Phase;

        public string Name
        {
            get
            {
                if (Kind == DropKinds.Money)
                {
                    return Money + " Gilda";
                }

                if (Kind == DropKinds.Attachment)
                {
                    return DroppedAttachment.Name;
                }

                return ItemName;
            }
        }

        public DungeonDrop(DropKinds Kind, Vector3 Position, int Money, string ItemName, Attachment DroppedAttachment)
        {
            this.Kind = Kind;
            this.Position = Position;
            this.Money = Money;
            this.ItemName = ItemName;
            this.DroppedAttachment = DroppedAttachment;
            Treasure = null;
            State = DropStates.Rising;
            Phase = 0f;
        }

        public DungeonDrop(Vector3 Position, DungeonBoxItem Treasure)
        {
            Kind = DropKinds.Treasure;
            this.Position = Position;
            Money = 0;
            ItemName = Treasure.Path;
            DroppedAttachment = null;
            this.Treasure = Treasure;
            State = DropStates.Rising;
            Phase = 0f;
        }

        /// <summary>
        /// Where the drop shows: 1.75 over where it fell, plus its hop.
        /// </summary>
        public Vector3 DrawPosition
        {
            get { return Position + new Vector3(0f, PickUpHeight + HopHeight * (float)Math.Sin(Phase), 0f); }
        }

        public bool IsGone
        {
            get { return State == DropStates.Taken && Phase > TakenPhaseEnd; }
        }

        /// <summary>
        /// CRandomItem::Step for one drop. True on the tick it stops rising, when the game plays SE_RANDOM_ITEM_EMPTY for money
        /// and SE_RANDOM_ITEM for anything else.
        /// </summary>
        public bool Step()
        {
            if (State == DropStates.Waiting)
            {
                return false;
            }

            Phase += PhaseStep;
            if (State == DropStates.Rising && Phase > MathHelper.Pi)
            {
                State = DropStates.Waiting;
                Phase = 0f;
                return true;
            }

            return false;
        }

        /// <summary>
        /// CRandomItem::Draw's cell of the gatekey sheet: money at 0x40, 0; the dungeon's key at 0, 0; Shiny Stone at 0x40, 0x40; Red Berry at 0, 0x40;
        /// element attachments at 0, 0x80; slayers at 0x40, 0x80; anything else at 0x40, 0xC0. A rare item that is an attachment is passed as it.
        /// </summary>
        public static Rectangle GetCell(DropKinds Kind, string ItemName, Attachment DroppedAttachment)
        {
            if (Kind == DropKinds.Money)
            {
                return new Rectangle(CellSize, 0, CellSize, CellSize);
            }

            if (Kind == DropKinds.Key)
            {
                return new Rectangle(0, 0, CellSize, CellSize);
            }

            if (DroppedAttachment != null && DroppedAttachment.Category == Attachment.AttachmentCategories.Element)
            {
                return new Rectangle(0, 2 * CellSize, CellSize, CellSize);
            }

            if (DroppedAttachment != null && DroppedAttachment.Category == Attachment.AttachmentCategories.Slayer)
            {
                return new Rectangle(CellSize, 2 * CellSize, CellSize, CellSize);
            }

            if (ItemName == ShinyStoneName)
            {
                return new Rectangle(CellSize, CellSize, CellSize, CellSize);
            }

            if (ItemName == RedBerryName)
            {
                return new Rectangle(0, CellSize, CellSize, CellSize);
            }

            return new Rectangle(CellSize, 3 * CellSize, CellSize, CellSize);
        }

        /// <summary>
        /// Adds what the monster leaves behind to ListDrop, as CMonstorUnit::Step does once the monster is dead.
        /// Only monsters that drop items and can be locked on to leave anything. The key holder drops its key, otherwise the rare item has a 10% chance,
        /// otherwise an attachment has a 71% chance. Money only appears when none of these did. Any monster gives back the money it stole first;
        /// one that did never drops money of its own.
        /// OnlyUncreditedKillsDropAttachments keeps the game's rule: the attachment is dropped only when no character is credited with the kill,
        /// so a kill with the character's own weapon never drops one; it falls back to money instead.
        /// </summary>
        public static void AddDrops(DungeonMonster DefeatedMonster, OwnedWeapon Weapon, List<Attachment> ListAttachment,
            bool OnlyUncreditedKillsDropAttachments, Random DropRandom, List<DungeonDrop> ListDrop)
        {
            Monster Definition = DefeatedMonster.Definition;
            Vector3 GroundPosition = DefeatedMonster.Position - new Vector3(0f, DefeatedMonster.GroundDistance, 0f);

            // Money it stole from Toan comes back first, 3 to the side, whatever else the monster drops, and keeps it from dropping its own money.
            bool CanDropMoney = true;
            if (DefeatedMonster.StolenMoney > 0)
            {
                ListDrop.Add(new DungeonDrop(DropKinds.Money, GroundPosition + new Vector3(StolenMoneyOffset, 0f, 0f), DefeatedMonster.StolenMoney, string.Empty, null));
                CanDropMoney = false;
            }

            if (DefeatedMonster.Champion != null)
            {
                ListDrop.Add(new DungeonDrop(GroundPosition, DefeatedMonster.Champion.Treasure));
                if (Definition.Money > 0)
                {
                    ListDrop.Add(new DungeonDrop(DropKinds.Money, GroundPosition - new Vector3(StolenMoneyOffset, 0f, 0f), Definition.Money * DungeonChampion.MoneyRate,
                        string.Empty, null));
                }

                return;
            }

            if (!Definition.DropsItems || Definition.Kind == Monster.MonsterKinds.NoLockOn)
            {
                return;
            }

            if (DefeatedMonster.HeldKeyName.Length > 0)
            {
                ListDrop.Add(new DungeonDrop(DropKinds.Key, GroundPosition, 0, DefeatedMonster.HeldKeyName, null));
                return;
            }

            if (!string.IsNullOrEmpty(Definition.RareItem) && DropRandom.Next(100) < RareItemChance)
            {
                ListDrop.Add(new DungeonDrop(DropKinds.Item, GroundPosition, 0, Definition.RareItem, null));
                return;
            }

            Attachment DroppedAttachment = SelectAttachment(Definition, ListAttachment, DropRandom);
            if (DroppedAttachment != null && (!OnlyUncreditedKillsDropAttachments || !DefeatedMonster.IsKilledByWeapon))
            {
                ListDrop.Add(new DungeonDrop(DropKinds.Attachment, GroundPosition, 0, string.Empty, DroppedAttachment));
                return;
            }

            if (CanDropMoney && DropRandom.Next(100) < Definition.MoneyChance)
            {
                int Money = Definition.Money + (int)(Definition.Money * DropRandom.NextDouble() * 0.5);
                if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.BigBucks))
                {
                    Money *= 2;
                }

                if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Poor) && Money >= 2)
                {
                    Money /= 2;
                }

                if (Money > 0)
                {
                    ListDrop.Add(new DungeonDrop(DropKinds.Money, GroundPosition, Money, string.Empty, null));
                }
            }
        }

        /// <summary>
        /// SelectAttachi: a roll of 70 or less out of 100 gives an attachment. Then, when GetDropElement finds an element, a 30% chance gives that element's attachment;
        /// otherwise the monster drops the attachment against its family.
        /// </summary>
        private static Attachment SelectAttachment(Monster Definition, List<Attachment> ListAttachment, Random DropRandom)
        {
            if (DropRandom.Next(100) > AttachmentChance)
            {
                return null;
            }

            bool IsElementRolled = DropRandom.Next(100) < ElementAttachmentChance;
            int DropElement = GetDropElement(Definition);

            if (IsElementRolled && DropElement >= 0)
            {
                Attachment ElementAttachment = FindAttachment(ListAttachment, Attachment.AttachmentCategories.Element, DropElement);
                if (ElementAttachment != null)
                {
                    return ElementAttachment;
                }
            }

            return FindAttachment(ListAttachment, Attachment.AttachmentCategories.Slayer, WeaponAttributes.ElementCount + (int)Definition.Family);
        }

        /// <summary>
        /// The element whose attachment the monster can drop: the first of its highest elemental values.
        /// The game starts its search on fire and only keeps an element that beats the best so far, so when fire is highest, or tied for highest, there is none (-1).
        /// </summary>
        public static int GetDropElement(Monster Definition)
        {
            int[] ArrayRate = new int[] { Definition.FireRate, Definition.IceRate, Definition.ThunderRate, Definition.WindRate, Definition.HolyRate };
            int HighestElement = 0;

            for (int E = 1; E < ArrayRate.Length; ++E)
            {
                if (ArrayRate[E] > ArrayRate[HighestElement])
                {
                    HighestElement = E;
                }
            }

            if (HighestElement == 0)
            {
                return -1;
            }

            return HighestElement;
        }

        /// <summary>
        /// The first attachment of a category that raises the given attribute.
        /// </summary>
        private static Attachment FindAttachment(List<Attachment> ListAttachment, Attachment.AttachmentCategories Category, int AttributeIndex)
        {
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                if (ActiveAttachment.Category == Category && ActiveAttachment.Attributes.GetValue(AttributeIndex) > 0)
                {
                    return ActiveAttachment;
                }
            }

            return null;
        }
    }
}
