namespace ProjectEternity.GameScreens.BattleMapScreen
{
    /// <summary>
    /// Where a game keeps the skills its time periods can use.
    /// </summary>
    public class PassiveSkillSource
    {
        public const string NoSkill = "None";

        public static readonly PassiveSkillSource CharacterSkills = new PassiveSkillSource("Character/Skills", "Content/Characters/Skills/", ".pecs");

        // Root of these skills in the item lists of the editors.
        public readonly string EditorRootPath;
        private readonly string Folder;
        private readonly string FileExtension;

        public PassiveSkillSource(string EditorRootPath, string Folder, string FileExtension)
        {
            this.EditorRootPath = EditorRootPath;
            this.Folder = Folder;
            this.FileExtension = FileExtension;
        }

        public string GetFilePath(string SkillPath)
        {
            return Folder + SkillPath + FileExtension;
        }

        public string GetSkillPath(string FilePath)
        {
            return FilePath.Substring(Folder.Length, FilePath.Length - Folder.Length - FileExtension.Length);
        }
    }
}
