using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a story event asks of the dungeon it plays in: its floor, its party, its monsters and what it loads.
    /// </summary>
    public interface IStoryEventStage
    {
        GridFloor GetFloor();

        int GetFloorNumber();

        /// <summary>
        /// The floor the party goes to next: the first one until it went to a floor of the dungeon.
        /// </summary>
        int GetNextFloorNumber();

        /// <summary>
        /// _SET_CHARA_EQUIP: a weapon of the bag goes into the hands of its character.
        /// </summary>
        void EquipEventItem(int CharacterNumber, int ItemNumber);

        /// <summary>
        /// _LOAD_EQUIP: the pack of the melee weapon (0) or of the second one (1) a member of the party holds, or an empty path.
        /// </summary>
        string GetHeldWeaponPackPath(int CharacterNumber, int Part);

        /// <summary>
        /// _CHECK_EQUEP_CHANGE: Monica changes from her castle weapon to her own.
        /// </summary>
        void ResetEventEquipment();

        /// <summary>
        /// _ADD_WHP: what the weapons a character holds get back.
        /// </summary>
        void RepairEventWeapons(int CharacterNumber, int Points);

        /// <summary>
        /// _LOAD_SOUND of a scene with sounds of its own: the ambience and the base bank that take the place of the map's.
        /// </summary>
        void SetSceneSounds(string AmbienceBank, string BaseSoundBank);

        ActionCharacter GetPlayer();

        /// <summary>
        /// The character the player leads as an event moves it (character 0 of the scripts).
        /// </summary>
        StoryEventObject CreatePartyCharacter();

        /// <summary>
        /// _LOAD_CHARA: a character's pack, or null when it is missing.
        /// </summary>
        StoryEventCharacter LoadEventCharacter(string PackPath);

        /// <summary>
        /// _LOAD_MOTION on a character of a pack: its own motions, then the ones of a second pack.
        /// </summary>
        StoryEventCharacter LoadEventCharacterMotions(string PackPath, string MotionPackPath);

        /// <summary>
        /// _LOAD_MOTION: Max or Monica in their starting clothes with the motions of the event's packs, or null when they are missing.
        /// </summary>
        StoryEventCharacter LoadEventCostume(int CharacterNumber, List<string> ListPackPath);

        Texture2D LoadEventPicture(string PictureName);

        MonsterScript LoadEventScript(string ScriptName);

        /// <summary>
        /// _SET_CROSSFADE: the last picture drawn dissolves into the next ones.
        /// </summary>
        void StartEventCrossfade(int TickCount);

        /// <summary>
        /// A message by its number in the dungeon's texts or the menus'.
        /// </summary>
        string GetEventMessage(int MessageNumber);

        string GetSystemMessage(int MessageNumber);

        /// <summary>
        /// _SET_MES_ITEM_DIRECT: a name of the system's names, such as a place (20000 + its number).
        /// </summary>
        string GetSystemName(int NameNumber);

        void AddEventError(string LoadError);

        /// <summary>
        /// _DNG_SETUP_MAIN_UNIT: the character of that number takes the floor in the place of the one there.
        /// </summary>
        void SetMainUnit(int CharacterNumber);

        /// <summary>
        /// _LOAD_MONSTER_FILE: a monster ready to come out.
        /// </summary>
        void LoadEventMonster(int MonsterNumber);

        /// <summary>
        /// _AUTO_SET_MONSTER with a place.
        /// </summary>
        void PlaceEventMonster(int MonsterNumber, Vector3 Position, float Facing);

        void RemoveEventMonsters();

        /// <summary>
        /// _DNG_RESET_TIMER: the time the monsters' scripts count from.
        /// </summary>
        void ResetEventTimer();

        /// <summary>
        /// _ESM_CREATE: an effect of the events, tied to a character of the event or to none.
        /// </summary>
        int CreateEventEffect(string EffectName, int UserId, bool IsSlotUsed);

        /// <summary>
        /// _LOAD_ITEM: the pack of an item's model, and _SET_MES_ITEM: its name.
        /// </summary>
        string GetItemPackPath(int ItemNumber);

        string GetItemName(int ItemNumber);

        /// <summary>
        /// _SET_TIME, _GET_TIME, _SET_ACTIVE_LIGHT and _SET_BG_COLOR: the light of the map.
        /// </summary>
        void SetEventHour(float Hour);

        float GetEventHour();

        void SetEventLight(int LightSet);

        void SetEventBackColor(Color BackColor);

        /// <summary>
        /// _SET_MPCHARA_MOTION: the motion of a piece of the map that has its own, such as the train's engine.
        /// </summary>
        void SetPieceMotion(string PartName, string PieceName, string MotionName);

        void SetEventStatusBar(bool IsShown, float Speed);

        /// <summary>
        /// _GOTO_USE_ITEM: the item board to choose an item from, StoryEventPlayer.EndItemChoice giving the answer. A wanted item is taken from the bag
        /// when it is used up.
        /// </summary>
        void OpenEventItemChoice(List<int> ListWantedItem, bool IsUsedUp);

        /// <summary>
        /// _ADD_ITEM, _SUB_ITEM, _ADD_MONEY and _GET_ITEM_NUM: the party's bag.
        /// </summary>
        /// <summary>
        /// The number of the town's map the party came from, 0 for a floor of the dungeon.
        /// </summary>
        int GetLeftMapNumber();

        /// <summary>
        /// _SOUND_ALL_STOP: everything that plays is silent.
        /// </summary>
        void StopEventSounds();

        /// <summary>
        /// _START_SEPIA: the last picture of the screen stays, in brown.
        /// </summary>
        void CaptureEventSepia(StoryEventSepia Sepia);

        void AddEventItem(int ItemNumber, int Count);

        void RemoveEventItem(int ItemNumber, int Count);

        /// <summary>
        /// _LEAVE_MONICA_ITEM_CHECK: Monica leaves, the items in her quick-use slots go back to the bag.
        /// </summary>
        void ReturnMonicaItems();

        void AddEventMoney(int Amount);

        /// <summary>
        /// _SET_CHARA_CONDITION: the conditions of a member of the party come or leave.
        /// </summary>
        void SetEventCondition(int CharacterNumber, int Condition, bool IsOn);

        int GetEventItemCount(int ItemNumber);

        int GetMoney();

        /// <summary>
        /// GetActiveEsa: the item on the Fishing Rod or on the Lure Rod, 0 without one.
        /// </summary>
        int GetRodBait(int RodNumber);

        /// <summary>
        /// _GET_NOW_PARTY_CHARA: the townsperson who goes with the party.
        /// </summary>
        int GetEventAlly();

        /// <summary>
        /// _SET_NPC_STATUS: a townsperson goes with the party.
        /// </summary>
        void SetEventAlly(int TownspersonNumber);

        /// <summary>
        /// Who lives in the house of the village the party is in, 0 for nobody.
        /// </summary>
        int GetHouseResident();

        /// <summary>
        /// Who keeps the Chinese Stand of the village, 0 for nobody.
        /// </summary>
        int GetStandResident();

        /// <summary>
        /// _IS_CLEAR_PRACTICE as the party leaves the floor: how its task went, and the number of the task's message.
        /// </summary>
        ActionFloorTask.TaskResults CheckEventTask();

        int GetEventTaskMessage();

        /// <summary>
        /// _GET_FLOOR_STATUS and _SET_FLOOR_STATUS: what the floor's seal forbids.
        /// </summary>
        int GetFloorSeals();

        void SetFloorSeals(int Seals);

        /// <summary>
        /// What the scripts of Spheda ask: the weapon in the right hand of a character, the floors won in all
        /// and the prize of a floor by the times it was won before (null without one).
        /// </summary>
        int GetHeldWeaponNumber(int CharacterNumber);

        int GetSphedaStageCount();

        GridFloorPrize GetSphedaPrize(int WinCount);

        /// <summary>
        /// _ADD_YARIKOMI_MEDAL.
        /// </summary>
        void AddEventMedal(int Count);

        /// <summary>
        /// _GET_NEAR_TBOX_POS: the treasure box a place is too near of, or null.
        /// </summary>
        ActionTreasureBox GetNearTreasureBox(Vector3 Position);

        /// <summary>
        /// _MINIMAP_DOOR_ENABLE: the mini map's door at a place opens.
        /// </summary>
        void OpenEventDoor(Vector3 Position);

        /// <summary>
        /// The dungeon's own camera in the hands of an event: the angle its eye swings to (_CTRLC_ROT_BACK), how near and far it stays
        /// (_CTRLC_MOVE_RANGE), the point it looks at in the place of the player (_SET_FCAMERA_FOLLOW) and one tick of it (_CTRLC_MOVE_CAMERA then
        /// _CTRLC_STEP), which gives the eye and the point it looks at.
        /// </summary>
        void TurnEventCamera(float Angle);

        /// <summary>
        /// _CTRLC_SET_ROTATE: the camera goes to that side at once, and where it was before the event (_GET_BEFORE_CAMERA_NEXT_POS and _REF).
        /// </summary>
        void SetEventCameraAngle(float Angle);

        Vector3 GetCameraPositionBefore();

        Vector3 GetCameraReferenceBefore();

        void SetEventCameraRange(float NearRise, float FarRise, float MinimumDistance, float MaximumDistance);

        /// <summary>
        /// _SET_FCAMERA_HEIGHT: how high over the point it looks at the eye is.
        /// </summary>
        void SetEventCameraHeight(float Height);

        void SetEventCameraFollow(Vector3 FollowPoint);

        /// <summary>
        /// _POST_TREASURE_BOX: a box with an item, in a finished room.
        /// </summary>
        void PutEventTreasureBox(Vector3 Position, float Facing, int ItemNumber, int ItemCount);

        /// <summary>
        /// _GET_MES_ETC: who lives in the maps.
        /// </summary>
        MapPersonInfo GetPersonInfo(int PersonNumber);

        void StepEventCamera(float FollowRise, out Vector3 Position, out Vector3 Reference);

        /// <summary>
        /// _GOTO_DNG and _GOTO_EDIT: the event ends on another floor, whose story starts with a program, or in a scene of the town's maps.
        /// </summary>
        void GoToEventFloor(int FloorNumber, int Program);

        /// <summary>
        /// _DNG_FLOOR_FINISH and _GOTO_DNG with the program of the dungeon's map: the event ends on the map, the party's piece on a floor.
        /// </summary>
        void GoToEventFloorMap(GridDungeon Dungeon, int LeftFloorNumber);

        /// <summary>
        /// _GET_FLOOR_INFO and _SET_FLOOR_INFO: what the party did on a floor of any dungeon.
        /// </summary>
        int GetEventFloorInfo(int DungeonNumber, int FloorNumber, ActionFloorRecord.InfoKinds Kind);

        void SetEventFloorInfo(int DungeonNumber, int FloorNumber, ActionFloorRecord.InfoKinds Kind, int Value);

        /// <summary>
        /// _DNG_GET_STAGE_ID: the dungeon, the first being 0, and _GET_NEXT_FLOOR: the floor one of the four ways on of a floor leads to.
        /// </summary>
        int GetStageNumber();

        int GetNextFloor(int FloorNumber, int Route);

        /// <summary>
        /// _LOAD_SCRIPT of a dungeon's own script: the event ends on one of its floors.
        /// </summary>
        void GoToEventDungeon(GridDungeon Dungeon, int FloorNumber, int Program);

        /// <summary>
        /// _LOAD_DUNGEON_MAP_FILE: the finished room of that name when the party is in another one, or null.
        /// </summary>
        BossRoom GetOtherBossRoom(string RoomName);

        /// <summary>
        /// _LOAD_SCRIPT after the map of a finished room: the event ends in that room of the same floor.
        /// </summary>
        void GoToEventBossRoom(BossRoom Room, int Program);

        /// <summary>
        /// _GET_FCAMERA_ANGLE: the way the dungeon's camera looks from.
        /// </summary>
        float GetEventCameraAngle();

        void GoToEventMap(int MapNumber, int EventNumber);

        /// <summary>
        /// _MAP_JUMP and _GOTO_INTERIOR: the event goes on in a map of the town.
        /// </summary>
        void GoToEventRoom(string MapName, int EventNumber);

        /// <summary>
        /// _GET_ANALYZE and _GET_DIORAMA_PERCENT: what the village has brought back of the future.
        /// </summary>
        bool IsVillageRequestMet(int Request);

        int GetVillagePercent(int VillageNumber);

        /// <summary>
        /// Something the party placed in the village can burn.
        /// </summary>
        bool CanVillageBurn();

        /// <summary>
        /// _GET_EDIT_PARTS_POS and _EOH_SYNC_EDIT_OBJ: the first part of that template placed in the village, or null.
        /// </summary>
        VillagePlacedPart GetVillagePart(string TemplateName);

        /// <summary>
        /// The _GEOSTONE_ functions: the stone of the floor, and _SET_FLOOR_INFO once it is taken.
        /// </summary>
        ActionGeoStone GetGeoStone();

        void TakeGeostone();

        /// <summary>
        /// _GOTO_EDITMODE: the village is to be built once the event is over.
        /// </summary>
        void OpenVillageEdit();

        /// <summary>
        /// _GOTO_MENU of the dungeon's map: the floor to go to, StoryEventPlayer.EndFloorChoice giving the answer.
        /// </summary>
        void OpenEventFloorChoice(int DungeonNumber);

        /// <summary>
        /// _GOTO_MENU of the world map: the event goes on only when the party stays.
        /// </summary>
        void OpenEventStationChoice();

        /// <summary>
        /// Whether the dungeon goes on after the floor.
        /// </summary>
        bool HasNextFloor();

        /// <summary>
        /// _LOAD_DUNGEON_MAP_FILE: the map of the town of that name when the party is not in it, or null, and whether it is the map of a made floor.
        /// </summary>
        TownRoom GetOtherTownRoom(string RoomName);

        bool IsFloorMap(string MapName);

        /// <summary>
        /// The number of the map the party is in (map1.cfg).
        /// </summary>
        int GetMapNumber();

        /// <summary>
        /// The ally goes back home or to the train.
        /// </summary>
        void LeaveEventAlly();

        bool IsVillageResident(int TownspersonNumber);

        /// <summary>
        /// _GOTO_MENU of the keyword: the player types a word, StoryEventPlayer.EndKeyword giving it.
        /// </summary>
        void OpenEventKeyword(string Topic);

        /// <summary>
        /// _HIT_EFFECT: the sparks of a blow.
        /// </summary>
        void AddEventHit(Vector3 Position);

        /// <summary>
        /// _GOTO_MENU of the save menu.
        /// </summary>
        void OpenEventSaveMenu();

        /// <summary>
        /// The photos and the inventions of the party, and what Donny gives for them.
        /// </summary>
        PhotoRecord GetPhotos();

        InventionTables GetInventionTables();

        DonnyPrizes GetDonnyPrizes();

        /// <summary>
        /// The fishing of the party with its tanks and its tours, and the day of its clock.
        /// </summary>
        DarkCloud2PartyFishing GetPartyFishing();

        int GetDay();

        /// <summary>
        /// The party leaves the contest or the races: the next ones are held in some days, and every fish is rested.
        /// </summary>
        void EndTour();

        /// <summary>
        /// _GOTO_MENU of the fish to weigh and of the fish that races, whose answers the fishing's scripts read.
        /// </summary>
        void OpenEventWeighChoice();

        void OpenEventRaceFishChoice();

        /// <summary>
        /// _GOTO_MENU of the title's Free Race: its fish and those of the next race.
        /// </summary>
        void OpenEventFreeRaceMenu();

        /// <summary>
        /// _GOTO_SUBGAME of the fish race, whose end starts the room's closing program.
        /// </summary>
        void StartFishRace();

        /// <summary>
        /// _GOTO_SUBGAME of the train's shooting game, whose end starts the tunnel's next event.
        /// </summary>
        void StartTrainBattle();

        /// <summary>
        /// _GOTO_MENU of the nine holes of Spheda: their menu, and the score card.
        /// </summary>
        void OpenEventSphedaMenu();

        void OpenEventSphedaCard();

        /// <summary>
        /// _LOAD_SCRIPT of the next hole.
        /// </summary>
        void GoToEventSphedaHole(SphedaHole NewHole);

        /// <summary>
        /// _GOTO_MENU of a shop.
        /// </summary>
        void OpenEventShop(int ShopNumber);

        /// <summary>
        /// AllWeaponRepair: the ridepod's arms and energy pack are as new.
        /// </summary>
        void RepairRidepod();

        /// <summary>
        /// Whether Monica can take the form of that monster.
        /// </summary>
        bool HasMonsterForm(int MonsterNumber);

        /// <summary>
        /// _GET_PARTY_CHARA_MES_NO's second answer: how many things a townsperson offers at home besides the three of everyone.
        /// </summary>
        int GetTownspersonServiceCount(int TownspersonNumber);

        /// <summary>
        /// _LOAD_CHARA_NPC: the pack of a townsperson who goes with the party, or of the same one as they sit in the train, or an empty path.
        /// </summary>
        string GetTownspersonPackPath(int TownspersonNumber, bool IsInTrain);
    }
}
