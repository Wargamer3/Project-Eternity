namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a script's EXT instruction calls: a monster's functions (runscript_opcodes) or a dungeon event's (the event table of
    /// editloop3 and btsysscript). Arguments start at FirstArgument on the machine's stack; results go back through the arguments that
    /// refer to the script's variables.
    /// </summary>
    public interface IScriptFunctionHost
    {
        void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context);
    }
}
