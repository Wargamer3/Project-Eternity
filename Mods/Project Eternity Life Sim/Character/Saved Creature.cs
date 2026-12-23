using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature as the save of a character names it: that character, another one with a save, or a companion of one of them. The people of a town have no save.
    public sealed class SavedCreature
    {
        // Empty for the character whose save names the creature.
        private readonly Guid CharacterSaveId;
        // Empty for the character itself rather than one of its companions.
        private readonly string CompanionName;

        // Creature: one the save can name (HasSave).
        public SavedCreature(PlayerCharacter Creature, PlayerCharacter SaveOwner, DungeonParty Party)
        {
            PlayerCharacter SavedCharacter = GetSavedCharacter(Creature, SaveOwner, Party);
            if (SavedCharacter != SaveOwner)
            {
                CharacterSaveId = SavedCharacter.CharacterSaveId;
            }

            CompanionName = SavedCharacter.Companions.GetCompanionName(Creature);
        }

        public SavedCreature(BinaryReader BR)
        {
            CharacterSaveId = new Guid(BR.ReadBytes(16));
            CompanionName = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(CharacterSaveId.ToByteArray());
            BW.Write(CompanionName);
        }

        public static bool HasSave(PlayerCharacter Creature, PlayerCharacter SaveOwner, DungeonParty Party)
        {
            PlayerCharacter SavedCharacter = GetSavedCharacter(Creature, SaveOwner, Party);
            return SavedCharacter != null && (SavedCharacter == SaveOwner || SavedCharacter.CharacterSaveId != Guid.Empty);
        }

        // The character whose save the creature is in: itself, or the one it is a companion of. Null for a creature outside the party.
        private static PlayerCharacter GetSavedCharacter(PlayerCharacter Creature, PlayerCharacter SaveOwner, DungeonParty Party)
        {
            if (Creature == SaveOwner || SaveOwner.Companions.HasCreature(Creature))
            {
                return SaveOwner;
            }

            foreach (PartyMember ActiveMember in Party.Roster)
            {
                if (ActiveMember.Body != null && (ActiveMember.Body == Creature || ActiveMember.Body.Companions.HasCreature(Creature)))
                {
                    return ActiveMember.Body;
                }
            }

            return null;
        }

        // The creature, once it is in the world. Null until then.
        public PlayerCharacter GetCreature(PlayerCharacter SaveOwner, DungeonParty Party)
        {
            PlayerCharacter SavedCharacter = SaveOwner;
            if (CharacterSaveId != Guid.Empty)
            {
                SavedCharacter = Party.GetSavedCharacter(CharacterSaveId);
            }

            if (SavedCharacter == null || CompanionName.Length == 0)
            {
                return SavedCharacter;
            }

            CharacterCompanion NamedCompanion = SavedCharacter.Companions.GetCompanion(CompanionName);
            if (NamedCompanion == null)
            {
                return null;
            }

            return NamedCompanion.Creature;
        }
    }
}
