using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterSave
    {
        private const string DirectoryPath = "User data/Saves/Life Sim";
        private const string Signature = "Life Sim Character";
        private const int Format = 23;

        public readonly Guid Id;
        public readonly string World;
        public readonly string Name;
        public readonly int ChunkX;
        public readonly int ChunkZ;
        public readonly Vector3 Position;

        private CharacterSave(Guid Id, string World, string Name, int ChunkX, int ChunkZ, Vector3 Position)
        {
            this.Id = Id;
            this.World = World;
            this.Name = Name;
            this.ChunkX = ChunkX;
            this.ChunkZ = ChunkZ;
            this.Position = Position;
        }

        private static string GetFolder()
        {
            if (ScenePlaySession.InPreview)
            {
                return ScenePlaySession.CharacterFolder;
            }
            return ContentPaths.GetUserPath(DirectoryPath);
        }

        internal void CopyTo(string Folder)
        {
            Directory.CreateDirectory(Folder);
            File.Copy(GetFilePath(Id), Path.Combine(Folder, Id.ToString("N") + ".bin"));
        }

        private static string GetFilePath(Guid Id)
        {
            return Path.Combine(GetFolder(), Id.ToString("N") + ".bin");
        }

        public static string GetWorldName(WorldSlot Slot)
        {
            if (Slot == null)
            {
                return string.Empty;
            }
            if (Slot.CharacterKey.Length > 0)
            {
                return Slot.CharacterKey;
            }
            return Slot.StorageName;
        }

        public static List<CharacterSave> GetCharacters(string World)
        {
            List<CharacterSave> ListSave = new List<CharacterSave>();
            if (string.IsNullOrEmpty(World) || !Directory.Exists(GetFolder()))
            {
                return ListSave;
            }

            foreach (string FilePath in Directory.EnumerateFiles(GetFolder(), "*.bin"))
            {
                if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(FilePath), "N", out Guid Id))
                {
                    CharacterSave Save = ReadHeaderFile(Id);
                    if (Save != null && Save.World == World)
                    {
                        ListSave.Add(Save);
                    }
                }
            }
            ListSave.Sort(CompareNames);
            return ListSave;
        }

        private static int CompareNames(CharacterSave First, CharacterSave Second)
        {
            int Result = StringComparer.OrdinalIgnoreCase.Compare(First.Name, Second.Name);
            if (Result == 0)
            {
                return First.Id.CompareTo(Second.Id);
            }
            return Result;
        }

        private static CharacterSave ReadHeaderFile(Guid Id)
        {
            try
            {
                using FileStream Stream = File.OpenRead(GetFilePath(Id));
                using BinaryReader BR = new BinaryReader(Stream);
                return ReadHeader(BR, Id);
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static CharacterSave ReadHeader(BinaryReader BR, Guid FileId)
        {
            if (BR.ReadString() != Signature || BR.ReadInt32() != Format || !Guid.TryParseExact(BR.ReadString(), "N", out Guid Id) || Id != FileId || Id == Guid.Empty)
            {
                return null;
            }
            string World = BR.ReadString();
            string Name = BR.ReadString();
            int ChunkX = BR.ReadInt32();
            int ChunkZ = BR.ReadInt32();
            Vector3 Position = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            if (!float.IsFinite(Position.X) || !float.IsFinite(Position.Y) || !float.IsFinite(Position.Z))
            {
                return null;
            }
            return new CharacterSave(Id, World, Name, ChunkX, ChunkZ, Position);
        }

        private void WriteHeader(BinaryWriter BW)
        {
            BW.Write(Signature);
            BW.Write(Format);
            BW.Write(Id.ToString("N"));
            BW.Write(World);
            BW.Write(Name);
            BW.Write(ChunkX);
            BW.Write(ChunkZ);
            BW.Write(Position.X);
            BW.Write(Position.Y);
            BW.Write(Position.Z);
        }

        internal CharacterSave Rename(string NewName)
        {
            string FilePath = GetFilePath(Id);
            string TemporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                CharacterSave Renamed;
                using (FileStream Source = File.OpenRead(FilePath))
                using (BinaryReader Reader = new BinaryReader(Source))
                {
                    CharacterSave Current = ReadHeader(Reader, Id);
                    if (Current == null || Current.World != World || Current.Name != Name)
                    {
                        return null;
                    }
                    Renamed = new CharacterSave(Id, World, NewName, Current.ChunkX, Current.ChunkZ, Current.Position);
                    using FileStream Destination = new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write);
                    using BinaryWriter Writer = new BinaryWriter(Destination);
                    Renamed.WriteHeader(Writer);
                    Writer.Flush();
                    Source.CopyTo(Destination);
                    Destination.Flush(true);
                }
                File.Move(TemporaryPath, FilePath, true);
                return Renamed;
            }
            finally
            {
                CleanTemporarySave(TemporaryPath);
            }
        }

        internal bool Recycle()
        {
            CharacterSave Current = ReadHeaderFile(Id);
            if (Current == null || Current.World != World || Current.Name != Name)
            {
                return false;
            }
            FileSystem.DeleteFile(Path.GetFullPath(GetFilePath(Id)), UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
            return true;
        }

        internal static bool Save(PlayerCharacter Character, string World, MapInfo Map, out string Message)
        {
            if (string.IsNullOrEmpty(World) || Map == null)
            {
                Message = "Choose an overworld location before saving.";
                return false;
            }

            Guid Id = Character.CharacterSaveId;
            if (Id == Guid.Empty)
            {
                Id = Guid.NewGuid();
            }
            string FilePath = GetFilePath(Id);
            string TemporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(GetFolder());
                using (FileStream Stream = new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write))
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    CharacterSave Header = new CharacterSave(Id, World, GetText(Character.Name), Map.ChunkX, Map.ChunkZ, Character.Position);
                    Header.WriteHeader(BW);
                    WriteBuild(BW, Character);
                    WriteInventory(BW, Character);
                    WriteCombat(BW, Character);
                    BW.Write(Character.Hunger);
                    BW.Write(Character.Hygiene);
                    BW.Write(Character.Sleep);
                    BW.Write(Character.Social);
                    BW.Write(Character.Comfort);
                    BW.Write(Character.Bladder);
                    BW.Write(Character.Fun);
                    BW.Write(GetText(Character.Life.Tool));
                    BW.Write(Character.Life.Cooking);
                    BW.Write(Character.Life.Gardening);
                    BW.Write(Character.Life.Fishing);
                    BW.Write(Character.Life.Hunting);
                    BW.Write(Character.Life.Foraging);
                    BW.Write(Character.Life.Blacksmithing);
                    BW.Write(Character.Life.Alchemy);
                    BW.Write(Character.Life.Mining);
                    BW.Write(Character.TownPersonId);
                    Character.Combat.PreparedSlots.Write(BW);
                    Character.Combat.InnateUses.Write(BW);
                    Character.StudiedSpells.Write(BW);
                    WriteConditions(BW, Character);
                    Character.Afflictions.Write(BW);
                    Character.Combat.WriteWorldTimers(BW);
                    Character.ActiveSpells.Write(BW, Character.SharedMapContex.RootMapContainer.Home.Party);
                    Character.Story.Write(BW);
                    Character.Shortcuts.Write(BW);
                    Character.TurnShortcuts.Write(BW);
                    BW.Flush();
                    Stream.Flush(true);
                }
                File.Move(TemporaryPath, FilePath, true);
                Character.CharacterSaveId = Id;
                Message = "Saved " + Character.Name + ".";
                return true;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is OverflowException)
            {
                Message = "Could not save " + Character.Name + ". " + Error.Message;
                return false;
            }
            finally
            {
                CleanTemporarySave(TemporaryPath);
            }
        }

        private static void CleanTemporarySave(string TemporaryPath)
        {
            try
            {
                File.Delete(TemporaryPath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        internal PlayerCharacter Load(NavMapGameManager Manager, ContentManager Content, out string Message)
        {
            try
            {
                using FileStream Stream = File.OpenRead(GetFilePath(Id));
                using BinaryReader BR = new BinaryReader(Stream);
                CharacterSave Header = ReadHeader(BR, Id);
                if (Header == null || Header.World != World || Header.ChunkX != ChunkX || Header.ChunkZ != ChunkZ || Header.Position != Position)
                {
                    Message = "The character save changed. Open Join again to reload the list.";
                    return null;
                }
                PlayerCharacter Character = new PlayerCharacter(Manager, null, Header.Position);
                Character.Name = Header.Name;
                Character.CharacterSaveId = Id;
                ReadBuild(BR, Character, Content);
                ReadInventory(BR, Character, Content);
                ReadCombat(BR, Character);
                Character.Hunger = BR.ReadInt32();
                Character.Hygiene = BR.ReadInt32();
                Character.Sleep = BR.ReadInt32();
                Character.Social = BR.ReadInt32();
                Character.Comfort = BR.ReadInt32();
                Character.Bladder = BR.ReadInt32();
                Character.Fun = BR.ReadInt32();
                Character.Life.Tool = BR.ReadString();
                Character.Life.Cooking = BR.ReadInt32();
                Character.Life.Gardening = BR.ReadInt32();
                Character.Life.Fishing = BR.ReadInt32();
                Character.Life.Hunting = BR.ReadInt32();
                Character.Life.Foraging = BR.ReadInt32();
                Character.Life.Blacksmithing = BR.ReadInt32();
                Character.Life.Alchemy = BR.ReadInt32();
                Character.Life.Mining = BR.ReadInt32();
                Character.TownPersonId = BR.ReadString();
                Character.Combat.PreparedSlots.Read(BR);
                Character.Combat.InnateUses.Read(BR);
                Character.StudiedSpells.Read(BR);
                ReadConditions(BR, Character);
                Character.Afflictions.Read(BR);
                // What ends some hours from now counts them from the hour of the world.
                Character.SimHour = Manager.Clock.HoursPassed;
                Character.Combat.ReadWorldTimers(BR);
                Character.ActiveSpells.Read(BR);
                Character.Story.Read(BR);
                Character.Shortcuts.Read(BR);
                Character.TurnShortcuts.Read(BR);
                ConditionRules.RestoreDrainedHitPoints(Character);
                // The prepared spells give their capabilities.
                Character.UpdateStats();
                if (Stream.Position != Stream.Length)
                {
                    Message = "Could not load " + Name + ". The character save contains unexpected data.";
                    return null;
                }
                Character.LoadAppearance(string.Empty, Content);
                Message = string.Empty;
                return Character;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is FormatException || Error is ContentLoadException
                || Error is KeyNotFoundException || Error is ArgumentException)
            {
                Message = "Could not load " + Name + ". " + Error.Message;
                return null;
            }
        }

        private static void WriteBuild(BinaryWriter BW, PlayerCharacter Character)
        {
            BW.Write(GetText(Character.Description));
            BW.Write(GetSpritePath(Character.SpritPortraitPath, Character.RelativePath));
            BW.Write(GetSpritePath(Character.SpriteMapPath, Character.RelativePath));
            BW.Write(GetText(Character.Model3DPath));
            BW.Write(GetText(Character.Tags));
            BW.Write(Character.Ancestry.RelativePath);
            if (string.IsNullOrEmpty(Character.Ancestry.RelativePath))
            {
                BW.Write(Character.Ancestry.Name);
                BW.Write(Character.Ancestry.BaseHP);
                BW.Write(Character.Ancestry.Speed);
            }
            BW.Write(Character.Class.RelativePath);
            if (string.IsNullOrEmpty(Character.Class.RelativePath))
            {
                BW.Write(Character.Class.Name);
                BW.Write(Character.Class.BaseHP);
            }
            BW.Write(Character.Background.RelativePath);
            BW.Write(Character.Deity.RelativePath);
            string HeritagePath = string.Empty;
            if (Character.Heritage != null)
            {
                HeritagePath = Character.Heritage.RelativePath;
            }
            BW.Write(HeritagePath);
            BW.Write(Character.KeyAttribute.ToString());
            BW.Write(Character.Level);
            BW.Write(Character.Exp);
            BW.Write(Character.Age);
            BW.Write(Character.CharacterSex.ToString());
            Character.WriteLevelUpSelections(BW);
            LevelGain.WriteList(BW, Character.ListLevelGain);

            List<string> ListLanguage = new List<string>();
            if (Character.ListLanguage != null)
            {
                foreach (Language KnownLanguage in Character.ListLanguage)
                {
                    ListLanguage.Add(KnownLanguage.Name);
                }
            }
            WritePaths(BW, ListLanguage);
            List<string> ListCapabilityPath = new List<string>();
            if (Character.ArrayCapability != null)
            {
                foreach (CharacterCapability SavedCapability in Character.ArrayCapability)
                {
                    if (SavedCapability != null && !string.IsNullOrEmpty(SavedCapability.RelativePath))
                    {
                        ListCapabilityPath.Add(SavedCapability.RelativePath);
                    }
                }
            }
            WritePaths(BW, ListCapabilityPath);
            BW.Write(GetText(Character.AI.AIProfilePath));
        }

        private static string GetText(string Value)
        {
            if (Value == null)
            {
                return string.Empty;
            }
            return Value;
        }

        private static string GetSpritePath(string Path, string DefaultPath)
        {
            if (!string.IsNullOrEmpty(Path))
            {
                return Path;
            }
            return GetText(DefaultPath);
        }

        private static void ReadBuild(BinaryReader BR, PlayerCharacter Character, ContentManager Content)
        {
            Character.Description = BR.ReadString();
            Character.SpritPortraitPath = BR.ReadString();
            Character.SpriteMapPath = BR.ReadString();
            Character.Model3DPath = BR.ReadString();
            Character.Tags = BR.ReadString();
            string AncestryPath = BR.ReadString();
            if (string.IsNullOrEmpty(AncestryPath))
            {
                Character.Ancestry.Name = BR.ReadString();
                Character.Ancestry.BaseHP = BR.ReadByte();
                Character.Ancestry.Speed = BR.ReadByte();
                Trait Kind = new Trait { Name = Character.Ancestry.Name };
                Character.Ancestry.ListTraits.Add(Kind);
            }
            else
            {
                Character.Ancestry = new CharacterAncestry(AncestryPath, Content);
            }
            string ClassPath = BR.ReadString();
            if (string.IsNullOrEmpty(ClassPath))
            {
                Character.Class.Name = BR.ReadString();
                Character.Class.BaseHP = BR.ReadByte();
            }
            else
            {
                Character.Class = new CharacterClass(ClassPath, Content);
            }
            string BackgroundPath = BR.ReadString();
            if (!string.IsNullOrEmpty(BackgroundPath))
            {
                Character.Background = new CharacterBackground(BackgroundPath);
            }
            string DeityPath = BR.ReadString();
            if (!string.IsNullOrEmpty(DeityPath))
            {
                Character.Deity = new CharacterDeity(DeityPath, Content);
            }
            string HeritagePath = BR.ReadString();
            if (!string.IsNullOrEmpty(HeritagePath))
            {
                Character.Heritage = new CharacterHeritage(HeritagePath);
            }
            if (Enum.TryParse(BR.ReadString(), out PlayerCharacter.CharacterStats Attribute))
            {
                Character.SetKeyAttribute(Attribute);
            }
            Character.Level = BR.ReadInt32();
            Character.Exp = BR.ReadInt64();
            Character.Age = BR.ReadInt32();
            Enum.TryParse(BR.ReadString(), out Character.CharacterSex);
            Character.ReadLevelUpSelections(BR);
            LevelGain.ReadList(BR, Character.ListLevelGain);
            Character.ListLanguage = new List<Language>();
            foreach (string LanguageName in ReadPaths(BR))
            {
                Character.ListLanguage.Add(new Language { Name = LanguageName });
            }
            Character.ArrayCapabilityPath = ReadPaths(BR);
            Character.ArrayCapability = new CharacterCapability[Character.ArrayCapabilityPath.Length];
            for (int C = 0; C < Character.ArrayCapabilityPath.Length; C++)
            {
                Character.ArrayCapability[C] = new CharacterCapability(Character.ArrayCapabilityPath[C], Content);
            }
            Character.AI.AIProfilePath = BR.ReadString();
            if (!string.IsNullOrEmpty(Character.AI.AIProfilePath))
            {
                Character.AI.AIProfile = new CharacterAIProfile(Character.AI.AIProfilePath);
                Character.AI.AIProfile.LoadBehaviorSets();
            }
        }

        private static void WritePaths(BinaryWriter BW, IReadOnlyList<string> ListPath)
        {
            int Count = 0;
            if (ListPath != null)
            {
                Count = ListPath.Count;
            }
            BW.Write(Convert.ToUInt16(Count));
            if (ListPath != null)
            {
                foreach (string SavedPath in ListPath)
                {
                    BW.Write(GetText(SavedPath));
                }
            }
        }

        private static string[] ReadPaths(BinaryReader BR)
        {
            string[] ArrayPath = new string[BR.ReadUInt16()];
            for (int P = 0; P < ArrayPath.Length; P++)
            {
                ArrayPath[P] = BR.ReadString();
            }
            return ArrayPath;
        }

        internal static void WriteInventory(BinaryWriter BW, PlayerCharacter Character)
        {
            BW.Write(Character.Inventory.GetCarriedCoins());
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Character.Inventory.CopyCarried(ListCarried);
            BW.Write(Convert.ToUInt16(ListCarried.Count));
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                Item Item = CarriedStack.OwnedItem;
                BW.Write(Item.RelativePath);
                if (string.IsNullOrEmpty(Item.RelativePath))
                {
                    BW.Write(Item.Name);
                    BW.Write(GetText(Item.Description));
                    BW.Write(GetText(Item.Bulk));
                    BW.Write(GetText(Item.Tags));
                    WritePaths(BW, Item.ArrayTags);
                }
                BW.Write(CarriedStack.QuantityOwned);
                BW.Write(Character.Inventory.IsWorn(Item));
                string StoredSpellPath = string.Empty;
                if (Item.HasStoredSpell())
                {
                    StoredSpellPath = Item.GetStoredSpell().RelativePath;
                }

                BW.Write(StoredSpellPath);
                BW.Write(Item.UsesToday);
                BW.Write(Item.OverchargedToday);
                BW.Write(Item.IsBroken);
                BW.Write(Item.Charges);
                BW.Write(Item.IsChosenForPreparation);
                BW.Write(Item.IsLit);
                BW.Write(Item.LightHoursLeft);
                BW.Write(Item.AddedLight != null);
                if (Item.AddedLight != null)
                {
                    WriteItemLight(BW, Item.AddedLight);
                }
            }

            CharacterCombat Combat = Character.Combat;
            List<Weapon> ListWeapon = GetSavedWeapons(Character);
            BW.Write(Convert.ToUInt16(ListWeapon.Count));
            foreach (Weapon SavedWeapon in ListWeapon)
            {
                WriteWeapon(BW, SavedWeapon);
            }
            BW.Write(ListWeapon.IndexOf(Combat.Weapon));
            BW.Write(ListWeapon.IndexOf(Combat.OtherWeapon));

            Armor Armor = Combat.WornArmor;
            BW.Write(Armor != null);
            if (Armor != null)
            {
                BW.Write(Armor.RelativePath);
                BW.Write(Armor.Name);
                BW.Write(Armor.Description);
                BW.Write(Armor.Bulk);
                BW.Write(Armor.ItemBonus);
                BW.Write(Armor.DexCap);
                BW.Write(Armor.Category);
            }
            Shield Shield = Combat.HeldShield;
            BW.Write(Shield != null);
            if (Shield != null)
            {
                BW.Write(Shield.RelativePath);
                BW.Write(Shield.Name);
                BW.Write(Shield.Description);
                BW.Write(Shield.Bulk);
                BW.Write(Shield.RaisedBonus);
                BW.Write(Shield.Hardness);
            }
        }

        // The weapons of a character in the order its save writes them, which is the order of its list once loaded.
        public static List<Weapon> GetSavedWeapons(PlayerCharacter Character)
        {
            CharacterCombat Combat = Character.Combat;
            List<Weapon> ListWeapon = new List<Weapon>();
            if (Combat.ListWeapon != null)
            {
                ListWeapon.AddRange(Combat.ListWeapon);
            }

            if (Combat.Weapon != null && !ListWeapon.Contains(Combat.Weapon))
            {
                ListWeapon.Add(Combat.Weapon);
            }

            if (Combat.OtherWeapon != null && !ListWeapon.Contains(Combat.OtherWeapon))
            {
                ListWeapon.Add(Combat.OtherWeapon);
            }

            // Those that fight on their own still belong to it.
            if (Combat.CombatEncounter != null)
            {
                foreach (FreedWeapon ActiveWeapon in Combat.CombatEncounter.FreedWeapons.GetWeaponsOf(Character))
                {
                    ListWeapon.Add(ActiveWeapon.Weapon);
                }

                // So do those left in a creature.
                ListWeapon.AddRange(Combat.CombatEncounter.LodgedWeapons.GetWeaponsOf(Character));
            }

            return ListWeapon;
        }

        internal static void ReadInventory(BinaryReader BR, PlayerCharacter Character, ContentManager Content)
        {
            Character.Inventory.ClearForLoad();
            Character.Combat.Weapon = null;
            Character.Combat.OtherWeapon = null;
            Character.Combat.WornArmor = null;
            Character.Combat.HeldShield = null;
            Character.Inventory.RestoreCoins(BR.ReadInt32());
            int StackCount = BR.ReadUInt16();
            for (int S = 0; S < StackCount; S++)
            {
                string Path = BR.ReadString();
                Item Item;
                if (string.IsNullOrEmpty(Path))
                {
                    Item = new Item { Name = BR.ReadString(), Description = BR.ReadString(), Bulk = BR.ReadString(), Tags = BR.ReadString(), ArrayTags = ReadPaths(BR) };
                }
                else
                {
                    Item = new Item(Path, Content);
                }
                ItemInfo Stack = new ItemInfo(Item, BR.ReadByte());
                bool Worn = BR.ReadBoolean();
                string StoredSpellPath = BR.ReadString();
                if (StoredSpellPath.Length > 0)
                {
                    Item.StoreSpell(new Spell(StoredSpellPath));
                }

                Item.UsesToday = BR.ReadInt32();
                Item.OverchargedToday = BR.ReadBoolean();
                Item.IsBroken = BR.ReadBoolean();
                Item.Charges = BR.ReadInt32();
                Item.IsChosenForPreparation = BR.ReadBoolean();
                // A copy whose light differs from a new copy's, such as a torch being lit, was kept in a stack of its own.
                bool WasLitAtCreation = Item.IsLit;
                double HoursAtCreation = Item.LightHoursLeft;
                Item.IsLit = BR.ReadBoolean();
                Item.LightHoursLeft = BR.ReadDouble();
                if (BR.ReadBoolean())
                {
                    Item.AddedLight = ReadItemLight(BR);
                }

                if (Item.IsLit != WasLitAtCreation || Item.LightHoursLeft != HoursAtCreation || Item.AddedLight != null)
                {
                    Item.MakeOwnCopy();
                }

                Item.RefreshCapabilityNames();

                Character.Inventory.RestoreStack(Stack, Worn);
            }

            CharacterCombat Combat = Character.Combat;
            int WeaponCount = BR.ReadUInt16();
            Combat.ListWeapon = new List<Weapon>(WeaponCount);
            for (int W = 0; W < WeaponCount; W++)
            {
                Combat.ListWeapon.Add(ReadWeapon(BR, Content));
            }
            int Primary = BR.ReadInt32();
            int Secondary = BR.ReadInt32();
            if (Primary >= 0)
            {
                Combat.Weapon = Combat.ListWeapon[Primary];
            }
            if (Secondary >= 0)
            {
                Combat.OtherWeapon = Combat.ListWeapon[Secondary];
            }

            if (BR.ReadBoolean())
            {
                string Path = BR.ReadString();
                string Name = BR.ReadString();
                string Description = BR.ReadString();
                string Bulk = BR.ReadString();
                Armor Armor;
                if (string.IsNullOrEmpty(Path))
                {
                    Armor = new Armor { Name = Name, Description = Description, Bulk = Bulk };
                }
                else
                {
                    Armor = new Armor(Path, Content, null, null, null, null);
                }
                Armor.ItemBonus = BR.ReadInt32();
                Armor.DexCap = BR.ReadInt32();
                Armor.Category = BR.ReadString();
                Combat.WornArmor = Armor;
            }
            if (BR.ReadBoolean())
            {
                string Path = BR.ReadString();
                string Name = BR.ReadString();
                string Description = BR.ReadString();
                string Bulk = BR.ReadString();
                int RaisedBonus = BR.ReadInt32();
                int Hardness = BR.ReadInt32();
                Shield Shield;
                if (string.IsNullOrEmpty(Path))
                {
                    Shield = new Shield { Name = Name, Description = Description, Bulk = Bulk, RaisedBonus = RaisedBonus, Hardness = Hardness };
                }
                else
                {
                    // A shield of the content is what its file says now.
                    Shield = new Shield(Path, Content);
                }

                Combat.HeldShield = Shield;
            }
        }

        private static void WriteItemLight(BinaryWriter BW, ItemLight SavedLight)
        {
            BW.Write(SavedLight.BrightRadiusFeet);
            BW.Write(SavedLight.DimRadiusFeet);
            BW.Write(SavedLight.IsCone);
            BW.Write(SavedLight.BurnHours);
            BW.Write(SavedLight.FuelItemPath);
            BW.Write(SavedLight.ConsumedWhenBurntOut);
            BW.Write(SavedLight.Rank);
        }

        private static ItemLight ReadItemLight(BinaryReader BR)
        {
            return new ItemLight(BR.ReadInt32(), BR.ReadInt32(), BR.ReadBoolean(), BR.ReadSingle(), BR.ReadString(), BR.ReadBoolean(), BR.ReadInt32());
        }

        internal static void WriteWeapon(BinaryWriter BW, Weapon Weapon)
        {
            BW.Write(Weapon.RelativePath);
            BW.Write(Weapon.ConfiguredDamageType);
            if (!string.IsNullOrEmpty(Weapon.RelativePath))
            {
                BW.Write(Weapon.ShapePath);
                return;
            }

            BW.Write(Weapon.Name);
            BW.Write(GetText(Weapon.Description));
            BW.Write(GetText(Weapon.Damage));
            BW.Write(Weapon.DamageType);
            BW.Write(GetText(Weapon.Bulk));
            BW.Write(Weapon.HandType.ToString());
            BW.Write(Weapon.WeaponType.ToString());
            BW.Write(Weapon.WeaponCategory.ToString());
            BW.Write(Weapon.WeaponGroup.ToString());
            BW.Write(GetText(Weapon.GroupName));
            BW.Write(Weapon.NearRange);
            BW.Write(Weapon.FarRange);
            BW.Write(Weapon.Reload);
            BW.Write(Weapon.Material);
            WritePaths(BW, Weapon.ListTraitsRelativePath);
            WritePaths(BW, Weapon.ArrayCapabilityPath);
        }

        internal static Weapon ReadWeapon(BinaryReader BR, ContentManager Content)
        {
            string Path = BR.ReadString();
            string ConfiguredDamageType = BR.ReadString();
            if (!string.IsNullOrEmpty(Path))
            {
                string ShapePath = BR.ReadString();
                return new Weapon(Path, ShapePath, Content) { ConfiguredDamageType = ConfiguredDamageType };
            }
            Weapon Weapon = new Weapon
            {
                ConfiguredDamageType = ConfiguredDamageType,
                Name = BR.ReadString(),
                Description = BR.ReadString(),
                Damage = BR.ReadString(),
                DamageType = BR.ReadString(),
                Bulk = BR.ReadString(),
            };
            Enum.TryParse(BR.ReadString(), out Weapon.HandType);
            Enum.TryParse(BR.ReadString(), out Weapon.WeaponType);
            Enum.TryParse(BR.ReadString(), out Weapon.WeaponCategory);
            Enum.TryParse(BR.ReadString(), out Weapon.WeaponGroup);
            Weapon.GroupName = BR.ReadString();
            Weapon.NearRange = BR.ReadSingle();
            Weapon.FarRange = BR.ReadSingle();
            Weapon.Reload = BR.ReadByte();
            Weapon.Material = BR.ReadString();
            Weapon.ListTraitsRelativePath.AddRange(ReadPaths(BR));
            Weapon.ArrayCapabilityPath = ReadPaths(BR);
            Weapon.ArrayCapability = new CharacterCapability[Weapon.ArrayCapabilityPath.Length];
            for (int C = 0; C < Weapon.ArrayCapabilityPath.Length; C++)
            {
                Weapon.ArrayCapability[C] = new CharacterCapability(Weapon.ArrayCapabilityPath[C], Content);
            }
            return Weapon;
        }

        private static void WriteCombat(BinaryWriter BW, PlayerCharacter Character)
        {
            CharacterCombat Combat = Character.Combat;
            BW.Write(GetText(Combat.CombatFactionId));
            BW.Write(Combat.Side.ToString());
            BW.Write(GetText(Combat.CreatureTrait));
            BW.Write(Combat.StartingCombatLoadout != null);
            foreach (int SlotCount in Combat.Slots)
            {
                BW.Write(SlotCount);
            }

            BW.Write(Combat.DicReservedSlotsBySpellListName.Count);
            foreach (KeyValuePair<string, int[]> ReservedSlots in Combat.DicReservedSlotsBySpellListName)
            {
                BW.Write(ReservedSlots.Key);
                foreach (int SlotCount in ReservedSlots.Value)
                {
                    BW.Write(SlotCount);
                }
            }

            BW.Write(Character.CurrentHP);
            // Those a spell gave come back with the spell.
            int SavedTemporaryHitPoints = 0;
            if (!Combat.TemporaryHitPointsExpireAtTurnStart && !Character.ActiveSpells.HoldsTemporaryHitPoints())
            {
                SavedTemporaryHitPoints = Combat.TempHP;
            }
            BW.Write(SavedTemporaryHitPoints);
            BW.Write(Combat.Focus.Points);
            BW.Write(Combat.Focus.SpentOutsideAmps);
            BW.Write(Character.Mana);
            BW.Write(Combat.Wounded);
            BW.Write(Combat.KnockedOut);
            BW.Write(Combat.Dead);
        }

        // The conditions the character keeps between sessions. One held by a creature or timed by its turns, one that ends with a spell, and one that lasts with persistent
        // damage aren't saved: the creature, the spell and the persistent damage don't outlast an encounter. An affliction gives the conditions of its stage again.
        private static void WriteConditions(BinaryWriter BW, PlayerCharacter Character)
        {
            List<ActiveCondition> ListSavedCondition = new List<ActiveCondition>();
            foreach (ActiveCondition HeldCondition in Character.Combat.Conditions)
            {
                if (HeldCondition.Clock != "Source" && !BattleCondition.IsTimedBySource(HeldCondition.Clock) && HeldCondition.SourceSpell == null
                    && HeldCondition.SourceAffliction == null && HeldCondition.PersistentDamage == null)
                {
                    ListSavedCondition.Add(HeldCondition);
                }
            }

            BW.Write(ListSavedCondition.Count);
            foreach (ActiveCondition SavedCondition in ListSavedCondition)
            {
                SavedCondition.Write(BW);
            }
        }

        private static void ReadConditions(BinaryReader BR, PlayerCharacter Character)
        {
            int ConditionCount = BR.ReadInt32();
            for (int C = 0; C < ConditionCount; C++)
            {
                Character.Combat.Conditions.Add(ActiveCondition.Read(BR));
            }

            Character.Combat.RefreshSpeed();
        }

        private static void ReadCombat(BinaryReader BR, PlayerCharacter Character)
        {
            CharacterCombat Combat = Character.Combat;
            Combat.CombatFactionId = BR.ReadString();
            Enum.TryParse(BR.ReadString(), out Combat.Side);
            Combat.CreatureTrait = BR.ReadString();
            if (BR.ReadBoolean())
            {
                Combat.StartingCombatLoadout = new CharacterCombatLoadout();
            }

            Combat.StartingStateApplied = true;
            for (int S = 0; S < Combat.Slots.Length; S++)
            {
                Combat.Slots[S] = BR.ReadInt32();
            }

            Combat.DicReservedSlotsBySpellListName.Clear();
            int ReservedSpellListCount = BR.ReadInt32();
            for (int L = 0; L < ReservedSpellListCount; L++)
            {
                string SpellListName = BR.ReadString();
                int[] ArrayReservedSlot = new int[Combat.Slots.Length];
                for (int S = 0; S < ArrayReservedSlot.Length; S++)
                {
                    ArrayReservedSlot[S] = BR.ReadInt32();
                }

                Combat.DicReservedSlotsBySpellListName.Add(SpellListName, ArrayReservedSlot);
            }

            Character.Init();
            if (Combat.HeldShield != null)
            {
                Combat.EquipShield(Combat.HeldShield);
            }
            WeaponGrip.TakeStartingGrip(Character);
            Character.CurrentHP = Math.Clamp(BR.ReadInt32(), 0, Character.MaxHP);
            Combat.SetTemporaryHitPoints(BR.ReadInt32(), false);
            int FocusPoints = BR.ReadInt32();
            bool FocusSpentOutsideAmps = BR.ReadBoolean();
            Combat.Focus.RestorePoints(FocusPoints, FocusSpentOutsideAmps);
            Character.Mana = BR.ReadInt32();
            Combat.Wounded = BR.ReadInt32();
            Combat.KnockedOut = BR.ReadBoolean();
            Combat.Dead = BR.ReadBoolean();
        }
    }
}
