using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the powers of a Dark Cloud weapon work on: who holds it, the monster it hurts and the others, and what the moment is about, which an effect
    /// reads and changes.
    /// </summary>
    public class WeaponPowerContext
    {
        public readonly Random PowerRandom;
        public DungeonPlayer User;
        public List<DungeonPlayer> ListAlly;
        public DungeonMonster Target;
        public List<DungeonMonster> ListMonster;

        /// <summary>
        /// The damage of the hit: before the monster's defense when the weapon strikes, what the monster took once it is hurt. It counts as the hit HitId.
        /// </summary>
        public float Damage;
        public int HitId;

        /// <summary>
        /// The attachment just found, and how many more of it to give.
        /// </summary>
        public Attachment FoundAttachment;
        public int CopyCount;

        /// <summary>
        /// The attachments to give, by their name.
        /// </summary>
        public readonly List<string> ListGivenAttachmentName;

        /// <summary>
        /// What the magic circle stepped on does.
        /// </summary>
        public DungeonTrapCircle.TrapCircleKinds CircleKind;

        /// <summary>
        /// The key a door asks for, and whether it opens without it.
        /// </summary>
        public string KeyName;
        public bool IsDoorOpened;

        /// <summary>
        /// What to tell the player, empty for nothing.
        /// </summary>
        public string Message;

        public WeaponPowerContext()
        {
            PowerRandom = new Random();
            User = null;
            ListAlly = new List<DungeonPlayer>();
            Target = null;
            ListMonster = new List<DungeonMonster>();
            Damage = 0f;
            HitId = 0;
            FoundAttachment = null;
            CopyCount = 0;
            ListGivenAttachmentName = new List<string>();
            CircleKind = DungeonTrapCircle.TrapCircleKinds.Stamina;
            KeyName = string.Empty;
            IsDoorOpened = false;
            Message = string.Empty;
        }
    }
}
