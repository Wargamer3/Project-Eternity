namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// One of the two characters Dark Cloud 2's dungeons play (SetupMainUnit): Max (USER_CHARA_MAX) and Monica (USER_CHARA_MONICA). Their
    /// dungeon base pack follows the model number of their melee weapon (GetMainCharaModelName: c01_base2 to 5 for Max, c02_base0 to 3 for
    /// Monica), dressed with their starting equipment (GetCharaDefaultWeapon, English row), their weapons are two COM types of the item
    /// table, hung from two frames of the body, and their bank of sounds is GetCharacterSnd's.
    /// </summary>
    public class DarkCloud2PartyMember
    {
        public readonly string Name;
        public readonly int Number;

        /// <summary>
        /// The base pack is BasePackStart followed by the starting weapon's model number plus BasePackOffset, at most 3 past it.
        /// </summary>
        public readonly string BasePackStart;
        public readonly int BasePackOffset;
        public readonly string ClothesPackName;
        public readonly string FeetPackName;
        public readonly string HeadPackName;
        public readonly string ActionScriptPath;
        public readonly string SoundBankPath;

        /// <summary>
        /// CUserDataManager::Initialize: lifetbl and chara_data's defence.
        /// </summary>
        public readonly int StartingLife;
        public readonly int Defence;

        public readonly int MainWeaponItem;
        public readonly int SubWeaponItem;
        public readonly int MainWeaponType;
        public readonly int SubWeaponType;
        public readonly string MainWeaponModelStart;
        public readonly string SubWeaponModelStart;
        public readonly string MainWeaponFrame;
        public readonly string SubWeaponFrame;

        /// <summary>
        /// The motions standing for Bright Sky's attack and aim motions.
        /// </summary>
        public readonly string AttackMotionName;
        public readonly string AimMotionName;

        /// <summary>
        /// The effects and hits the executable starts for the character by name, rather than its script.
        /// </summary>
        public readonly string[] ArrayEngineEffectName;
        public readonly string[] ArrayEngineHitName;

        public DarkCloud2PartyMember(string Name, int Number, string BasePackStart, int BasePackOffset, string ClothesPackName, string FeetPackName,
            string HeadPackName, string ActionScriptPath, string SoundBankPath, int StartingLife, int Defence, int MainWeaponItem, int SubWeaponItem,
            int MainWeaponType, int SubWeaponType, string MainWeaponModelStart, string SubWeaponModelStart, string MainWeaponFrame, string SubWeaponFrame,
            string AttackMotionName, string AimMotionName, string[] ArrayEngineEffectName, string[] ArrayEngineHitName)
        {
            this.Name = Name;
            this.Number = Number;
            this.BasePackStart = BasePackStart;
            this.BasePackOffset = BasePackOffset;
            this.ClothesPackName = ClothesPackName;
            this.FeetPackName = FeetPackName;
            this.HeadPackName = HeadPackName;
            this.ActionScriptPath = ActionScriptPath;
            this.SoundBankPath = SoundBankPath;
            this.StartingLife = StartingLife;
            this.Defence = Defence;
            this.MainWeaponItem = MainWeaponItem;
            this.SubWeaponItem = SubWeaponItem;
            this.MainWeaponType = MainWeaponType;
            this.SubWeaponType = SubWeaponType;
            this.MainWeaponModelStart = MainWeaponModelStart;
            this.SubWeaponModelStart = SubWeaponModelStart;
            this.MainWeaponFrame = MainWeaponFrame;
            this.SubWeaponFrame = SubWeaponFrame;
            this.AttackMotionName = AttackMotionName;
            this.AimMotionName = AimMotionName;
            this.ArrayEngineEffectName = ArrayEngineEffectName;
            this.ArrayEngineHitName = ArrayEngineHitName;
        }

        /// <summary>
        /// GetMainCharaModelName: the dungeon base pack for a melee weapon's model number.
        /// </summary>
        public string GetBasePackPath(int ModelNumber)
        {
            if (ModelNumber < 0)
            {
                ModelNumber = 0;
            }

            if (ModelNumber > 3)
            {
                ModelNumber = 3;
            }

            return BasePackStart + (ModelNumber + BasePackOffset) + ".chr";
        }
    }
}
