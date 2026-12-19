namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A villager of a town's mapinfo.cfg (PEOPLE2 and the TALK_EVENT after it, VILLAGER_INFO): its character file in chara/, whether it walks
    /// about the town (initial_motion 1) or stands at its house's stand point (0), how fast it walks, and the program that runs every tick the
    /// player is close enough to talk with it (talk_event_no, from 1, with a level above 0), as Muska Racka's Jibubu runs program 11. The
    /// villager's house and element are the town's own (GeoramaVillagerHome), as EditCharaData overwrites the cfg's.
    /// </summary>
    public class GeoramaVillagerInfo
    {
        public const int NoTalkEvent = -1;

        /// <summary>
        /// The character file's name without ".chr", such as p46a.
        /// </summary>
        public readonly string CharacterName;

        /// <summary>
        /// PEOPLE2's third number, "in the house only" (weapon_no): read, never used by the game.
        /// </summary>
        public readonly int InteriorOnly;

        /// <summary>
        /// Walks the town (1) or stands at its house (0).
        /// </summary>
        public readonly bool Walks;

        /// <summary>
        /// How far it walks a tick.
        /// </summary>
        public readonly float MoveSpeed;

        public int TalkEvent;
        public int TalkLevel;

        /// <summary>
        /// TALK_DIR (talk_direction): it can be talked to from any side even standing, as Norune's Renee.
        /// </summary>
        public bool IsTalkFromAnySide;

        /// <summary>
        /// TALK_ROT (talk_rotation): inside a house it keeps its own facing while talked to, as Matataki's Kusukusu and Shirohige.
        /// </summary>
        public bool IsTalkTurnKept;

        public GeoramaVillagerInfo(string CharacterName, int InteriorOnly, bool Walks, float MoveSpeed)
        {
            this.CharacterName = CharacterName;
            this.InteriorOnly = InteriorOnly;
            this.Walks = Walks;
            this.MoveSpeed = MoveSpeed;
            TalkEvent = NoTalkEvent;
            TalkLevel = 0;
            IsTalkFromAnySide = false;
            IsTalkTurnKept = false;
        }

        /// <summary>
        /// The same villager drawn as another character (EditCharaData's name over the cfg's, as Norune's cat c04cat).
        /// </summary>
        public GeoramaVillagerInfo WithCharacter(string NewCharacterName)
        {
            GeoramaVillagerInfo Copy = new GeoramaVillagerInfo(NewCharacterName, InteriorOnly, Walks, MoveSpeed);
            Copy.TalkEvent = TalkEvent;
            Copy.TalkLevel = TalkLevel;
            Copy.IsTalkFromAnySide = IsTalkFromAnySide;
            Copy.IsTalkTurnKept = IsTalkTurnKept;
            return Copy;
        }

        /// <summary>
        /// Its character pack as the scripts' cfgs name it (chara/p46a.chr).
        /// </summary>
        public string CharacterFile
        {
            get
            {
                return CharacterName + ".chr";
            }
        }

        /// <summary>
        /// The talk event runs on its own while the player is near (talk_event_no above 0 and a level).
        /// </summary>
        public bool HasTalkEvent
        {
            get
            {
                return TalkEvent > 0 && TalkLevel != 0;
            }
        }
    }
}
