using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the story keeps from an event to the next, wherever each player is.
    /// </summary>
    public class StoryEventRecord
    {
        /// <summary>
        /// How far the story went (game_progress), which gives the save's chapter.
        /// </summary>
        public int GameProgress;

        /// <summary>
        /// _SET_BIT_CTRL(1, on): the party cannot change its character.
        /// </summary>
        public bool IsPartyLocked;
        public readonly Dictionary<int, int> DicFlagByNumber;

        /// <summary>
        /// The save's short flags (_SET_CNT): how far the longer parts of the story went, such as the swamp's.
        /// </summary>
        public readonly Dictionary<int, int> DicCounterByNumber;

        /// <summary>
        /// The townspeople who joined the party and what they asked for.
        /// </summary>
        public readonly TownspeopleRecord Recruits;
        public readonly List<int> ListPartyMember;

        public StoryEventRecord(int GameProgress)
        {
            this.GameProgress = GameProgress;
            IsPartyLocked = false;
            DicFlagByNumber = new Dictionary<int, int>();
            DicCounterByNumber = new Dictionary<int, int>();
            Recruits = new TownspeopleRecord();
            ListPartyMember = new List<int>();
            ListPartyMember.Add(ActionCharacter.CharacterMax);
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(GameProgress);
            BW.Write(IsPartyLocked);
            BrightSky2SaveData.WriteNumbers(BW, ListPartyMember);
            BrightSky2SaveData.WriteValues(BW, DicFlagByNumber);
            BrightSky2SaveData.WriteValues(BW, DicCounterByNumber);
            Recruits.Save(BW);
        }

        public void Load(BinaryReader BR)
        {
            GameProgress = BR.ReadInt32();
            IsPartyLocked = BR.ReadBoolean();
            BrightSky2SaveData.ReadNumbers(BR, ListPartyMember);
            BrightSky2SaveData.ReadValues(BR, DicFlagByNumber);
            BrightSky2SaveData.ReadValues(BR, DicCounterByNumber);
            Recruits.Load(BR);
        }
    }
}
