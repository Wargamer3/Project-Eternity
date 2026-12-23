namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character's name in a description is written as its file's name between braces ({Toan}); the menus show the name the player gave it, as the
    /// game does for its codes 0xFAFA to 0xFAFF.
    /// </summary>
    public static class CharacterNameTag
    {
        public static string GetTag(string CharacterName)
        {
            return "{" + CharacterName + "}";
        }

        public static string WriteNames(string Text, DungeonPartyMember[] ArrayMember)
        {
            if (ArrayMember == null || Text.IndexOf('{') < 0)
            {
                return Text;
            }

            string WrittenText = Text;
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                WrittenText = WrittenText.Replace(GetTag(ActiveMember.Character.Name), ActiveMember.Name);
            }

            return WrittenText;
        }

        /// <summary>
        /// The names the messages' codes 0xFAFA to 0xFAFF write, by character number; empty for a character out of the party.
        /// </summary>
        public static string[] GetNames(DungeonPartyMember[] ArrayMember)
        {
            string[] ArrayName = new string[DungeonEventScript.CharacterCount];
            for (int C = 0; C < ArrayName.Length; ++C)
            {
                ArrayName[C] = string.Empty;
            }

            if (ArrayMember == null)
            {
                return ArrayName;
            }

            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                int Number = ActiveMember.Character.Number;
                if (Number >= 0 && Number < ArrayName.Length)
                {
                    ArrayName[Number] = ActiveMember.Name;
                }
            }

            return ArrayName;
        }
    }
}
