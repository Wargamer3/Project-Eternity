namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A monster ready to come out (CMonsterMan's refer): its table, its script and its model, read before a script asks for it (_CREATE_MONSTER).
    /// </summary>
    public class ActionMonsterBase
    {
        public readonly Monster Definition;
        public readonly MonsterScript Script;
        public readonly CharacterModel Model;

        public ActionMonsterBase(Monster Definition, MonsterScript Script, CharacterModel Model)
        {
            this.Definition = Definition;
            this.Script = Script;
            this.Model = Model;
        }
    }
}
