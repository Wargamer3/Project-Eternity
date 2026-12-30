using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Item
    {
        public readonly string RelativePath;

        public string Name;
        public string Description;

        public string Bulk;
        public string Tags;
        public string[] ArrayTags;

        public List<Trait> ListTraits;
        public List<string> ListTraitsRelativePath;

        public CharacterCapability[] ArrayCapability;
        public string[] ArrayCapabilityPath;
        // The rank of the spell the item holds, such as a 3rd-rank scroll. 0 for an item that holds no spell.
        public int HeldSpellRank;
        // The spell every copy of the item holds, such as the fireball of a wand of smoldering fireballs. Empty when each copy holds the spell it was made with.
        public string HeldSpellPath;
        // How many times a day each copy can be activated, such as once for a wand. 0 for an item without daily uses, such as a scroll used up when it is cast.
        public int UsesPerDay;
        // The spells a staff casts, each at its rank. Empty for an item that is not a staff.
        public readonly List<StaffSpell> ListStaffSpell;
        // The light every copy of the item sheds while it is lit. A light without a radius for an item that sheds none.
        public ItemLight Light;
        // The spell this copy of the item holds, such as the fireball of a scroll. Null for a copy that holds none.
        private Spell StoredSpell;
        // A copy with daily uses is kept apart from the other copies: each has its own uses. So is a copy taken from its stack to be lit or to get its own light.
        private string CopyId;
        // The times this copy was activated since the daily preparations, whether it was overcharged since then, and whether it is broken, which keeps it from being activated.
        public int UsesToday;
        public bool OverchargedToday;
        public bool IsBroken;
        // The charges a staff copy holds since its daily preparation, and whether its carrier prepares this copy each day.
        public int Charges;
        public bool IsChosenForPreparation;
        // Whether the copy's light is lit, and how long it still burns. A light that never burns out is lit from the start.
        public bool IsLit;
        public double LightHoursLeft;
        // The light a spell gave this copy, such as a gemstone made to glow, which it sheds instead of the item's own. Null for a copy without one.
        public ItemLight AddedLight;

        // Copies that hold different spells are kept in different stacks, and so is each copy with daily uses or charges.
        internal string InventoryKey
        {
            get
            {
                string Key = RelativePath;
                if (string.IsNullOrEmpty(RelativePath))
                {
                    Key = Name;
                }

                if (StoredSpell != null)
                {
                    Key += "|" + StoredSpell.RelativePath;
                }

                if (CopyId.Length > 0)
                {
                    Key += "#" + CopyId;
                }

                return Key;
            }
        }

        public Item()
        {
            RelativePath = string.Empty;

            Name = string.Empty;
            Description = string.Empty;

            ListTraits = new List<Trait>(0);
            ListTraitsRelativePath = new List<string>(0);
            ArrayCapability = new CharacterCapability[0];
            ArrayCapabilityPath = new string[0];
            HeldSpellPath = string.Empty;
            ListStaffSpell = new List<StaffSpell>();
            Light = new ItemLight();
            CopyId = string.Empty;
        }

        public Item(string ItemPath, ContentManager Content)
        {
            RelativePath = ItemPath;
            FileStream FS = new FileStream("Content/Life Sim/Items/" + ItemPath + ".pei", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            byte ListTraitsCount = BR.ReadByte();
            ListTraits = new List<Trait>(ListTraitsCount);
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                string TraitPath = BR.ReadString();
                ListTraitsRelativePath.Add(TraitPath);
                ListTraits.Add(new Trait(TraitPath));
            }

            Bulk = BR.ReadString();
            byte ArrayTagsCount = BR.ReadByte();
            ArrayTags = new string[ArrayTagsCount];
            for (int T = 0; T < ArrayTagsCount; ++T)
            {
                ArrayTags[T] = BR.ReadString();
            }

            byte CapabilityCount = BR.ReadByte();
            ArrayCapability = new CharacterCapability[CapabilityCount];
            ArrayCapabilityPath = new string[CapabilityCount];

            for (int S = 0; S < CapabilityCount; ++S)
            {
                string CapabilityName = BR.ReadString();
                ArrayCapabilityPath[S] = CapabilityName;
                ArrayCapability[S] = new CharacterCapability(CapabilityName, Content);
                ArrayCapability[S].SourceItem = this;
            }

            HeldSpellRank = BR.ReadInt32();
            HeldSpellPath = BR.ReadString();
            UsesPerDay = BR.ReadInt32();
            int StaffSpellCount = BR.ReadUInt16();
            ListStaffSpell = new List<StaffSpell>(StaffSpellCount);
            for (int S = 0; S < StaffSpellCount; S++)
            {
                ListStaffSpell.Add(new StaffSpell(BR.ReadInt32(), BR.ReadString()));
            }

            Light = new ItemLight(BR.ReadInt32(), BR.ReadInt32(), BR.ReadBoolean(), BR.ReadSingle(), BR.ReadString(), BR.ReadBoolean(), BR.ReadInt32());
            LightHoursLeft = Light.BurnHours;
            IsLit = Light.IsLightSource() && !Light.BurnsOut();

            BR.Close();
            FS.Close();

            CopyId = string.Empty;
            if (UsesPerDay > 0 || IsStaff())
            {
                CopyId = Guid.NewGuid().ToString("N");
            }

            if (IsStaff() && ArrayCapability.Length > 0)
            {
                CreateStaffCapabilities(ArrayCapabilityPath[0], Content);
            }

            if (HeldSpellPath.Length > 0)
            {
                StoreSpell(new Spell(HeldSpellPath));
            }
        }

        public bool IsStaff()
        {
            return ListStaffSpell.Count > 0;
        }

        // The light the copy sheds while it is lit: the light a spell gave it, or else the item's own.
        public ItemLight GetLight()
        {
            if (AddedLight != null)
            {
                return AddedLight;
            }

            return Light;
        }

        // True when the copy lights the place around its carrier now.
        public bool ShedsLight()
        {
            return IsLit && GetLight().IsLightSource();
        }

        // Keeps the copy apart from the other copies of its stack, such as a torch being lit: it gets its own stack.
        public void MakeOwnCopy()
        {
            if (CopyId.Length == 0)
            {
                CopyId = Guid.NewGuid().ToString("N");
            }
        }

        // A staff casts each spell of its list through its own copy of the item's capability, so each spell is its own line in the menus.
        private void CreateStaffCapabilities(string CapabilityPath, ContentManager Content)
        {
            ArrayCapability = new CharacterCapability[ListStaffSpell.Count];
            for (int S = 0; S < ListStaffSpell.Count; S++)
            {
                ArrayCapability[S] = new CharacterCapability(CapabilityPath, Content);
                ArrayCapability[S].SourceItem = this;
                ArrayCapability[S].SourceItemSpell = new Spell(ListStaffSpell[S].SpellPath);
                ArrayCapability[S].SourceItemSpellRank = ListStaffSpell[S].Rank;
            }

            RefreshCapabilityNames();
        }

        public bool HasStoredSpell()
        {
            return StoredSpell != null;
        }

        public Spell GetStoredSpell()
        {
            return StoredSpell;
        }

        // A spell the item can hold: a spell, not a cantrip or a focus spell, of the item's rank or lower, and the item's own spell for an item that always holds the same one.
        public bool CanHoldSpell(Spell HeldSpell)
        {
            if (HeldSpellPath.Length > 0)
            {
                return string.Equals(HeldSpell.RelativePath, HeldSpellPath, StringComparison.OrdinalIgnoreCase);
            }

            return HeldSpellRank > 0 && HeldSpell.SpellType == Spell.SpellTypes.Spell && HeldSpell.Rank <= HeldSpellRank;
        }

        // True when each copy is made with the spell it holds, such as a scroll, instead of always holding the same one.
        public bool HoldsChosenSpell()
        {
            return HeldSpellRank > 0 && HeldSpellPath.Length == 0;
        }

        // This copy holds the spell, such as a scroll written with it. Its capabilities cast that spell.
        public void StoreSpell(Spell HeldSpell)
        {
            StoredSpell = HeldSpell;
            foreach (CharacterCapability ItemCapability in ArrayCapability)
            {
                ItemCapability.SourceItemSpell = HeldSpell;
                ItemCapability.SourceItemSpellRank = HeldSpellRank;
            }

            RefreshCapabilityNames();
        }

        // The capabilities of the copy, such as casting its spell, take its name in the menus, with the spell each casts for a staff.
        public void RefreshCapabilityNames()
        {
            foreach (CharacterCapability ItemCapability in ArrayCapability)
            {
                ItemCapability.Name = GetDisplayName();
                if (IsStaff() && ItemCapability.SourceItemSpellRank > 0)
                {
                    ItemCapability.Name = GetDisplayName() + ": " + ItemCapability.SourceItemSpell.Name + " (rank " + ItemCapability.SourceItemSpellRank + ")";
                }
                else if (IsStaff())
                {
                    ItemCapability.Name = GetDisplayName() + ": " + ItemCapability.SourceItemSpell.Name;
                }
            }
        }

        // The broken copy works again.
        public void Mend()
        {
            IsBroken = false;
            RefreshCapabilityNames();
        }

        // The copy can be activated once more today.
        public void GiveUseBack()
        {
            UsesToday--;
            RefreshCapabilityNames();
        }

        // True when the copy can be activated now: it is not broken, and it has a use left today or can still be overcharged.
        public bool CanBeActivatedToday()
        {
            return !IsBroken && (UsesPerDay == 0 || UsesToday < UsesPerDay || !OverchargedToday);
        }

        // True when the copy was activated as many times as it can be today: activating it again overcharges it.
        public bool NeedsOvercharge()
        {
            return UsesPerDay > 0 && UsesToday >= UsesPerDay;
        }

        // The name of the item, with the spell a copy made with its spell holds, and whether the copy is broken or used today.
        public string GetDisplayName()
        {
            string DisplayName = Name;
            if (StoredSpell != null && HeldSpellPath.Length == 0)
            {
                DisplayName = Name + " of " + StoredSpell.Name;
            }

            if (IsBroken)
            {
                return DisplayName + " (broken)";
            }

            if (IsStaff())
            {
                return DisplayName + " (" + Charges + " charges)";
            }

            if (NeedsOvercharge())
            {
                return DisplayName + " (used today)";
            }

            if (IsLit && GetLight().BurnsOut())
            {
                return DisplayName + " (lit)";
            }

            return DisplayName;
        }

        internal string GetWearSlot()
        {
            if (ArrayTags != null)
            {
                const string WearableTagPrefix = "Wearable/";
                foreach (string ActiveTag in ArrayTags)
                {
                    if (ActiveTag.StartsWith(WearableTagPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return ActiveTag.Substring(WearableTagPrefix.Length);
                    }
                }
            }
            return string.Empty;
        }
    }
}
