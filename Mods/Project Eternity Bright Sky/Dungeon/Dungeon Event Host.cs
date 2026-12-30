using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a dungeon event script reaches outside its own windows and characters: the player's bag and stocks, Toan, his ailments, the
    /// floor's blasts, the models and the messages of the screen.
    /// </summary>
    public interface IDungeonEventHost
    {
        /// <summary>
        /// _SITEM_CHECK: whether the bag holds the item.
        /// </summary>
        bool HasItem(DungeonBoxItem Item);

        /// <summary>
        /// _SITEM_LOST: the first copy of the item leaves the bag.
        /// </summary>
        void LoseItem(DungeonBoxItem Item);

        /// <summary>
        /// _SITEM_GET: the item goes into the bag, the attachment bag or its owner's weapon stock.
        /// </summary>
        void GiveItem(DungeonBoxItem Item);

        /// <summary>
        /// _ITEM_GET_MES: the item's "acquired" message (ItemGetMes), for 40 frames, held at its end until Confirm; _INIT_SYS_MES clears it.
        /// </summary>
        void ShowItemMessage(DungeonBoxItem Item);
        void ClearItemMessage();

        /// <summary>
        /// The weapon's owner (_GET_ITEM_UNIT_NO, 0 for Toan to 5 for Osmond), or -1 for anything but a weapon.
        /// </summary>
        int GetWeaponOwner(DungeonBoxItem Item);

        /// <summary>
        /// _LOAD_ITEM_FILE: the model shown for the item, or null when there is none.
        /// </summary>
        CharacterModel GetItemModel(DungeonBoxItem Item);

        /// <summary>
        /// _LOAD_CHARA and _LOAD_SCENE: a model of a character pack, or null when it was not exported.
        /// </summary>
        CharacterModel GetEventModel(string PackPath, string ModelName);

        /// <summary>
        /// _SET_NPC_POS on the main character (-1): Toan stands there.
        /// </summary>
        void PlacePlayer(Vector3 Position);

        /// <summary>
        /// Where the player stands and faces, for a model standing for it.
        /// </summary>
        Vector3 GetPlayerPosition();
        float GetPlayerFacing();

        /// <summary>
        /// The player's body height (BODY_SIZE), which the camera's reference sits on.
        /// </summary>
        float GetPlayerBodyHeight();

        /// <summary>
        /// _SET_NPC_ROT on the main character: Toan faces that way, 0 toward +Z.
        /// </summary>
        void TurnPlayer(float Facing);

        /// <summary>
        /// _SYNC_CHARA_CHARA on the main character: the player is drawn with this world, that of the frame it hangs from, until it is released.
        /// </summary>
        void HangPlayer(Matrix PlayerWorld);
        void ReleasePlayer();

        /// <summary>
        /// _SET_STATUS_ERR: the trap's ailment, then a small hit once play resumes.
        /// </summary>
        void SetTrapAilment(DungeonPlayer.Ailments Ailment);

        /// <summary>
        /// _BOM_SET: the trap's explosion on Toan.
        /// </summary>
        void SetTrapBomb();

        /// <summary>
        /// _GET_GATEKEY_NO: the item number of the key the floor's gate takes.
        /// </summary>
        int GetGateKeyItem();

        /// <summary>
        /// The floor Toan is on, counted from 1, for the Happy Clown's set.
        /// </summary>
        int GetFloorNumber();

        /// <summary>
        /// The dungeon's number (cur_georama: 0 for the Divine Beast Cave, 3 for the Sun and Moon Temple).
        /// </summary>
        int GetDungeonNumber();

        /// <summary>
        /// The name an "acquired" message gives the item.
        /// </summary>
        string GetItemName(DungeonBoxItem Item);

        /// <summary>
        /// SetAndGetNameRegistTbl: the name a message writes for a character, 0 for Toan to 5 for Osmond (codes -0x506 to -0x501).
        /// </summary>
        string GetCharacterName(int Character);

        /// <summary>
        /// _GET_NOW_USER_ID: the character playing, 0 for Toan to 5 for Osmond.
        /// </summary>
        int GetCurrentCharacter();

        /// <summary>
        /// _SET_EVENT_SW: every event place of the floor that runs the program is switched on or off.
        /// </summary>
        void SetMarkerSwitch(int Program, bool IsOn);

        /// <summary>
        /// _SET_OBJHDL_POS and _SET_OBJHDL_DRAW_FLAG on an object of the floor's map (a node of its models, an object of its collision).
        /// </summary>
        void SetObjectOffset(string ObjectName, Vector3 Offset);
        void SetObjectShown(string ObjectName, bool IsShown);

        /// <summary>
        /// _OBJ_DRAW, _SET_OBJ_POS, _SET_OBJ_ROT, _SET_OBJ_SCALE and their readings on a handle of _HOBJ_FIXPARTS or _HOBJ_INTERIORPARTS: the
        /// map's part by its number, whole when FrameName is empty, or its frame of that name.
        /// </summary>
        void SetMapPartShown(int PartIndex, string FrameName, bool IsShown);
        void SetMapPartPosition(int PartIndex, string FrameName, Vector3 Position);
        void SetMapPartRotation(int PartIndex, string FrameName, Vector3 Rotation);
        void SetMapPartScale(int PartIndex, string FrameName, Vector3 Scale);
        Vector3 GetMapPartPosition(int PartIndex, string FrameName);
        Vector3 GetMapPartRotation(int PartIndex, string FrameName);

        /// <summary>
        /// get_obj_world_pos on such a handle: where the part or its frame stands on the map.
        /// </summary>
        Vector3 GetMapPartWorldPosition(int PartIndex, string FrameName);

        /// <summary>
        /// _SET_OBJ_POS on a handle of _HOBJ_EDITPARTS: the frame of the town's georama part of the plot moves by Offset in its parent.
        /// </summary>
        void SetGeoramaObjectOffset(int Plot, string FrameName, Vector3 Offset);
        void SetGeoramaObjectRotation(int Plot, string FrameName, Vector3 Rotation);

        /// <summary>
        /// _SET_OBJHDL_ROT and the object animations: the object's turn (radians about X, Y and Z), after its own.
        /// </summary>
        void SetObjectRotation(string ObjectName, Vector3 Rotation);

        /// <summary>
        /// _HOLD_ITEM_EVENT: the event places of the program, on the floor and on its back floor, take no more items (SearchItemEventHold).
        /// </summary>
        void ReleaseItemEvent(int Program);

        /// <summary>
        /// _SET_URA_DUNGEON (GAME_TASK_URA_SWAP): the player goes over to the floor's back floor, or back from it; the monsters are laid out
        /// again on the floor they arrive at.
        /// </summary>
        void SwapBackFloor();

        /// <summary>
        /// _SET_FLOOR_TITLE (FloorTitleOn): the floor's title shows again.
        /// </summary>
        void ShowFloorTitle();

        /// <summary>
        /// _GO_DUNGEON: the floor's title and the HUD's slide start over, the title still not drawn when the script turned it off.
        /// </summary>
        void StartFloorPlay();

        /// <summary>
        /// _SET_FLOOR_TITLE_OFF: the floor's title is not drawn until the next floor.
        /// </summary>
        void HideFloorTitle();

        /// <summary>
        /// _SET_OBJHDL_DRAW_FLAG on a _GET_NPC_OBJHDL handle: the map character's frame drawn or not, wherever the floor places it.
        /// </summary>
        void SetMapNpcDrawn(int NpcNumber, bool IsDrawn);

        /// <summary>
        /// _SET_NPC_ON_OFF: whether the map character shows (and plays its motion).
        /// </summary>
        void SetMapNpcVisible(int NpcNumber, bool IsVisible);

        /// <summary>
        /// _SET_MOTION_OBJHDL (NPCSetMotion): the map character's motion, at Speed when above 0, with the motion flags (1 stopped, 2 held at its
        /// end, 4 started again).
        /// </summary>
        void SetMapNpcMotion(int NpcNumber, int Motion, float Speed, int MotionFlags);

        /// <summary>
        /// _GET_RUBY_ELEMENT (BtRubyDoorKey): the element, 0 to 4 (fire, ice, thunder, wind, holy), Ruby's doors of the floor's map wait for.
        /// </summary>
        int GetRubyElement();

        /// <summary>
        /// _SSET_GAME_FLAG and _SGET_GAME_FLAG: the game's story flags.
        /// </summary>
        bool IsGameFlagSet(int Flag);
        void SetGameFlag(int Flag, bool IsSet);

        /// <summary>
        /// _SSET_GAME_INT_FLAG and _SGET_GAME_INT_FLAG: the game's story numbers, 0 until set.
        /// </summary>
        int GetGameIntFlag(int Flag);
        void SetGameIntFlag(int Flag, int Value);

        /// <summary>
        /// The lights of the map shown, which _SET_LIGHT and _SET_AMBIENT start from.
        /// </summary>
        DungeonLighting GetLighting();

        /// <summary>
        /// The wind the main character's cloths take, and with it the event's (EdEventNPCStep); null where there is none, as indoors and in a dungeon.
        /// </summary>
        DungeonWind GetClothWind();

        /// <summary>
        /// _SET_CLOCK: the town clock set to that hour of the day, which lights the map shown with its light presets (none for a dungeon).
        /// </summary>
        void SetClock(float Hour);

        /// <summary>
        /// _SET_FLOOR_LEVEL: the floor the dungeon starts on when next entered, counted from 1.
        /// </summary>
        void SetResumeFloor(int FloorNumber);

        /// <summary>
        /// _GET_BGM_NO, _PLAY_BGM after _LOAD_BGM and _STOP_BGM: the music set playing, NoMusic for none.
        /// </summary>
        int GetMusic();
        void PlayMusic(int MusicSet);

        /// <summary>
        /// _SET_OUT_BGM_NO (EdBeforeInBgmNo): the music the map outside plays once the player leaves the interior.
        /// </summary>
        void SetOutsideMusic(int MusicSet);

        /// <summary>
        /// _SGET_PARTY_NUM: how many characters are in the party.
        /// </summary>
        int GetPartyCount();

        /// <summary>
        /// _SSET_PARTY_NUM: the story's party size, 1 to 6 (CDngStatusData::SetPartySize).
        /// </summary>
        void SetPartyCount(int Count);

        /// <summary>
        /// _DELETE_ROBO_PARTS (EdDeleteE05RoboParts): the Moon Factory's robot took off; its town has found no part nor chip and stands empty.
        /// </summary>
        void DeleteRobotParts();

        /// <summary>
        /// EdSetMapFlag: the map's flag set or cleared; the fires whose completion flag it is go out while it is set.
        /// </summary>
        void SetMapFlag(int Flag, bool IsSet);

        /// <summary>
        /// _SADD_VISIT_MAP (VisitMap): the map, counted from 0, visited Count more times (gone from the visited maps once the count is below 1);
        /// returns 1 for a visited map, else 0.
        /// </summary>
        int AddMapVisit(int MapNumber, int Count);

        /// <summary>
        /// SndCheckFade: whether the music is fading.
        /// </summary>
        bool IsMusicFading();

        /// <summary>
        /// _DRAW_THUNDER (EdThunderEffectFlag): whether Dark Heaven Castle's thunder flashes.
        /// </summary>
        void SetThunder(bool IsOn);

        /// <summary>
        /// _SGET_REQUEST: the town's (counted from 1) wishes met in hundredths, from its ground while it shows, else as it was left.
        /// </summary>
        int GetTownRequestPercent(int TownScriptNumber);
        void FadeOutMusic(int Ticks);

        /// <summary>
        /// _BGM_FADE_IN: the music playing comes back to its volume over the ticks.
        /// </summary>
        void FadeInMusic(int Ticks);


        /// <summary>
        /// Where the dungeon's camera stands and looks, for a script that takes it from there or asks (_GET_CAMERA_POS, _GET_CAMERA_REF).
        /// </summary>
        Vector3 GetCameraEye();
        Vector3 GetCameraLookAt();

        /// <summary>
        /// MGRotTransPers2D: where the camera shows a point of the world on the 640 by 480 screen, for a speech bubble's tail.
        /// </summary>
        Point GetScreenPoint(Vector3 World);

        /// <summary>
        /// The speech bubble the scripts' message windows draw in, and the file window 2 of a dungeon reads (null without it).
        /// </summary>
        MessageBubble GetEventBubble();
        byte[] GetLegendMessages();

        /// <summary>
        /// _LOAD_SOUND_SET: the sound effects from now on are the set's (sound/set/sndN.snd).
        /// </summary>
        void SetSoundSet(int SoundSet);

        /// <summary>
        /// _SGET_EQUIP_WEAPON: the weapon the character (0 for Toan to 5 for Osmond) holds, its path under Weapons, or empty.
        /// </summary>
        string GetEquippedWeaponPath(int Character);

        /// <summary>
        /// _SET_MAIN_CHR2 (selectChrUnit): the player plays the character from now on, 0 for Toan to 5 for Osmond, if it is in the party.
        /// </summary>
        void SelectCharacter(int Character);

        /// <summary>
        /// BtBattleMusic_Stop: a battle music under way goes silent and the floor's music comes back to its full volume.
        /// </summary>
        void StopBattleMusic();

        /// <summary>
        /// SetupViewMonstor (_SET_MONSTOR_ID): the monster of that number in the floor's list (BtLoadMonstor) appears at the place, after
        /// those of the floor went when Clears (CleanViewMonstor), facing rotation 0. EventProgram (event_flag, -1 for none) is the program it
        /// starts once it falls.
        /// </summary>
        void SetupMonster(int ModelNumber, Vector3 Position, bool Clears, int EventProgram);

        /// <summary>
        /// _SET_MONSTOR_ID with no place: on a boss floor whose monsters wait for the script (DungeonBossFloor.IsPlacedByScript), the monster of
        /// that number appears at the origin, where its own script moves it; the other boss floors bring their boss in themselves.
        /// </summary>
        void SetupScriptBoss(int ModelNumber, bool Clears);

        /// <summary>
        /// DrawBee on an event character's model (_INIT_BEE): one draw of its swarm at World.
        /// </summary>
        void DrawBeeSwarm(DungeonBeeSwarm Swarm, CharacterModel PosedModel, Matrix World);

        /// <summary>
        /// SetTreasureBox (_SET_IBOX): a small box holding the item at the place.
        /// </summary>
        void PlaceBox(Vector3 Position, DungeonBoxItem Item);

        /// <summary>
        /// GetAtraTipNowHave (_CHK_ATRA_HAVE): whether the Atla of that number in the town was taken.
        /// </summary>
        bool HasAtla(int AtlaId);

        /// <summary>
        /// AtraPartsGet / AtraChipGet for the town of that script number (counted from 1): below 40 the plot's part, from 40 the element Id - 40.
        /// </summary>
        void GiveTownAtla(int TownScriptNumber, int AtlaId);

        /// <summary>
        /// SetAtraBoll (_SET_ATRA): an Atla ball holding the line of the dungeon's Atla table at the place.
        /// </summary>
        void PlaceAtla(Vector3 Position, int AtlaNumber);

        /// <summary>
        /// _GET_OBJHDL_POS and _GET_OBJHDL_ROT on a frame of the map: where the frame stands in the world and its turn about Y (atan2 of its
        /// matrix's third row).
        /// </summary>
        Vector3 GetObjectPosition(string ObjectName);
        float GetObjectTurn(string ObjectName);

        /// <summary>
        /// _DRAW_EXCLAMATION_MARK: the "!" over the player for this tick.
        /// </summary>
        void ShowExclamationMark();

        /// <summary>
        /// _GET_OLD_MAPNO: the map the player came from, counted from 1 (a dungeon's map is 200 plus its number).
        /// </summary>
        int GetOldMapNumber();

        /// <summary>
        /// The georama of the town shown, null elsewhere.
        /// </summary>
        GeoramaGround GetGeorama();

        /// <summary>
        /// The town's villagers, null away from a town and its houses.
        /// </summary>
        GeoramaVillagers GetVillagers();

        /// <summary>
        /// _LOAD_VILLAGER: the hour's villagers chosen, their characters loaded, and placed (EdSelectVillager, EdInitVilager,
        /// EdInitVilagerPosition).
        /// </summary>
        void LoadVillagers();

        /// <summary>
        /// _LOAD_FISHING_DATA: a fishing spot (FishingSpot.Spots) between two corners, with the height of its water and of the ground under it.
        /// </summary>
        void LoadFishingSpot(int Spot, float X1, float Z1, float X2, float Z2, float WaterLevel, float GroundLevel);

        /// <summary>
        /// _INIT_FISH: its fish start in the middle of a rectangle.
        /// </summary>
        void PlaceFish(float X1, float Z1, float X2, float Z2);

        /// <summary>
        /// _SET_FISHING_ESA, _GOTO_FISHING (with the character _LOAD_MAIN_CHARA gave the rod to) and _EXIT_FISHING.
        /// </summary>
        void SetFishingBait(int ItemNumber);
        void StartFishing(DungeonEventCharacter Character);
        void EndFishing();

        /// <summary>
        /// The map's talk messages, which tell a catch too; and whether a program runs.
        /// </summary>
        byte[] GetTalkMessages();
        bool IsEventRunning();

        /// <summary>
        /// _LOAD_IN_VILLAGER and _LOAD_OUT_VILLAGER: the villager in the slot with its character (chara/name.chr), standing where it is put, and
        /// whether the player can talk to it.
        /// </summary>
        void LoadVillager(int Slot, int Villager, string CharacterName, Vector3 Position, float Turn, bool IsTalkable);

        /// <summary>
        /// _GET_TALKNPC_INFO_ID: the number of the villager the player talks to, -1 for none.
        /// </summary>
        int GetTalkVillager();

        /// <summary>
        /// _CHECK_PLACE: the player is in a house.
        /// </summary>
        bool IsInInterior();

        /// <summary>
        /// _GET_CLOCK: the hour of the day (0 to 24); _GET_NOW_TIME: its part (DungeonPartSet.GetTimePeriod).
        /// </summary>
        float GetClockHour();
        int GetTimePeriod();

        /// <summary>
        /// _SET_WORK_FLAG and _GET_WORK_FLAG: the 32 work numbers the scripts keep between programs.
        /// </summary>
        void SetWorkFlag(int Index, int Value);
        int GetWorkFlag(int Index);

        /// <summary>
        /// _SGET_DUNGEON_STATUS: 1 when the dungeon (counted from 0) was entered, then the deepest floor reached (-1 none).
        /// </summary>
        void GetDungeonStatus(int Dungeon, out int EntryCount, out int DeepestFloor);

        /// <summary>
        /// PlayerAllItemCheck: the item is in the bag or in the storage.
        /// </summary>
        bool HasItemAnywhere(DungeonBoxItem Item);

        /// <summary>
        /// _SGET_ATRA_PARTS_NUM: the plots of the town (counted from 1) with a part obtained.
        /// </summary>
        int GetObtainedPlotCount(int TownScriptNumber);

        void GrantSkill(int Character);
        void AddPackCells(int Amount);
        void ShowSkillMessage(int Technique);
        void ShowPackSizeMessage(int Size);
        void StartDayBanner();
        void ClearDayBanner();

        /// <summary>
        /// The adventure's days (SaveData->GetDay), from 0.
        /// </summary>
        int GetDay();

        /// <summary>
        /// _PLAY_AMB_BGM, _SET_AMB_VOLF and _STOP_AMB_BGM: ambient sequence Track of the sound set loaded plays, at a share of its default volume.
        /// </summary>
        void PlayAmbientMusic(int Track);
        void SetAmbientMusicVolume(float Volume);
        void StopAmbientMusic();

        /// <summary>
        /// _SET_BGM_VOL: the music's volume as a share of full.
        /// </summary>
        void SetMusicVolume(float Volume);

        /// <summary>
        /// EdBeforeInBgmNo: the music _SET_OUT_BGM_NO set, else the one playing as the house's door opened, else -1.
        /// </summary>
        int GetOutsideMusic();

        /// <summary>
        /// _SET_NPC_BODY_SIZE on a villager slot: its body width.
        /// </summary>
        void SetVillagerBodyWidth(int Slot, float Width);

        /// <summary>
        /// _DRAW_EDIT_WATER: the georama's placed water (water cells, ripples, river sound) hidden or shown.
        /// </summary>
        void SetEditWaterHidden(bool IsHidden);

        /// <summary>
        /// _DRAW_WATER_SURFACE: the map's water surface of that number (0 to 3, the cfg's order) drawn or not.
        /// </summary>
        void SetWaterSurfaceDrawn(int Surface, bool IsDrawn);

        /// <summary>
        /// _SET_DOF_LEVEL: how much of the town is blurred, none below 0, the game's own setting for 0.
        /// </summary>
        void SetDepthBlurLevel(int Level);

        /// <summary>
        /// _CHECK_MARDAN: the Garayan caught since the game began (mardan_garayan_caught).
        /// </summary>
        int GetGarayanCount();

        /// <summary>
        /// VillagerCollision: the height of the ground under a character of a town and its step sounds, 0 and none (NoFootSound) where there is no
        /// polygon. False on a map without any ground of its own to stand on, as a floor of the dungeon.
        /// </summary>
        bool GetGroundUnder(Vector3 Position, out float Height, out int FootSound);
    }
}
