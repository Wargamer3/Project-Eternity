using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// What a hit does not do to a monster of Dark Cloud 2 (MONSTER_TBL_FLAG), as Monster.ReactionFlags holds it.
    /// </summary>
    [Flags]
    public enum DarkCloud2Reactions { None = 0, NeverFlinches = 1, NeverKnockedBack = 4 }
}
