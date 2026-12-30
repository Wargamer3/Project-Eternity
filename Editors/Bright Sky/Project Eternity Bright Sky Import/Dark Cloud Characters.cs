using System.Text;
using System.Globalization;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The six characters of Dark Cloud as Bright Sky characters. The game keeps their numbers in its code, not in tables the import reads:
    /// they come from the Chronicle decompilation (dngstatusdata.cpp for the stats, dun/gameloop.cpp for the body, the gauge, the shots and
    /// the effect table MyEffectEntry_Tbl, charakey.cpp for the swings). The import adds the motions of the models and of the shots, which it
    /// reads from the game's files. Characters are in the game's order: Toan, Xiao, Goro, Ruby, Ungaga, Osmond.
    /// </summary>
    public static class DarkCloudCharacters
    {
        public const int CharacterCount = 6;
        public const string CharacterFolder = "dun/mainchara/";
        public const string ShotFolder = "dun/mainchara/wep_eff/";

        /// <summary>
        /// The figures of the item page, one pack a character.
        /// </summary>
        public const string MenuFigureFolder = "commenu/dungeon";
        public const string ModelConfigName = "base.cfg";

        /// <summary>
        /// The pack member of a character's arm in the eye camera (CharaHand.LoadPackData).
        /// </summary>
        public const string HandConfigName = "hand_up.cfg";

        private const int Toan = 0;
        private const int Xiao = 1;
        private const int Goro = 2;
        private const int Ruby = 3;
        private const int Ungaga = 4;
        private const int Osmond = 5;
        private const float StartingWater = 30f;
        private const string WeaponHitFrame = "dcol0";
        private const string SecondWeaponHitFrame = "dcol1";
        private const string HandFrame = "weapon";
        private const string ItemFrame = "item";
        private const string SlingshotFrame = "eff30";
        private const string CharacterPosition = "";
        private const int NoEffectMode = -1;
        private const int ShotDamage = 8;
        private const int ShotHitWait = 45;
        private const int FirstShotEffect = 0;
        private const int ItemMachineGun = 364;
        private const int ItemJackal = 365;
        private const int ItemBlessingGun = 368;
        private const int ItemSkunk = 369;
        private const int ItemGCrusher = 370;
        private const int ItemHexaBlaster = 371;
        private const int ItemStarBreaker = 372;
        private const int ItemSupernova = 373;
        private const int ItemSnail = 374;
        private const int ItemSwallow = 375;
        private const string FaceSheetName = "charaface";
        private const int FaceCell = 0x6A;
        private const int FacesPerColumn = 3;
        private const int StoneCellFromWeaponIcon = 257 - 300;
        private const int GunAttackNumber = 6;
        private const int SmashAttackNumber = 1;
        private const int SpiritAttackNumber = 2;

        /// <summary>
        /// SndSeSeqPlayStop lengths and voices: most kept sounds go on 5 ticks after their last request; Ungaga's spirit sound 30, on voice 1;
        /// Osmond's flight hum takes ten voices in turn.
        /// </summary>
        private const int KeptSoundTicks = 5;
        private const int SpiritSoundTicks = 30;
        private const int SpiritSoundVoice = 1;
        private const int FlightSoundVoiceCount = 10;
        private const int OsmondCollisionMode = 8;
        private const string OsmondTailFrame = "tukene1";
        private const float OsmondTailSpinStep = 0.3569991f;
        private const string XiaoLookFrame = "jnt2_1";
        private const string XiaoHandWeaponFrame = "pati1";
        private const float HandDrop = 3f;
        public const string ModelTag = "MODEL";
        public const string ShadowModelTag = "SHADOW_MODEL";
        private const float ShadowDrop = 12.8f;

        /// <summary>
        /// movechara's run dust: the walk (motion 2) needs a move of 0.4 for its steps; keys 303 to 318 of any motion raise dust for everyone,
        /// even frozen.
        /// </summary>
        private const int WalkMotion = 2;
        private const float WalkDustMinimumMove = 0.4f;
        private const float FallDustStart = 303f;
        private const float FallDustEnd = 318f;
        private const float TwinShotJitter = 2f;
        private const int StoneLifeTicks = 120;
        private const float StoneHitRadius = 3f;
        private const int StoneHitTicks = 1;
        private const float EyeStoneSpeed = 3.5f;
        private const float EyeStoneKey = 21f;
        private const int BulletLifeTicks = 240;
        private const float BulletHitRadius = 4f;
        private const int BulletHitTicks = 2;

        /// <summary>
        /// OzumondShotEffect (CHIT_MACHINGUN_EFFECT): a bullet meeting the map leaves a spark of 17 ticks, set3DCellModel(pos, "basefx00", 5,
        /// cell x 16, 0x70, 16, 16, 0x80) with cell = 2 - timer / 6.
        /// </summary>
        private const int BulletSparkTicks = 17;
        private const int BulletSparkCellTicks = 6;
        private const int BulletSparkV = 0x70;
        private const int BulletSparkTexels = 0x10;
        private const float BulletSparkSize = 5f;
        private const float EyeGunLift = 10f;
        private const int EventFootSound = 0;
        private const int FootLineStart = 4;
        private const int EventLineStart = 5;

        private static readonly string[] ArrayName;
        private static readonly string[] ArrayModelName;
        private static readonly float[] ArrayAttackEndKeys;
        private static readonly float[,] ArrayBoxWeaponPose;
        private static readonly float[,] ArrayMenuWeaponPlace;
        private static readonly string[] ArrayMenuFigureName;
        private static readonly float[,] ArrayMenuFigurePlace;
        public static readonly string[] ArrayMenuShadowName;
        private static readonly int[] ArrayStartingHP;
        private static readonly int[] ArrayMaximumHPLimit;
        private static readonly string[] ArrayFavouriteFood;
        private static readonly int[] ArrayStartingDefense;
        private static readonly float[] ArrayHeight;
        private static readonly float[] ArrayLockOnReach;
        private static readonly float[] ArrayThrowReleaseKey;
        private static readonly float[] ArrayDrinkGulpKey;
        private static readonly float[] ArrayGaugeRate;

        /// <summary>
        /// The run dust's step ranges, first and last key of each: of any motion, and of the walk.
        /// </summary>
        private static readonly float[] ArrayRunDustKeys;
        private static readonly float[] ArrayWalkDustKeys;

        static DarkCloudCharacters()
        {
            ArrayName = new string[] { "Toan", "Xiao", "Goro", "Ruby", "Ungaga", "Osmond" };
            ArrayModelName = new string[] { "c01d", "c04b", "c06b", "c05a", "c10b", "c18a" };

            // How many keys before the end of their motions Xiao's slingshot turns and frees her, and Ruby's cast frees her.
            ArrayAttackEndKeys = new float[] { 1f, 2f, 1f, 1f, 1f, 1f };

            // How each one's weapons rise from a box: turns about X, Y and Z in degrees, shift along X and size (Xiao's slingshots, Ruby's
            // rings and Osmond's guns lie otherwise in their models).
            ArrayBoxWeaponPose = new float[,]
            {
                { 90f, 0f, 90f, 0f, 1f },
                { -90f, -90f, 0f, 3.5f, 1f },
                { 90f, 0f, 90f, 0f, 1f },
                { 0f, 90f, 0f, 3.5f, 2f },
                { 90f, 0f, 90f, 0f, 1f },
                { -90f, 180f, 0f, 2.5f, 1f },
            };

            // MenuWepPolyOffset's place and size of each character's weapons on the weapon page, and BtlWeaponDraw's
            // outline behind the weapon the character holds.
            ArrayMenuWeaponPlace = new float[,]
            {
                { 0f, 0f, 1f },
                { -0.3f, 0.5f, 1.4f },
                { 0f, 0f, 0.8f },
                { -1.4f, 2.1f, 4.2f },
                { -0.8f, 0.7f, 0.7f },
                { -0.4f, 0.5f, 1f },
            };
            // MenuCharaMDSBuild2's figures of the item page, c01model.pak to c06model.pak: their models, places and sizes.
            ArrayMenuFigureName = new string[] { "c01d", "c04b", "c06a", "c05a", "c10a", "c18a" };
            ArrayMenuFigurePlace = new float[,]
            {
                { -4.8f, -13f, 1f },
                { -5.2f, -12.8f, 1f },
                { -5f, -11.4f, 1f },
                { -5f, -15f, 1f },
                { -5f, -16f, 0.9f },
                { -5f, -15f, 0.9f },
            };
            ArrayMenuShadowName = new string[] { "kagetoan", "kagesyao", "kagegoro", "kageruby", "kageunga", "kageozu" };

            // start_hp and start_defense of CUserStatus's start, CharaHeight's chara_height and CharaRangeRate's range_rate.
            ArrayStartingHP = new int[] { 70, 60, 100, 90, 110, 100 };
            // The fruit's limits and the favourite foods of ItemUseFunc: item 136 is the first character's, 137 the second's and so on.
            ArrayMaximumHPLimit = new int[] { 170, 140, 170, 140, 180, 160 };
            ArrayFavouriteFood = new string[] { "Fluffy Doughnut", "Fish Candy", "Grass Cake", "Witch Parfait", "Scorpion Jerky", "Carrot Cookie" };
            ArrayStartingDefense = new int[] { 3, 1, 12, 23, 38, 46 };
            ArrayHeight = new float[] { 16f, 14f, 16f, 16f, 18f, 15f };
            ArrayLockOnReach = new float[] { 1.2f, 1.4f, 1.1f, 1.5f, 1.0f, 1.8f };

            // throw_frame of BattleActionThlow and drink_frame of BattleActionDrink. Ruby's, Ungaga's and Osmond's 474 lies past their
            // drinking motions, so the game never plays their gulp; it is kept as the game has it.
            ArrayThrowReleaseKey = new float[] { 548f, 452f, 267f, 347f, 188f, 321f };
            ArrayDrinkGulpKey = new float[] { 628f, 474f, 285f, 474f, 474f, 474f };

            // The gauge's refill: a quarter for Toan and Ungaga, half as much again for Xiao and Ruby. Osmond's depends on his gun.
            ArrayGaugeRate = new float[] { 0.25f, 1.5f, 1f, 1.5f, 0.25f, 1f };
            ArrayRunDustKeys = new float[] { 75f, 76f, 77f, 78f, 85f, 86f, 87f, 88f };
            ArrayWalkDustKeys = new float[] { 38f, 39f, 45f, 46f };
        }

        /// <summary>
        /// The file name of a character, which is also its name.
        /// </summary>
        public static string GetName(int CharacterIndex)
        {
            return ArrayName[CharacterIndex];
        }

        /// <summary>
        /// The pack of a character's model, in dun/mainchara.
        /// </summary>
        public static string GetModelName(int CharacterIndex)
        {
            return ArrayModelName[CharacterIndex];
        }

        /// <summary>
        /// A character with every number the game's code gives it. Its weapons, its description, the motions and steps of its model and the
        /// motions of its shots are left for the import to fill. Its number is its place in the game's order, which is also its voice set and
        /// the place of its face in charaface (three to a column).
        /// </summary>
        public static PlayerCharacter CreateCharacter(int CharacterIndex)
        {
            PlayerCharacter NewCharacter = new PlayerCharacter();
            NewCharacter.Name = ArrayName[CharacterIndex];
            NewCharacter.Number = CharacterIndex;
            NewCharacter.VoiceSet = CharacterIndex;
            NewCharacter.FaceSheetPath = FaceSheetName;
            NewCharacter.FaceX = (CharacterIndex / FacesPerColumn) * FaceCell;
            NewCharacter.FaceY = (CharacterIndex % FacesPerColumn) * FaceCell;
            NewCharacter.BoxWeaponTurnX = ArrayBoxWeaponPose[CharacterIndex, 0];
            NewCharacter.BoxWeaponTurnY = ArrayBoxWeaponPose[CharacterIndex, 1];
            NewCharacter.BoxWeaponTurnZ = ArrayBoxWeaponPose[CharacterIndex, 2];
            NewCharacter.BoxWeaponShift = ArrayBoxWeaponPose[CharacterIndex, 3];
            NewCharacter.BoxWeaponScale = ArrayBoxWeaponPose[CharacterIndex, 4];
            NewCharacter.MenuWeaponX = ArrayMenuWeaponPlace[CharacterIndex, 0];
            NewCharacter.MenuWeaponY = ArrayMenuWeaponPlace[CharacterIndex, 1];
            NewCharacter.MenuWeaponScale = ArrayMenuWeaponPlace[CharacterIndex, 2];
            NewCharacter.MenuFigurePath = MenuFigureFolder + "/c0" + (CharacterIndex + 1) + "model.pak__" + ArrayMenuFigureName[CharacterIndex] + ".mds";
            NewCharacter.MenuFigureX = ArrayMenuFigurePlace[CharacterIndex, 0];
            NewCharacter.MenuFigureY = ArrayMenuFigurePlace[CharacterIndex, 1];
            NewCharacter.MenuFigureScale = ArrayMenuFigurePlace[CharacterIndex, 2];
            NewCharacter.MenuShadowSheetPath = ArrayMenuShadowName[CharacterIndex];
            NewCharacter.AttackEndKeys = ArrayAttackEndKeys[CharacterIndex];
            NewCharacter.ModelPath = CharacterFolder + ArrayModelName[CharacterIndex];
            NewCharacter.MaximumHP = ArrayStartingHP[CharacterIndex];
            NewCharacter.MaximumHPLimit = ArrayMaximumHPLimit[CharacterIndex];
            NewCharacter.FavouriteFoodPath = ArrayFavouriteFood[CharacterIndex];
            NewCharacter.Defense = ArrayStartingDefense[CharacterIndex];
            NewCharacter.MaximumWater = StartingWater;
            NewCharacter.Height = ArrayHeight[CharacterIndex];
            NewCharacter.LockOnReach = ArrayLockOnReach[CharacterIndex];
            NewCharacter.ThrowReleaseKey = ArrayThrowReleaseKey[CharacterIndex];
            NewCharacter.DrinkGulpKey = ArrayDrinkGulpKey[CharacterIndex];
            NewCharacter.GaugeRate = ArrayGaugeRate[CharacterIndex];
            NewCharacter.ShadowDrop = ShadowDrop;

            switch (CharacterIndex)
            {
                case Toan:
                    SetToanAttack(NewCharacter);
                    break;

                case Xiao:
                    SetXiaoAttack(NewCharacter);
                    SetXiaoLook(NewCharacter);
                    SetHand(NewCharacter, true, XiaoHandWeaponFrame);
                    break;

                case Goro:
                    SetGoroAttack(NewCharacter);
                    break;

                case Ruby:
                    SetRubyAttack(NewCharacter);
                    SetHand(NewCharacter, false, string.Empty);
                    break;

                case Ungaga:
                    SetUngagaAttack(NewCharacter);
                    break;

                case Osmond:
                    SetOsmondAttack(NewCharacter);
                    SetOsmondHover(NewCharacter);
                    break;
            }

            SetDustKeys(NewCharacter, CharacterIndex != Osmond);
            return NewCharacter;
        }

        /// <summary>
        /// movechara's run dust, the same keys for every model: CRunFx Set at the character's feet on the steps of its run (any motion) and
        /// of its walk at a move of 0.4 or more, except for Osmond, and on keys 303 to 318 of any motion (its fall) for everyone.
        /// </summary>
        private static void SetDustKeys(PlayerCharacter Character, bool HasStepDust)
        {
            Character.ListDustKey.Clear();
            Character.ListDustKey.Add(new PlayerDustKey(FallDustStart, FallDustEnd, PlayerDustKey.AnyMotion, 0f, false));
            if (!HasStepDust)
            {
                return;
            }

            for (int K = 0; K < ArrayRunDustKeys.Length; K += 2)
            {
                Character.ListDustKey.Add(new PlayerDustKey(ArrayRunDustKeys[K], ArrayRunDustKeys[K + 1], PlayerDustKey.AnyMotion, 0f, true));
            }

            for (int K = 0; K < ArrayWalkDustKeys.Length; K += 2)
            {
                Character.ListDustKey.Add(new PlayerDustKey(ArrayWalkDustKeys[K], ArrayWalkDustKeys[K + 1], WalkMotion, WalkDustMinimumMove, true));
            }
        }

        /// <summary>
        /// The FOOT and EVENT lines of a model's base.cfg, read as CCharacter's SetFootSound and SetEvent: FOOT left, right (two FOOT steps);
        /// EVENT frame, kind, number, of which kind 0 is the step of foot number. Steps before frame 0 are none.
        /// </summary>
        public static List<PlayerFootStep> ReadFootSteps(byte[] ArrayConfig)
        {
            List<PlayerFootStep> ListFootStep = new List<PlayerFootStep>();
            string Config = Encoding.Latin1.GetString(ArrayConfig);
            foreach (string ActiveLine in Config.Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                bool IsFootLine = Line.StartsWith("FOOT") && Line.Length > 4 && char.IsWhiteSpace(Line[4]);
                bool IsEventLine = Line.StartsWith("EVENT") && Line.Length > 5 && char.IsWhiteSpace(Line[5]);
                if (!IsFootLine && !IsEventLine)
                {
                    continue;
                }

                int ValueStart = EventLineStart;
                if (IsFootLine)
                {
                    ValueStart = FootLineStart;
                }

                string[] ArrayValue = Line.Substring(ValueStart).Split(',');
                if (IsFootLine && ArrayValue.Length >= 2)
                {
                    AddFootStep(ListFootStep, ParseFloat(ArrayValue[0]), PlayerFootStep.LeftFoot, true);
                    AddFootStep(ListFootStep, ParseFloat(ArrayValue[1]), PlayerFootStep.RightFoot, true);
                }
                else if (IsEventLine && ArrayValue.Length >= 3 && (int)ParseFloat(ArrayValue[1]) == EventFootSound)
                {
                    AddFootStep(ListFootStep, ParseFloat(ArrayValue[0]), (int)ParseFloat(ArrayValue[2]), false);
                }
            }

            return ListFootStep;
        }

        /// <summary>
        /// The same lines of an event character's cfg, with the EVENT lines of kind 1, a sound of their own number.
        /// </summary>
        public static List<DungeonMotionSound> ReadMotionSounds(byte[] ArrayConfig)
        {
            List<DungeonMotionSound> ListMotionSound = new List<DungeonMotionSound>();
            string Config = Encoding.Latin1.GetString(ArrayConfig);
            foreach (string ActiveLine in Config.Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                bool IsFootLine = Line.StartsWith("FOOT") && Line.Length > 4 && char.IsWhiteSpace(Line[4]);
                bool IsEventLine = Line.StartsWith("EVENT") && Line.Length > 5 && char.IsWhiteSpace(Line[5]);
                if (IsFootLine)
                {
                    string[] ArrayFootFrame = Line.Substring(FootLineStart).Split(',');
                    for (int F = 0; F < ArrayFootFrame.Length && F < 2; ++F)
                    {
                        AddMotionSound(ListMotionSound, ParseFloat(ArrayFootFrame[F]), DungeonMotionSound.SoundKinds.FootLine, F);
                    }
                }
                else if (IsEventLine)
                {
                    string[] ArrayValue = Line.Substring(EventLineStart).Split(',');
                    if (ArrayValue.Length >= 3)
                    {
                        DungeonMotionSound.SoundKinds Kind = DungeonMotionSound.SoundKinds.SoundEffect;
                        if ((int)ParseFloat(ArrayValue[1]) == EventFootSound)
                        {
                            Kind = DungeonMotionSound.SoundKinds.FootStep;
                        }

                        AddMotionSound(ListMotionSound, ParseFloat(ArrayValue[0]), Kind, (int)ParseFloat(ArrayValue[2]));
                    }
                }
            }

            return ListMotionSound;
        }

        private static void AddMotionSound(List<DungeonMotionSound> ListMotionSound, float Frame, DungeonMotionSound.SoundKinds Kind, int Number)
        {
            if (Frame >= 0f)
            {
                ListMotionSound.Add(new DungeonMotionSound(Frame, Kind, Number));
            }
        }

        private static void AddFootStep(List<PlayerFootStep> ListFootStep, float Frame, int Foot, bool IsFootLine)
        {
            if (Frame >= 0f)
            {
                ListFootStep.Add(new PlayerFootStep(Frame, Foot, IsFootLine));
            }
        }

        private static float ParseFloat(string Value)
        {
            float Result;
            float.TryParse(Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out Result);
            return Result;
        }

        /// <summary>
        /// Get_Main_EffectPtr: the kind of gun an Osmond weapon is and which of his shots it fires. The Machine Gun, the Launchers and the
        /// Swallow keep the first shot as machine guns, like every weapon the game does not name.
        /// </summary>
        public static void SetGun(Weapon ActiveWeapon, int ItemNumber)
        {
            if (ActiveWeapon.Owner != Osmond)
            {
                return;
            }

            ActiveWeapon.GunKind = Weapon.GunKinds.MachineGun;
            ActiveWeapon.ShotIndex = FirstShotEffect;

            switch (ItemNumber)
            {
                case ItemJackal:
                    ActiveWeapon.ShotIndex = 3;
                    break;

                case ItemBlessingGun:
                case ItemSkunk:
                    ActiveWeapon.GunKind = Weapon.GunKinds.Flame;
                    break;

                case ItemGCrusher:
                    ActiveWeapon.ShotIndex = 4;
                    break;

                case ItemHexaBlaster:
                    ActiveWeapon.GunKind = Weapon.GunKinds.Heavy;
                    ActiveWeapon.ShotIndex = 1;
                    break;

                case ItemStarBreaker:
                    ActiveWeapon.ShotIndex = 5;
                    break;

                case ItemSupernova:
                case ItemSnail:
                    ActiveWeapon.GunKind = Weapon.GunKinds.Heavy;
                    ActiveWeapon.ShotIndex = 2;
                    break;

                case ItemMachineGun:
                case ItemSwallow:
                    break;
            }
        }

        /// <summary>
        /// ToanKey_On and ToanKey_Play: five swings while the gauge holds 20 for the next, each spending 25. Held through the end of the first
        /// swing, the button charges: 1.5 seconds lets loose a jumping cut, 2.5 seconds, once he has the skill, a spinning one that sends his
        /// shot straight up. His charge_time starts at 1 second and gains 0.016666667 a tick, so it reaches 1.5 and 2.5 on the 31st and 91st tick.
        /// </summary>
        private static void SetToanAttack(PlayerCharacter Toan)
        {
            Toan.AttackKind = PlayerCharacter.AttackKinds.Combo;
            Toan.AttackStart = PlayerCharacter.AttackStarts.Always;
            Toan.ListGaugeStopMotion.AddRange(new int[] { 0x25, 0x26, 0x27, 0x28 });
            Toan.NextHitGauge = 20f;
            Toan.NextHitCost = 25f;
            Toan.SwingCooldown = 15;
            Toan.PlaysElementSounds = true;
            Toan.WearsWeaponOnHit = true;

            Toan.ListComboHit.Add(CreateHit(36, 0, 825f, 828f, 2.8f, 1f, 1.2f, 0.2f, SecondWeaponHitFrame));
            SetTrail(Toan.ListComboHit[0], 824f, 825f, 8, 32f, 64f);
            SetLunge(Toan.ListComboHit[0], 820f, 820.5f, 0.17f, 0f);
            AddSounds(Toan.ListComboHit[0], 825f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout);
            Toan.ListComboHit.Add(CreateHit(37, 0, 833f, 835f, 5.3f, 1f, 1.2f, 0.2f, SecondWeaponHitFrame));
            SetTrail(Toan.ListComboHit[1], 832f, 833f, 0xA, 32f, 32f);
            AddSounds(Toan.ListComboHit[1], 833f, DungeonSoundNumbers.CharacterAction2, DungeonSoundNumbers.CharacterShout2);
            Toan.ListComboHit.Add(CreateHit(38, 0, 842f, 844f, 6.2f, 1f, 1.5f, 0.3f, SecondWeaponHitFrame));
            SetTrail(Toan.ListComboHit[2], 841f, 841.5f, 8, 32f, 64f);
            AddSounds(Toan.ListComboHit[2], 842f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout2);
            Toan.ListComboHit.Add(CreateHit(39, 0, 851f, 854f, 6.2f, 1f, 2f, 0.4f, SecondWeaponHitFrame));
            SetTrail(Toan.ListComboHit[3], 849f, 849.5f, 0xA, 32f, 32f);
            AddSounds(Toan.ListComboHit[3], 852f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout);
            Toan.ListComboHit.Add(CreateHit(40, 0, 862f, 866f, 6.2f, 1.8f, 3f, 0.3f, SecondWeaponHitFrame));
            SetTrail(Toan.ListComboHit[4], 861f, 861.5f, 0xE, 24f, 32f);
            SetLunge(Toan.ListComboHit[4], 867.5f, 868f, 0f, 0f);
            AddSounds(Toan.ListComboHit[4], 864f, DungeonSoundNumbers.CharacterAction2, DungeonSoundNumbers.CharacterShout3);

            Toan.ChargeMotion = 14;
            Toan.ChargeKey = 829f;
            Toan.ListChargeLevelTicks.Add(31);
            Toan.ListChargeLevelTicks.Add(91);
            Toan.LastChargeNeedsSkill = true;

            // The shouts come as the cuts start, before the swings' sounds.
            // The jumping cut starts its trail as the fall begins, the tick its motion starts on its first key.
            PlayerHit JumpHit = CreateHit(3, 1, 193f, 196f, 6f, 1.5f, 3f, 0.3f, SecondWeaponHitFrame);
            SetTrail(JumpHit, 191f, 191f, 0x14, 16f, 64f);
            JumpHit.ListSound.Add(new PlayerSoundCue(191f, DungeonSoundNumbers.CharacterShout3));
            JumpHit.ListSound.Add(new PlayerSoundCue(193f, DungeonSoundNumbers.CharacterAction2));
            JumpHit.ReleaseWear = 2f;
            Toan.ListChargeHit.Add(JumpHit);
            PlayerHit SpinHit = CreateHit(24, 2, 720f, 722f, 12f, 1.5f, 3f, 0.3f, SecondWeaponHitFrame);
            SetTrail(SpinHit, 720f, 720.5f, 0x1E, 28f, 16f);
            SpinHit.ListSound.Add(new PlayerSoundCue(715f, DungeonSoundNumbers.CharacterShout4));
            SpinHit.ListSound.Add(new PlayerSoundCue(717f, DungeonSoundNumbers.CharacterAction2));
            SpinHit.ReleaseWear = 3f;
            Toan.ListChargeHit.Add(SpinHit);

            // The spinning cut leaves its shot (c01_fuusya) where Toan stands as it starts; the shot hits again 46 ticks after each hit (SetWait(45)).
            PlayerShotStep SpinShot = CreateShotStep(24, 2, 715f, 0, PlayerShotStep.ShotKinds.Effect, 0, 0f, 1.5f, PlayerShotStep.DamageSources.Attack, CharacterPosition);
            SpinShot.HitInterval = ShotHitWait;
            Toan.ListShotStep.Add(SpinShot);

            Toan.ListShot.Add(CreateShot(0, "c01_fuusya", false, 0f, 0f, 20f, 0f, 160, 8, 2, 0, -1));
        }

        /// <summary>
        /// BattleActionOn_Jinn and BattleActionPlay_Jinn: at a full gauge, Xiao draws her slingshot, holds it while the button is held, and
        /// lets the stone fly at key 251 of her shooting motion, at 5 a tick from eff30 of the slingshot. From the eye camera (aimed, by her
        /// hand) it leaves at key 21 of her hand's shot, at 3.5 along the view, from eff30 of the slingshot in her hand.
        /// </summary>
        private static void SetXiaoAttack(PlayerCharacter Xiao)
        {
            Xiao.AttackKind = PlayerCharacter.AttackKinds.Slingshot;
            Xiao.AttackStart = PlayerCharacter.AttackStarts.FullGauge;
            Xiao.AttackStartSound = DungeonSoundNumbers.CharacterAction;
            Xiao.UsesRangeFactor = true;
            Xiao.AttacksFromEye = true;

            PlayerShotStep Stone = CreateShotStep(13, 0, 251f, 0, PlayerShotStep.ShotKinds.Pellet, NoEffectMode, 5f, 1f, PlayerShotStep.DamageSources.Attack, SlingshotFrame);
            Stone.ListSound.Add(new PlayerSoundCue(251f, DungeonSoundNumbers.CharacterAction2));
            Stone.ListSound.Add(new PlayerSoundCue(251f, DungeonSoundNumbers.CharacterShout2));
            Stone.Wear = 1f;
            Stone.Flinches = false;
            Stone.IsAimedAtLockOn = true;
            Stone.PelletLifeTicks = StoneLifeTicks;
            Stone.PelletHitRadius = StoneHitRadius;
            Stone.PelletHitTicks = StoneHitTicks;
            Stone.PelletHitsMap = true;
            Stone.IsPelletSeen = true;
            Stone.PelletCellFromWeaponIcon = StoneCellFromWeaponIcon;
            Stone.EyeSpeed = EyeStoneSpeed;
            Stone.EyeKey = EyeStoneKey;
            Xiao.ListShotStep.Add(Stone);

            Xiao.ListShot.Add(CreateShot(1, "mgan01", false, 0f, 0f, 1.5f, 0f, 160, 0, 2, 0, -1));
        }

        /// <summary>
        /// GoroKey_On and GoroKey_Play: one swing at a full gauge, which empties it. Held at key 95, the button charges; after 45 ticks
        /// letting go smashes the ground and sends his shot up, sooner it swings again for 15 of the gauge.
        /// </summary>
        private static void SetGoroAttack(PlayerCharacter Goro)
        {
            Goro.AttackKind = PlayerCharacter.AttackKinds.Smash;
            Goro.AttackStart = PlayerCharacter.AttackStarts.FullGauge;
            Goro.PlaysElementSounds = true;
            Goro.WearsWeaponOnHit = true;

            Goro.ListComboHit.Add(CreateHit(36, 0, 99f, 102f, 5f, 1f, 2.5f, 0.1f, WeaponHitFrame));
            Goro.ListComboHit[0].ListSound.Add(new PlayerSoundCue(98f, DungeonSoundNumbers.CharacterShout));
            SetLunge(Goro.ListComboHit[0], 94.5f, 95f, 0.25f, 0.01f);
            SetShake(Goro.ListComboHit[0], 103f, 103.4f, 2f, 0.01f, 20);

            Goro.ChargeMotion = 13;
            Goro.ChargeKey = 95f;
            Goro.ListChargeLevelTicks.Add(45);
            Goro.ChargeRestartCost = 15f;

            PlayerHit Smash = CreateHit(14, 1, 462f, 482f, 5f, 1.5f, 2.5f, 0.1f, WeaponHitFrame);
            Smash.ListSound.Add(new PlayerSoundCue(453f, DungeonSoundNumbers.ChargedSmash));
            Smash.ListSound.Add(new PlayerSoundCue(471f, DungeonSoundNumbers.CharacterShout2));
            Smash.ListSound.Add(new PlayerSoundCue(471f, DungeonSoundNumbers.CharacterAction3));
            Smash.ListSound.Add(new PlayerSoundCue(478f, DungeonSoundNumbers.CharacterAction3));
            Smash.ListSound.Add(new PlayerSoundCue(481f, DungeonSoundNumbers.CharacterAction4));
            Smash.AttackNumber = SmashAttackNumber;
            Smash.ReleaseWear = 2f;
            SetShake(Smash, 482f, 482.4f, 8f, 0.1f, 30);
            Goro.ListChargeHit.Add(Smash);

            // The shot takes 1.2 times the damage of the tick, which is the smash's 1.5 times only when the key is exactly 482. Stepping 0.4 from
            // 453 goes from 481.8 to 482.2, so the shot takes 1.2 times the weapon's attack.
            PlayerShotStep SmashShot = CreateShotStep(14, 1, 482f, 0, PlayerShotStep.ShotKinds.Effect, 2, 0f, 1.2f, PlayerShotStep.DamageSources.Attack, WeaponHitFrame);
            SmashShot.HitInterval = ShotHitWait;
            Goro.ListShotStep.Add(SmashShot);

            Goro.ListShot.Add(CreateShot(2, "c06a_tameex", false, 0f, 0f, 15f, 0f, 160, 0, 2, 0, -1));
        }

        /// <summary>
        /// BattleActionOn_Ruby and BattleActionPlay_Ruby: at a full gauge, Ruby casts at key 128 the shot of her weapon's element. Held at
        /// key 126, the button charges; let go after 60 ticks she casts two shots 2.2 times as strong, sooner one 1.5 times as strong. Her
        /// shots take the mean of the weapon's attack and magic. The charge holds her form's effect on her left hand (Set on the item frame,
        /// SetLoop(1)) until the cast's shot leaves; the second shot of a full charge reuses the first one's start and way, drawn shaking by 2
        /// (SetRandomRate) and silent (SetNoSound). Each form sounds its element on impact (BT_SHOT_EFFECT sound, 101 to 105).
        /// </summary>
        private static void SetRubyAttack(PlayerCharacter Ruby)
        {
            Ruby.AttackKind = PlayerCharacter.AttackKinds.Magic;
            Ruby.AttackStart = PlayerCharacter.AttackStarts.FullGauge;
            Ruby.ChargeMotion = 14;
            Ruby.ChargeKey = 126f;
            Ruby.ChargeLoopSound = DungeonSoundNumbers.CharacterAction4;
            Ruby.ChargeLoopTicks = KeptSoundTicks;
            Ruby.ListChargeLevelTicks.Add(60);
            Ruby.ChargeOrbFrame = ItemFrame;
            Ruby.ChargeOrbEffectChoice = PlayerShotStep.EffectChoices.Element;
            Ruby.ChargeOrbLoopPhase = MonsterShot.FlightPhase;
            Ruby.UsesRangeFactor = true;
            Ruby.HalvesDefense = true;
            Ruby.AttacksFromEye = true;

            PlayerShotStep Cast = CreateShotStep(11, 0, 128f, 0, PlayerShotStep.ShotKinds.Effect, 3, 0f, 1f, PlayerShotStep.DamageSources.AttackAndMagic, HandFrame);
            AddSounds(Cast, 128f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout);
            SetMagic(Cast, 0.8f);
            Ruby.ListShotStep.Add(Cast);

            PlayerShotStep ChargedCast = CreateShotStep(16, 1, 216f, 0, PlayerShotStep.ShotKinds.Effect, 3, 0f, 2.2f, PlayerShotStep.DamageSources.AttackAndMagic, HandFrame);
            ChargedCast.ShotCount = 2;
            ChargedCast.RepeatJitter = TwinShotJitter;
            AddSounds(ChargedCast, 216f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout3);
            SetMagic(ChargedCast, 1.8f);
            Ruby.ListShotStep.Add(ChargedCast);

            PlayerShotStep ShortCast = CreateShotStep(16, 0, 216.5f, 0, PlayerShotStep.ShotKinds.Effect, 3, 0f, 1.5f, PlayerShotStep.DamageSources.AttackAndMagic, HandFrame);
            AddSounds(ShortCast, 216.5f, DungeonSoundNumbers.CharacterAction, DungeonSoundNumbers.CharacterShout3);
            SetMagic(ShortCast, 1.2f);
            Ruby.ListShotStep.Add(ShortCast);

            string[] ArrayShotName = new string[] { "c05_f03", "c05_r03", "c05_t03", "c05_e03", "c05_h03" };
            for (int S = 0; S < ArrayShotName.Length; ++S)
            {
                MonsterShot ElementShot = CreateShot(3 + S, ArrayShotName[S], true, 2.5f, 2.5f, 5f, 5f, 180, 1 << S, 3, 0, 1);
                ElementShot.ArrayMotion[MonsterShot.ImpactPhase] = 2;
                ElementShot.ArraySound[MonsterShot.ImpactPhase] = DungeonSoundNumbers.FirstElement + S;
                Ruby.ListShot.Add(ElementShot);
            }
        }

        /// <summary>
        /// UngagaKey_On and UngagaKey_Play: three swings, each sphere at both blades, while the gauge holds 40 for the next, each spending 20.
        /// Held through the end of the first swing, the button holds him in his charge, firing his shot every 30 ticks.
        /// </summary>
        private static void SetUngagaAttack(PlayerCharacter Ungaga)
        {
            Ungaga.AttackKind = PlayerCharacter.AttackKinds.Combo;
            Ungaga.AttackStart = PlayerCharacter.AttackStarts.Always;
            Ungaga.ListGaugeStopMotion.AddRange(new int[] { 0x25, 0x26, 0x27 });
            Ungaga.NextHitGauge = 40f;
            Ungaga.NextHitCost = 20f;
            Ungaga.SwingCooldown = 20;
            Ungaga.PlaysElementSounds = true;
            Ungaga.WearsWeaponOnHit = true;
            Ungaga.ChargeHoldSound = DungeonSoundNumbers.CharacterShout3;

            Ungaga.ListComboHit.Add(CreateHit(37, 0, 674f, 677f, 6f, 1f, 1.2f, 0.1f, WeaponHitFrame));
            SetTrail(Ungaga.ListComboHit[0], 674f, 674.5f, 0x10, 16f, 64f);
            Ungaga.ListComboHit[0].ListSound.Add(new PlayerSoundCue(675f, DungeonSoundNumbers.CharacterShout));
            Ungaga.ListComboHit.Add(CreateHit(38, 0, 686f, 692f, 6f, 1f, 1.5f, 0.1f, WeaponHitFrame));
            SetTrail(Ungaga.ListComboHit[1], 686f, 686.5f, 0x10, 16f, 64f);
            SetLunge(Ungaga.ListComboHit[1], 679f, 679.5f, 0.25f, 0f);
            Ungaga.ListComboHit[1].ListSound.Add(new PlayerSoundCue(687f, DungeonSoundNumbers.CharacterShout2));
            Ungaga.ListComboHit.Add(CreateHit(39, 0, 700f, 704f, 6f, 1f, 2f, 0.1f, WeaponHitFrame));
            SetTrail(Ungaga.ListComboHit[2], 699f, 699.5f, 0x10, 16f, 64f);
            SetLunge(Ungaga.ListComboHit[2], 699f, 699.5f, 0f, 0f);
            Ungaga.ListComboHit[2].ListSound.Add(new PlayerSoundCue(700f, DungeonSoundNumbers.CharacterShout2));

            foreach (PlayerHit ActiveHit in Ungaga.ListComboHit)
            {
                ActiveHit.ListHitFrame.Add(SecondWeaponHitFrame);
            }

            Ungaga.ChargeMotion = 13;
            Ungaga.ChargeKey = 677f;

            PlayerShotStep RepeatedShot = CreateShotStep(14, 0, 0f, 30, PlayerShotStep.ShotKinds.Effect, 4, 0f, 1.5f, PlayerShotStep.DamageSources.Attack, HandFrame);
            RepeatedShot.HitInterval = ShotHitWait;
            RepeatedShot.AttackNumber = SpiritAttackNumber;
            RepeatedShot.Wear = 0.8f;
            RepeatedShot.ListSound.Add(new PlayerSoundCue(0f, DungeonSoundNumbers.CharacterAction3, SpiritSoundTicks, SpiritSoundVoice));
            Ungaga.ListShotStep.Add(RepeatedShot);

            MonsterShot SpiritShot = CreateShot(8, "c10a_ex", true, 0.2f, 0.9f, 8f, 8f, 90, 8, 3, 0, 1);
            SpiritShot.Damage = 20;
            SpiritShot.ArraySpeed[MonsterShot.ImpactPhase] = 0.2f;
            SpiritShot.ArraySpeed[MonsterShot.ExpiredPhase] = 0.2f;
            SpiritShot.ArrayRadius[MonsterShot.ImpactPhase] = 6f;
            SpiritShot.ArrayRadius[MonsterShot.ExpiredPhase] = 6f;
            SpiritShot.ArrayMotion[MonsterShot.ImpactPhase] = 2;
            SpiritShot.ArrayMotion[MonsterShot.ExpiredPhase] = 2;
            Ungaga.ListShot.Add(SpiritShot);
        }

        /// <summary>
        /// LoadPlayer loads hand_up.cfg into CharaHand for Xiao and Ruby only; the play loop sets it 3 below CharaHeight, turned by the view
        /// (viewAngleV, then viewAngleH), and steps it through the body's motion number (gameloop ~5887). Only Xiao's is drawn, holding her
        /// weapon at "pati1" (EquipWeaponFrame held out); Ruby's only times her aimed magic and places it ("item", "weapon"). The import
        /// reads the model and the KEY lines from the pack's hand_up.cfg.
        /// </summary>
        private static void SetHand(PlayerCharacter Character, bool IsHandSeen, string HandWeaponFrame)
        {
            Character.IsHandSeen = IsHandSeen;
            Character.HandDrop = HandDrop;
            Character.HandWeaponFrame = HandWeaponFrame;
        }

        /// <summary>
        /// A character with an arm in the eye camera, whose pack holds hand_up.cfg (Xiao, Ruby).
        /// </summary>
        public static bool HasHand(int CharacterIndex)
        {
            return CharacterIndex == Xiao || CharacterIndex == Ruby;
        }

        /// <summary>
        /// The model a .cfg names on a line of that tag (MODEL "c04bhand.mds", SHADOW_MODEL "c04s.mds"), or empty.
        /// </summary>
        public static string ReadModelName(byte[] ArrayConfig, string Tag)
        {
            string Config = Encoding.Latin1.GetString(ArrayConfig);
            foreach (string ActiveLine in Config.Split('\n'))
            {
                string Line = ActiveLine;
                int CommentIndex = Line.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Line = Line.Substring(0, CommentIndex);
                }

                Line = Line.Trim();
                if (!Line.StartsWith(Tag) || Line.Length <= Tag.Length || !char.IsWhiteSpace(Line[Tag.Length]))
                {
                    continue;
                }

                return Line.Substring(Tag.Length).Trim().Trim('"');
            }

            return string.Empty;
        }

        /// <summary>
        /// The play loop (gameloop ~5867): while the lock-on holds a monster and the eye view is off, Xiao's "jnt2_1" looks at the target
        /// (look_at with FRAME_CONSTRAINT_X), so her upper body leans toward it.
        /// </summary>
        private static void SetXiaoLook(PlayerCharacter Xiao)
        {
            Xiao.LookFrame = XiaoLookFrame;
        }

        /// <summary>
        /// movechara: Osmond moves with collision mode 8 where the others take 1, so the map's mask 12 and 13 triangles let him through, and
        /// over ground of kind 10 OK only warns him of a fall (system message 0x50) and the Allies page refuses a change (allmenu 0x1A1).
        /// motionDrive turns the propeller atop his antenna, "tukene1" (the decomp's "tail"), about Y by 0.357 more each tick (SetRotType 2, on
        /// top of the motion).
        /// </summary>
        private static void SetOsmondHover(PlayerCharacter Osmond)
        {
            Osmond.CollisionMode = OsmondCollisionMode;
            Osmond.IsHovering = true;
            Osmond.SpinFrame = OsmondTailFrame;
            Osmond.SpinStep = OsmondTailSpinStep;
        }

        /// <summary>
        /// BattleActionOn_Ozumond and its _H and _F kinds: the weapon's gun decides. A machine gun fires a bullet at 10 a tick every 10 ticks
        /// while held, draining 1.5 less 0.01 per point of speed of the gauge each tick; a heavy gun fires one shot at a full gauge; a flame gun
        /// keeps its bar of fire lit while held, draining 0.5 a tick. The machine gun's shots take the mean of attack and magic.
        /// </summary>
        private static void SetOsmondAttack(PlayerCharacter Osmond)
        {
            Osmond.AttackKind = PlayerCharacter.AttackKinds.Gun;
            Osmond.AttackStart = PlayerCharacter.AttackStarts.GaugeLeft;
            Osmond.AttackStartSound = DungeonSoundNumbers.CharacterShout;
            Osmond.MoveLoopSound = DungeonSoundNumbers.OsmondFlight;
            Osmond.MoveLoopInterval = KeptSoundTicks;
            Osmond.MoveLoopTicks = KeptSoundTicks;
            Osmond.MoveLoopVoiceCount = FlightSoundVoiceCount;
            Osmond.UsesRangeFactor = true;
            Osmond.AttacksFromEye = true;

            PlayerShotStep Bullet = CreateShotStep(11, 0, 0f, 10, PlayerShotStep.ShotKinds.Pellet, NoEffectMode, 10f, 1f, PlayerShotStep.DamageSources.AttackAndMagic, WeaponHitFrame);
            Bullet.GunKind = Weapon.GunKinds.MachineGun;
            Bullet.GaugeDrain = 1.5f;
            Bullet.GaugeDrainPerSpeed = 0.01f;
            Bullet.Wear = 0.5f;
            Bullet.LoopSound = DungeonSoundNumbers.CharacterAction;
            Bullet.LoopTicks = KeptSoundTicks;
            Bullet.Flinches = false;
            Bullet.AttackNumber = GunAttackNumber;
            Bullet.IsAimedAtLockOn = true;
            Bullet.PelletLifeTicks = BulletLifeTicks;
            Bullet.PelletHitRadius = BulletHitRadius;
            Bullet.PelletHitTicks = BulletHitTicks;
            Bullet.ExhaustedRefillRate = 0.5f;
            Bullet.MapSparkTicks = BulletSparkTicks;
            Bullet.MapSparkCellTicks = BulletSparkCellTicks;
            Bullet.MapSparkV = BulletSparkV;
            Bullet.MapSparkTexels = BulletSparkTexels;
            Bullet.MapSparkSize = BulletSparkSize;
            SetGunEye(Bullet);
            Osmond.ListShotStep.Add(Bullet);

            PlayerShotStep Flash = CreateShotStep(11, 0, 0f, 10, PlayerShotStep.ShotKinds.Effect, NoEffectMode, 0f, 0f, PlayerShotStep.DamageSources.Attack, WeaponHitFrame);
            Flash.GunKind = Weapon.GunKinds.MachineGun;
            SetGunEffect(Flash);
            Osmond.ListShotStep.Add(Flash);

            PlayerShotStep HeavyShot = CreateShotStep(11, 0, 0f, 0, PlayerShotStep.ShotKinds.Effect, 5, 0f, 1f, PlayerShotStep.DamageSources.Attack, WeaponHitFrame);
            HeavyShot.GunKind = Weapon.GunKinds.Heavy;
            HeavyShot.Wear = 2f;
            HeavyShot.ListSound.Add(new PlayerSoundCue(0f, DungeonSoundNumbers.HeavyGunShot, KeptSoundTicks, 0));
            HeavyShot.HoldTicks = 10;
            HeavyShot.NeedsFullGauge = true;
            HeavyShot.RefillRate = 1.5f;
            HeavyShot.ExhaustedRefillRate = 1.5f;
            SetGunEffect(HeavyShot);
            Osmond.ListShotStep.Add(HeavyShot);

            PlayerShotStep FlameBar = CreateShotStep(11, 0, 0f, 0, PlayerShotStep.ShotKinds.Flame, NoEffectMode, 0f, 1f, PlayerShotStep.DamageSources.Attack, WeaponHitFrame);
            FlameBar.GunKind = Weapon.GunKinds.Flame;
            FlameBar.GaugeDrain = 0.5f;
            FlameBar.Flinches = false;
            FlameBar.AttackNumber = GunAttackNumber;
            FlameBar.StartTicks = 8;
            FlameBar.StartWear = 1.5f;
            FlameBar.WearTicks = 30;
            FlameBar.Wear = 2.2f;
            FlameBar.LoopSound = DungeonSoundNumbers.FlameGun;
            FlameBar.LoopTicks = KeptSoundTicks;
            FlameBar.ExhaustedRefillRate = 0.5f;
            SetGunEye(FlameBar);
            Osmond.ListShotStep.Add(FlameBar);

            Osmond.ListShot.Add(CreateShot(9, "mgan01", false, 0f, 0f, 0f, 0f, 10, 0, 3, 1, -1));
            Osmond.ListShot.Add(CreateShot(10, "rgan01", true, 3.5f, 3.5f, 0f, 4.5f, 180, 0, 3, 0, 1));
            Osmond.ListShot.Add(CreateShot(11, "rgan02", true, 3.5f, 3.5f, 0f, 4.5f, 180, 0, 3, 0, 1));
            Osmond.ListShot.Add(CreateShot(12, "mgan02", false, 0f, 0.5f, 0f, 1.5f, 10, 0, 3, 1, -1));
            Osmond.ListShot.Add(CreateShot(13, "mgan03", false, 0f, 0.5f, 0f, 1.5f, 10, 0, 3, 1, -1));
            Osmond.ListShot.Add(CreateShot(14, "mgan04", false, 0f, 0f, 0f, 0f, 10, 0, 3, 1, -1));

            foreach (MonsterShot GunShot in Osmond.ListShot)
            {
                if (GunShot.FacesFlight)
                {
                    GunShot.ArraySpeed[MonsterShot.ImpactPhase] = 0.2f;
                    GunShot.ArraySpeed[MonsterShot.ExpiredPhase] = 0.2f;
                    GunShot.ArrayMotion[MonsterShot.ImpactPhase] = 2;
                }
                else if (GunShot.ArraySpeed[MonsterShot.FlightPhase] > 0f)
                {
                    GunShot.ArraySpeed[MonsterShot.ImpactPhase] = 0.2f;
                    GunShot.ArraySpeed[MonsterShot.ExpiredPhase] = 0.2f;
                }
            }
        }

        /// <summary>
        /// Ruby's casts: her weapon's element chooses the form and the hit's attack number, the shot flies at the monster locked on and starts
        /// in flight, and it wears the weapon by Wear.
        /// </summary>
        private static void SetMagic(PlayerShotStep Cast, float Wear)
        {
            Cast.Wear = Wear;
            Cast.EffectChoice = PlayerShotStep.EffectChoices.Element;
            Cast.AttackNumberIsElement = true;
            Cast.IsAimedAtLockOn = true;
            Cast.StartsInFlight = true;
        }

        /// <summary>
        /// Osmond's effect shots: the weapon's own shot, flying at the monster locked on, its element as the attack number, from his feet
        /// raised by 10 in the eye camera.
        /// </summary>
        private static void SetGunEffect(PlayerShotStep GunStep)
        {
            GunStep.EffectChoice = PlayerShotStep.EffectChoices.WeaponShot;
            GunStep.AttackNumberIsElement = true;
            GunStep.IsAimedAtLockOn = true;
            SetGunEye(GunStep);
        }

        private static void SetGunEye(PlayerShotStep GunStep)
        {
            GunStep.EyeStartsAtFeet = true;
            GunStep.EyeLift = EyeGunLift;
        }

        private static PlayerHit CreateHit(int Motion, int ChargeLevel, float StartKey, float EndKey, float Radius, float DamageMultiplier, float KnockbackSpeed,
            float KnockbackDecay, string HitFrame)
        {
            return new PlayerHit(Motion, ChargeLevel, StartKey, EndKey, Radius, DamageMultiplier, KnockbackSpeed, KnockbackDecay, HitFrame);
        }

        /// <summary>
        /// CWeaponFx.Set(HoldTicks, Fade, FadeOut) of a hit, called each tick its motion's time is between StartKey and EndKey.
        /// </summary>
        private static void SetTrail(PlayerHit ActiveHit, float StartKey, float EndKey, int HoldTicks, float Fade, float FadeOut)
        {
            ActiveHit.TrailStartKey = StartKey;
            ActiveHit.TrailEndKey = EndKey;
            ActiveHit.TrailHoldTicks = HoldTicks;
            ActiveHit.TrailFade = Fade;
            ActiveHit.TrailFadeOut = FadeOut;
        }

        /// <summary>
        /// BtActStatus.move_power and move_power_decay set by a hit each tick its motion's time is between StartKey and EndKey.
        /// </summary>
        private static void SetLunge(PlayerHit ActiveHit, float StartKey, float EndKey, float Power, float Decay)
        {
            ActiveHit.LungeStartKey = StartKey;
            ActiveHit.LungeEndKey = EndKey;
            ActiveHit.LungePower = Power;
            ActiveHit.LungeDecay = Decay;
        }

        /// <summary>
        /// BtActStatus.camera_shake, camera_shake_decay and camera_shake_frames set by a hit each tick its motion's time is from StartKey up
        /// to EndKey.
        /// </summary>
        private static void SetShake(PlayerHit ActiveHit, float StartKey, float EndKey, float Amount, float Decay, int Ticks)
        {
            ActiveHit.ShakeStartKey = StartKey;
            ActiveHit.ShakeEndKey = EndKey;
            ActiveHit.ShakeAmount = Amount;
            ActiveHit.ShakeDecay = Decay;
            ActiveHit.ShakeTicks = Ticks;
        }

        private static void AddSounds(PlayerHit ActiveHit, float Key, int ActionSound, int ShoutSound)
        {
            ActiveHit.ListSound.Add(new PlayerSoundCue(Key, ActionSound));
            ActiveHit.ListSound.Add(new PlayerSoundCue(Key, ShoutSound));
        }

        private static void AddSounds(PlayerShotStep ActiveStep, float Key, int ActionSound, int ShoutSound)
        {
            ActiveStep.ListSound.Add(new PlayerSoundCue(Key, ActionSound));
            ActiveStep.ListSound.Add(new PlayerSoundCue(Key, ShoutSound));
        }

        private static PlayerShotStep CreateShotStep(int Motion, int ChargeLevel, float Key, int RepeatTicks, PlayerShotStep.ShotKinds ShotKind, int EffectMode, float Speed,
            float DamageMultiplier, PlayerShotStep.DamageSources DamageSource, string SourceFrame)
        {
            PlayerShotStep NewStep = new PlayerShotStep();
            NewStep.Motion = Motion;
            NewStep.ChargeLevel = ChargeLevel;
            NewStep.Key = Key;
            NewStep.RepeatTicks = RepeatTicks;
            NewStep.ShotKind = ShotKind;
            NewStep.EffectMode = EffectMode;
            NewStep.Speed = Speed;
            NewStep.DamageMultiplier = DamageMultiplier;
            NewStep.DamageSource = DamageSource;
            NewStep.SourceFrame = SourceFrame;
            return NewStep;
        }

        /// <summary>
        /// One BT_SHOT_EFFECT of MyEffectEntry_Tbl: its start and flight phases (speed, radius, motion), how long it flies and what it hits.
        /// The import reads the motions of its model from dun/mainchara/wep_eff.
        /// </summary>
        private static MonsterShot CreateShot(int EffectNumber, string ModelName, bool FacesFlight, float StartSpeed, float FlightSpeed, float StartRadius, float FlightRadius,
            int FlightTicks, int HitFlags, int HitKind, int StartMotion, int FlightMotion)
        {
            MonsterShot NewShot = new MonsterShot();
            NewShot.EffectNumber = EffectNumber;
            NewShot.ModelPath = ShotFolder + ModelName;
            NewShot.FacesFlight = FacesFlight;
            NewShot.ArraySpeed[MonsterShot.StartPhase] = StartSpeed;
            NewShot.ArraySpeed[MonsterShot.FlightPhase] = FlightSpeed;
            NewShot.ArrayRadius[MonsterShot.StartPhase] = StartRadius;
            NewShot.ArrayRadius[MonsterShot.FlightPhase] = FlightRadius;
            NewShot.ArrayMotion[MonsterShot.StartPhase] = StartMotion;
            NewShot.ArrayMotion[MonsterShot.FlightPhase] = FlightMotion;
            NewShot.FlightTicks = FlightTicks;
            NewShot.Damage = ShotDamage;
            NewShot.HitFlags = HitFlags;
            NewShot.HitKind = HitKind;
            NewShot.Target = 2;
            return NewShot;
        }
    }
}
