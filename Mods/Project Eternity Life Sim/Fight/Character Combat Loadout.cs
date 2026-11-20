using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterCombatLoadout
    {
        static readonly JsonSerializerOptions Options;

        public string WeaponPath { get; set; } = "";
        public int Level { get; set; }
        public PlayerCharacter.CharacterStats CastingStat { get; set; } = PlayerCharacter.CharacterStats.WIS;
        public Proficiency.ProficiencyRanks SpellRank { get; set; }
        public int[] SpellSlots { get; set; }

        static CharacterCombatLoadout()
        {
            Options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() },
            };
        }


        public CharacterCombatLoadout()
        {
            SpellSlots = new int[11];
        }


        public static CharacterCombatLoadout Load(string CharacterFilePath)
        {
            string FilePath = Path.ChangeExtension(CharacterFilePath, ".pcl");
            if (!File.Exists(FilePath))
            {
                return null;
            }

            CharacterCombatLoadout Loadout = JsonSerializer.Deserialize<CharacterCombatLoadout>(File.ReadAllText(FilePath), Options);
            if (Loadout == null)
            {
                throw new InvalidDataException("Character combat loadout cannot be null: " + FilePath);
            }
            Loadout.Validate();
            return Loadout;
        }

        public void Save(string CharacterFilePath)
        {
            Validate();
            File.WriteAllText(Path.ChangeExtension(CharacterFilePath, ".pcl"), JsonSerializer.Serialize(this, Options));
        }

        public void Validate()
        {
            if (WeaponPath == null || WeaponPath != WeaponPath.Trim() || Path.IsPathRooted(WeaponPath) || WeaponPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw new InvalidDataException("Starting weapon must be an empty or relative weapon path without an extension.");
            }
            foreach (string ActiveSegment in WeaponPath.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ActiveSegment == "." || ActiveSegment == ".." || ActiveSegment.Contains(":"))
                {
                    throw new InvalidDataException("Starting weapon paths cannot traverse directories.");
                }
            }
            if (!Enum.IsDefined(typeof(PlayerCharacter.CharacterStats), CastingStat) || CastingStat == PlayerCharacter.CharacterStats.Free
                || !Enum.IsDefined(typeof(Proficiency.ProficiencyRanks), SpellRank))
            {
                throw new InvalidDataException("Combat loadout has an invalid casting stat or spell proficiency rank.");
            }
            if (SpellSlots == null || SpellSlots.Length != 11 || SpellSlots[0] != 0)
            {
                throw new InvalidDataException("Spell slots must contain eleven counts, with unused rank zero set to zero.");
            }
            foreach (int ActiveCount in SpellSlots)
            {
                if (ActiveCount < 0)
                {
                    throw new InvalidDataException("Starting spell slot counts cannot be negative.");
                }
            }
        }

        public void Apply(PlayerCharacter Character)
        {
            Validate();
            if (!string.IsNullOrEmpty(WeaponPath))
            {
                Character.Combat.Equip(new Weapon(WeaponPath, null));
            }
            Array.Copy(SpellSlots, Character.Combat.Slots, SpellSlots.Length);
            RefreshCasting(Character);
        }

        public void RefreshCasting(PlayerCharacter Character)
        {
            switch (CastingStat)
            {
                case PlayerCharacter.CharacterStats.STR: Character.Combat.CastingAbility = Character.STR; break;

                case PlayerCharacter.CharacterStats.DEX: Character.Combat.CastingAbility = Character.DEX; break;

                case PlayerCharacter.CharacterStats.CON: Character.Combat.CastingAbility = Character.CON; break;

                case PlayerCharacter.CharacterStats.INT: Character.Combat.CastingAbility = Character.INT; break;

                case PlayerCharacter.CharacterStats.WIS: Character.Combat.CastingAbility = Character.WIS; break;

                case PlayerCharacter.CharacterStats.CHA: Character.Combat.CastingAbility = Character.CHA; break;

                default: throw new InvalidDataException("Invalid spellcasting stat.");
            }
            Character.Combat.SpellProficiency = PracticeMath.RankBonus(SpellRank);
        }
    }
}
