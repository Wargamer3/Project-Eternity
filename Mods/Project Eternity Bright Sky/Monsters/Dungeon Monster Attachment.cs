namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A model one monster carries in the dungeon (chara[monster][1 to 3]): its file, the shared model it draws with, and where it stands in
    /// its own motions. It is drawn where the monster stands, as its root hangs from the monster's.
    /// </summary>
    public class DungeonMonsterAttachment
    {
        public readonly MonsterAttachment Definition;
        public readonly CharacterModel Model;
        public readonly MonsterMotionPlayer MotionPlayer;

        public DungeonMonsterAttachment(MonsterAttachment Definition, CharacterModel Model)
        {
            this.Definition = Definition;
            this.Model = Model;
            MotionPlayer = new MonsterMotionPlayer(Definition.ListMotion);
        }
    }
}
