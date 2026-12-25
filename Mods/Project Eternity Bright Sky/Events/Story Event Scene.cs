using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a story event moves and shows: its characters, the objects it holds by a number (CEohMother), what each of them does by itself
    /// (_OBJS_), its camera (_CMRS_), its pictures (_SPRITE_), its fade and the mouth of the one who speaks (_PAKU_).
    /// </summary>
    public class StoryEventScene
    {
        /// <summary>
        /// EOH_NUM and EVENT_OBJECT_SEQ_NUM: what a script asks of a handle or a sequence past these does nothing, such as most of the army of golems'.
        /// </summary>
        private const int HandleCount = 32;
        private const int SequenceCount = 32;
        /// <summary>
        /// _SPRITE_SET_ALPHAB's way of adding a picture to what is behind it.
        /// </summary>
        private const int AdditiveBlend = 2;

        private const int SpriteCount = 48;
        /// <summary>
        /// The heights a script gives a sprite that covers the whole screen, which the game makes higher.
        /// </summary>
        private const float EventScreenHeight = 416f;
        private const float EventFrameHeight = 448f;
        private const float EventScreenMargin = 64f;

        /// <summary>
        /// The forms of _CHK_INTERSECTION_POINT: whether something is hit, then with its place, then with the way a ball rebounds.
        /// </summary>
        private const int HitArguments = 9;
        private const int PointHitArguments = 12;
        private const int ReboundHitArguments = 15;
        private const int PointArgument = 8;
        private const int ReboundArgument = 11;
        private const int NoHit = -1;

        private const int NoHandle = -1;
        private const int NoCharacter = -1;
        public const int PartyCharacter = 0;
        private const int MainWeaponCharacter = 1;
        private const int SubWeaponCharacter = 2;
        private const int PictureCount = 8;

        /// <summary>
        /// _EOH_SET_MOTION has none of _SET_MOTION's reset.
        /// </summary>
        private const int HandleMotionArguments = 4;

        /// <summary>
        /// _TRG_PAKU_MOTION: the speaking motion, the resting one once the first is over, or the resting one at once.
        /// </summary>
        private const int MouthSpeak = 0;
        private const int MouthRestAfter = 1;

        /// <summary>
        /// The parts of the models that hold the stones.
        /// </summary>
        private const string StoneNode = "atoramiria";
        private const string StoneStringNode = "himo";
        private const string RidepodStoneNode = "atora";

        public readonly StoryEventCamera Camera;
        public readonly StoryEventFade Fade;
        public readonly StoryEventSpheda Spheda;
        public readonly StoryEventRain Rain;
        private const string HatNode = "hat";
        private StoryEventSpriteMesh SpriteMesh;

        /// <summary>
        /// _SET_PROJECTION: the scale of the event's camera. SetRenderInfo keeps the last one when a script asks for none.
        /// </summary>
        public float ProjectionScale;
        private float ScriptProjection;

        /// <summary>
        /// _CHANGE_DIR and _SET_CURRENT_DIR: the folder the scene's files are named from.
        /// </summary>
        public string CurrentFolder;

        /// <summary>
        /// _SET_WORLD_COORD.
        /// </summary>
        public readonly StoryEventOrigin Origin;

        private readonly IStoryEventStage Stage;
        private readonly Dictionary<int, StoryEventObject> DicObjectByCharacter;

        /// <summary>
        /// The weapons of the dungeon's own character. It keeps them with the motions _LOAD_MOTION gives it, for which the event makes it anew.
        /// </summary>
        private readonly StoryEventHeldWeapon MainWeapon;
        private readonly StoryEventHeldWeapon SubWeapon;
        private bool IsPartyCostumeArmed;

        /// <summary>
        /// The characters that draw themselves, by their numbers; the party's own is drawn by the dungeon.
        /// </summary>
        private readonly Dictionary<int, StoryEventCharacter> DicCharacterByNumber;

        /// <summary>
        /// The characters of a scene of the scene editor, drawn in place of the script's own while it plays; null without one.
        /// </summary>
        public List<StoryEventCharacter> ListEditedCharacter;

        /// <summary>
        /// Who the effects of such a scene know by a number, as a character or as a handle.
        /// </summary>
        public readonly Dictionary<int, StoryEventObject> DicEditedCharacter;
        public readonly Dictionary<int, StoryEventObject> DicEditedHandle;

        /// <summary>
        /// The packs the characters came from, for _COPY_CHARA.
        /// </summary>
        private readonly Dictionary<int, string> DicPackPathByCharacter;

        /// <summary>
        /// The party members who wear an event's costume: who each character of the event is, the motions it was given (_LOAD_MOTION) and the ones whose
        /// model waits for the last of them.
        /// </summary>
        private readonly Dictionary<int, int> DicMemberByCharacter;
        private readonly Dictionary<int, List<string>> DicMotionPackByCharacter;
        private readonly List<int> ListWaitingCostume;
        private readonly StoryEventObject[] ArrayHandle;
        private readonly StoryEventSequence[] ArraySequence;
        private readonly int[] ArraySequenceHandle;
        private readonly StoryEventSprite[] ArraySprite;
        private readonly StoryEventPicture[] ArrayPicture;

        private int MouthHandle;
        private string MouthAnimation;
        private string MouthRestAnimation;
        private int MouthMotionHandle;
        private string MouthMotion;
        private int MouthMotionFlags;
        private string MouthRestMotion;
        private int MouthRestMotionFlags;

        private const int StatusNoShadow = 1 << 3;
        private const int StatusNoModel = 1 << 9;

        public StoryEventScene(IStoryEventStage Stage)
        {
            this.Stage = Stage;
            Origin = new StoryEventOrigin();
            Camera = new StoryEventCamera();
            Fade = new StoryEventFade();
            Spheda = new StoryEventSpheda(Stage);
            Rain = new StoryEventRain();
            DicEditedCharacter = new Dictionary<int, StoryEventObject>();
            DicEditedHandle = new Dictionary<int, StoryEventObject>();
            DicObjectByCharacter = new Dictionary<int, StoryEventObject>();
            MainWeapon = new StoryEventHeldWeapon();
            SubWeapon = new StoryEventHeldWeapon();
            IsPartyCostumeArmed = false;
            DicCharacterByNumber = new Dictionary<int, StoryEventCharacter>();
            DicPackPathByCharacter = new Dictionary<int, string>();
            DicMemberByCharacter = new Dictionary<int, int>();
            DicMotionPackByCharacter = new Dictionary<int, List<string>>();
            ListWaitingCostume = new List<int>();
            ArrayHandle = new StoryEventObject[HandleCount];
            ArraySequence = new StoryEventSequence[SequenceCount];
            ArraySequenceHandle = new int[SequenceCount];
            for (int S = 0; S < SequenceCount; ++S)
            {
                ArraySequence[S] = new StoryEventSequence();
                ArraySequenceHandle[S] = NoHandle;
            }

            ArraySprite = new StoryEventSprite[SpriteCount];
            for (int S = 0; S < SpriteCount; ++S)
            {
                ArraySprite[S] = new StoryEventSprite();
            }

            ArrayPicture = new StoryEventPicture[PictureCount];
            for (int P = 0; P < PictureCount; ++P)
            {
                ArrayPicture[P] = new StoryEventPicture();
            }

            ResetProjection();
            CurrentFolder = string.Empty;
            ResetMouthAnimation();
            ResetMouthMotion();
        }

        /// <summary>
        /// Whether the dungeon's own character is seen: an event that dresses Max takes his place with its own.
        /// </summary>
        public bool IsPartyCharacterShown
        {
            get
            {
                StoryEventObject Leader;
                return ListEditedCharacter == null && !DicCharacterByNumber.ContainsKey(PartyCharacter) && DicObjectByCharacter.TryGetValue(PartyCharacter, out Leader) && Leader.IsActive
                    && Leader.IsShown;
            }
        }

        public bool IsMainWeaponShown
        {
            get
            {
                return MainWeapon.IsShown;
            }
        }

        public bool IsSubWeaponShown
        {
            get
            {
                return SubWeapon.IsShown;
            }
        }

        /// <summary>
        /// The dungeon's own character made anew by the event, its weapons in its hands, or null.
        /// </summary>
        public StoryEventObject GetArmedCostume()
        {
            StoryEventObject Leader = GetCharacter(PartyCharacter);
            if (!IsPartyCostumeArmed || Leader == null || !Leader.IsActive || !Leader.IsShown || !DicCharacterByNumber.ContainsKey(PartyCharacter))
            {
                return null;
            }

            return Leader;
        }

        private void ShowWeapons()
        {
            MainWeapon.SetShown(true);
            SubWeapon.SetShown(true);
        }

        /// <summary>
        /// The character _EOH_SYNC_CHARA takes: 1 and 2 are the weapons until the event has a character of that number.
        /// </summary>
        private StoryEventObject GetHandledCharacter(int CharacterNumber)
        {
            if (!DicObjectByCharacter.ContainsKey(CharacterNumber))
            {
                if (CharacterNumber == MainWeaponCharacter)
                {
                    return MainWeapon;
                }

                if (CharacterNumber == SubWeaponCharacter)
                {
                    return SubWeapon;
                }
            }

            return GetCharacter(CharacterNumber);
        }

        /// <summary>
        /// EdEventFinish: no order left, no picture and nobody speaking. The characters stay until the script deletes them.
        /// </summary>
        public void ClearOrders()
        {
            for (int S = 0; S < SequenceCount; ++S)
            {
                ArraySequence[S].Clear();
                ArraySequenceHandle[S] = NoHandle;
            }

            for (int S = 0; S < SpriteCount; ++S)
            {
                ClearSprite(S);
            }

            for (int P = 0; P < PictureCount; ++P)
            {
                ArrayPicture[P] = new StoryEventPicture();
            }

            Camera.Clear();
            Spheda.ClearTrail();
            ResetMouthAnimation();
            ResetMouthMotion();
        }

        /// <summary>
        /// Every character of the event leaves, and the dungeon's own is the leader again.
        /// </summary>
        public void ClearCharacters()
        {
            foreach (StoryEventCharacter ActiveCharacter in DicCharacterByNumber.Values)
            {
                ActiveCharacter.Dispose();
            }

            DicCharacterByNumber.Clear();
            DicObjectByCharacter.Clear();
            DicPackPathByCharacter.Clear();
            Spheda.Clear();
            Rain.SetFalling(false, Vector3.Zero, Vector3.Zero);
            ClearCostumes();
            ShowWeapons();
            CurrentFolder = string.Empty;
            for (int H = 0; H < HandleCount; ++H)
            {
                ArrayHandle[H] = null;
            }

            SetCharacter(PartyCharacter, Stage.CreatePartyCharacter());
        }

        /// <summary>
        /// The event is over but its characters stay where they are, as those of the town's maps do: nothing holds them any more, and the party's leader is
        /// himself again.
        /// </summary>
        public void ClearHandles()
        {
            BuildCostumes();
            RestorePartyCharacter();
            ShowWeapons();
            StoryEventObject Leader = GetCharacter(PartyCharacter);
            Leader.IsActive = true;
            Leader.IsShown = true;
            for (int H = 0; H < HandleCount; ++H)
            {
                ArrayHandle[H] = null;
            }
        }

        /// <summary>
        /// An event starts with the projection of the floor.
        /// </summary>
        public void ResetProjection()
        {
            ProjectionScale = GridFloorCamera.ProjectionScale;
            ScriptProjection = ProjectionScale;
        }

        /// <summary>
        /// The characters left in the map between its events, once a tick.
        /// </summary>
        public void StepCharacters(ActionSounds Sounds)
        {
            foreach (StoryEventCharacter ActiveCharacter in DicCharacterByNumber.Values)
            {
                ActiveCharacter.Step(Sounds);
            }
        }

        /// <summary>
        /// The camera in the map: the scene's script counts it from the scene's own place.
        /// </summary>
        public Vector3 GetCameraPosition()
        {
            return Origin.GetWorldPosition(Camera.Position);
        }

        public Vector3 GetCameraReference()
        {
            return Origin.GetWorldPosition(Camera.Reference);
        }

        public void SetCamera(Vector3 WorldPosition, Vector3 WorldReference)
        {
            Camera.Position = Origin.GetScenePosition(WorldPosition);
            Camera.Reference = Origin.GetScenePosition(WorldReference);
        }

        private void ResetMouthAnimation()
        {
            MouthHandle = NoHandle;
            MouthAnimation = string.Empty;
            MouthRestAnimation = string.Empty;
        }

        private void ResetMouthMotion()
        {
            MouthMotionHandle = NoHandle;
            MouthMotion = string.Empty;
            MouthMotionFlags = 0;
            MouthRestMotion = string.Empty;
            MouthRestMotionFlags = 0;
        }

        private void ClearSprite(int SpriteNumber)
        {
            StoryEventSprite OldSprite = ArraySprite[SpriteNumber];
            ArraySprite[SpriteNumber] = new StoryEventSprite();
            ReplaceHandles(OldSprite, ArraySprite[SpriteNumber]);
        }

        public StoryEventObject GetHandle(int HandleNumber)
        {
            StoryEventObject EditedObject;
            if (DicEditedHandle.TryGetValue(HandleNumber, out EditedObject))
            {
                return EditedObject;
            }

            if (HandleNumber < 0 || HandleNumber >= HandleCount)
            {
                return null;
            }

            return ArrayHandle[HandleNumber];
        }

        private void SetHandle(int HandleNumber, StoryEventObject NewObject)
        {
            if (HandleNumber >= HandleCount)
            {
                return;
            }

            if (ArrayHandle[HandleNumber] != null)
            {
                ArrayHandle[HandleNumber].Place();
            }

            ArrayHandle[HandleNumber] = NewObject;
            for (int S = 0; S < SequenceCount; ++S)
            {
                if (ArraySequenceHandle[S] == HandleNumber)
                {
                    ArraySequence[S].Target = NewObject;
                }
            }
        }

        private void ReplaceHandles(StoryEventObject OldObject, StoryEventObject NewObject)
        {
            for (int H = 0; H < HandleCount; ++H)
            {
                if (OldObject != null && ArrayHandle[H] == OldObject)
                {
                    SetHandle(H, NewObject);
                }
            }
        }

        /// <summary>
        /// _SET_STATUS on a character: the bits (SCENE_CHARA_STATUS) that decide whether its shadow and its model are drawn. The others name draw
        /// distances, which the scene does not have.
        /// </summary>
        public void SetCharacterStatus(int CharacterNumber, int Bits, bool IsSet)
        {
            StoryEventObject ActiveCharacter = GetCharacter(CharacterNumber);
            if (ActiveCharacter == null)
            {
                return;
            }

            if ((Bits & StatusNoShadow) != 0)
            {
                ActiveCharacter.SetShadow(!IsSet);
            }

            if ((Bits & StatusNoModel) != 0)
            {
                ActiveCharacter.SetModelShown(!IsSet);
            }
        }

        /// <summary>
        /// AtraMiriaOnOff: the stone Max wears on its string, Monica's or the ridepod's.
        /// </summary>
        private static void ShowAtlamillia(int UnitNumber, StoryEventObject Wearer, bool IsWorn)
        {
            if (Wearer == null)
            {
                return;
            }

            if (UnitNumber == ActionCharacter.CharacterRidepod)
            {
                Wearer.SetNodeShown(RidepodStoneNode, IsWorn);
                return;
            }

            Wearer.SetNodeShown(StoneNode, IsWorn);
            if (UnitNumber == ActionCharacter.CharacterMax)
            {
                Wearer.SetNodeShown(StoneStringNode, IsWorn);
            }
        }

        public StoryEventObject GetCharacter(int CharacterNumber)
        {
            StoryEventObject EditedCharacter;
            if (DicEditedCharacter.TryGetValue(CharacterNumber, out EditedCharacter))
            {
                return EditedCharacter;
            }

            if (ListWaitingCostume.Contains(CharacterNumber))
            {
                BuildCostume(CharacterNumber);
            }

            StoryEventObject FoundCharacter;
            if (DicObjectByCharacter.TryGetValue(CharacterNumber, out FoundCharacter))
            {
                return FoundCharacter;
            }

            return null;
        }

        /// <summary>
        /// A character takes a number: whatever held the one before it holds the new one, which stands in its place.
        /// </summary>
        private void SetCharacter(int CharacterNumber, StoryEventObject NewCharacter)
        {
            StoryEventObject OldCharacter = GetCharacter(CharacterNumber);
            if (OldCharacter != null)
            {
                NewCharacter.SetPosition(OldCharacter.GetPosition());
                NewCharacter.SetRotation(OldCharacter.GetRotation());
                NewCharacter.IsActive = OldCharacter.IsActive;
                NewCharacter.IsShown = OldCharacter.IsShown;
                ReplaceHandles(OldCharacter, NewCharacter);
                foreach (StoryEventCharacter HeldCharacter in DicCharacterByNumber.Values)
                {
                    HeldCharacter.ReplaceParent(OldCharacter, NewCharacter);
                }
            }

            RemoveModel(CharacterNumber);
            NewCharacter.Origin = Origin;
            DicObjectByCharacter[CharacterNumber] = NewCharacter;
        }

        /// <summary>
        /// A monster of the floor under a number of its own (monster_talk's first value).
        /// </summary>
        public void AddMonster(int CharacterNumber, ActionMonster Talker)
        {
            SetCharacter(CharacterNumber, new StoryEventMonster(Talker));
        }

        private void RemoveModel(int CharacterNumber)
        {
            StoryEventCharacter OldModel;
            if (DicCharacterByNumber.TryGetValue(CharacterNumber, out OldModel))
            {
                OldModel.Dispose();
                DicCharacterByNumber.Remove(CharacterNumber);
            }
        }

        /// <summary>
        /// The dungeon's own character leads again, where the event's one stood (_DEL_EXT_MOTION, _DNG_SETUP_MAIN_UNIT).
        /// </summary>
        public void RestorePartyCharacter()
        {
            RemoveCostume(PartyCharacter);
            SetCharacter(PartyCharacter, Stage.CreatePartyCharacter());
        }

        private void LoadCharacter(int CharacterNumber, StoryEventCharacter NewCharacter)
        {
            if (NewCharacter == null)
            {
                return;
            }

            SetCharacter(CharacterNumber, NewCharacter);
            DicCharacterByNumber.Add(CharacterNumber, NewCharacter);
        }

        /// <summary>
        /// _LOAD_CHARA, or _COPY_CHARA with the pack of another character.
        /// </summary>
        public void LoadPack(int CharacterNumber, string PackPath)
        {
            LoadCharacter(CharacterNumber, Stage.LoadEventCharacter(PackPath));
            if (CharacterNumber == PartyCharacter)
            {
                IsPartyCostumeArmed = false;
            }

            DicPackPathByCharacter[CharacterNumber] = PackPath;
        }

        private void ClearCostumes()
        {
            DicMemberByCharacter.Clear();
            DicMotionPackByCharacter.Clear();
            ListWaitingCostume.Clear();
            IsPartyCostumeArmed = false;
        }

        private void RemoveCostume(int CharacterNumber)
        {
            DicMemberByCharacter.Remove(CharacterNumber);
            DicMotionPackByCharacter.Remove(CharacterNumber);
            ListWaitingCostume.Remove(CharacterNumber);
            if (CharacterNumber == PartyCharacter)
            {
                IsPartyCostumeArmed = false;
            }
        }

        /// <summary>
        /// _LOAD_CHARA of a party member's own pack: its model is made once the event uses it, with the motions it was given until then.
        /// </summary>
        private void AddCostume(int CharacterNumber, int MemberNumber)
        {
            ListWaitingCostume.Remove(CharacterNumber);
            ListWaitingCostume.Add(CharacterNumber);
            DicMemberByCharacter[CharacterNumber] = MemberNumber;
            DicMotionPackByCharacter[CharacterNumber] = new List<string>();
            if (CharacterNumber == PartyCharacter)
            {
                IsPartyCostumeArmed = false;
            }
        }

        /// <summary>
        /// _LOAD_MOTION: the motions of a pack after the ones the costume has; its model is made once the event uses it.
        /// </summary>
        public void AddMotionPack(int CharacterNumber, string PackPath)
        {
            if (CharacterNumber == PartyCharacter && !DicMemberByCharacter.ContainsKey(PartyCharacter))
            {
                AddCostume(PartyCharacter, Stage.GetPlayer().Character.Number);
                IsPartyCostumeArmed = true;
            }

            List<string> ListPackPath;
            if (DicMotionPackByCharacter.TryGetValue(CharacterNumber, out ListPackPath))
            {
                ListPackPath.Add(PackPath);
                ListWaitingCostume.Remove(CharacterNumber);
                ListWaitingCostume.Add(CharacterNumber);
                return;
            }

            string CharacterPackPath;
            if (DicPackPathByCharacter.TryGetValue(CharacterNumber, out CharacterPackPath))
            {
                LoadCharacter(CharacterNumber, Stage.LoadEventCharacterMotions(CharacterPackPath, PackPath));
            }
        }

        private void BuildCostume(int CharacterNumber)
        {
            ListWaitingCostume.Remove(CharacterNumber);
            LoadCharacter(CharacterNumber, Stage.LoadEventCostume(DicMemberByCharacter[CharacterNumber], DicMotionPackByCharacter[CharacterNumber]));
        }

        private void BuildCostumes()
        {
            while (ListWaitingCostume.Count > 0)
            {
                BuildCostume(ListWaitingCostume[0]);
            }
        }

        /// <summary>
        /// The melee weapon a party member holds (part 0) or the second one, as a character of the event in another's hand.
        /// </summary>
        private void LoadHeldWeapon(int MemberNumber, int Part, int HolderNumber, int WeaponNumber)
        {
            string WeaponPackPath = Stage.GetHeldWeaponPackPath(MemberNumber, Part);
            StoryEventObject Holder = GetCharacter(HolderNumber);
            if (WeaponPackPath == string.Empty || Holder == null)
            {
                return;
            }

            LoadPack(WeaponNumber, WeaponPackPath);
            StoryEventObject HeldWeapon = GetCharacter(WeaponNumber);
            if (HeldWeapon != null)
            {
                HeldWeapon.SetParent(Holder, BrightSky2Content.GetWeaponNode(MemberNumber, Part));
            }
        }

        private void CopyCharacter(int SourceNumber, int CopyNumber)
        {
            string PackPath;
            if (!DicPackPathByCharacter.TryGetValue(SourceNumber, out PackPath))
            {
                return;
            }

            DeleteCharacter(CopyNumber);
            LoadPack(CopyNumber, PackPath);
            StoryEventObject Source = GetCharacter(SourceNumber);
            StoryEventObject Copy = GetCharacter(CopyNumber);
            if (Source != null && Copy != null)
            {
                Copy.SetPosition(Source.GetPosition());
                Copy.SetRotation(Source.GetRotation());
                Copy.Scale = Source.Scale;
            }
        }

        /// <summary>
        /// _DELETE_CHARA.
        /// </summary>
        public void DeleteCharacter(int CharacterNumber)
        {
            if (CharacterNumber == PartyCharacter)
            {
                return;
            }

            ListWaitingCostume.Remove(CharacterNumber);
            ReplaceHandles(GetCharacter(CharacterNumber), null);
            RemoveCostume(CharacterNumber);
            RemoveModel(CharacterNumber);
            DicObjectByCharacter.Remove(CharacterNumber);
        }

        /// <summary>
        /// EdEventStep, once a tick after the script: the objects, then the camera, then the characters' own steps.
        /// </summary>
        public void Step(ActionSounds Sounds)
        {
            BuildCostumes();
            for (int S = 0; S < SequenceCount; ++S)
            {
                ArraySequence[S].Step(Stage.GetFloor(), Sounds);
            }

            for (int P = 0; P < PictureCount; ++P)
            {
                ArrayPicture[P].Step();
            }

            Spheda.Step();
            Camera.Step(Fade);
            StepRain(GetCameraPosition(), GetCameraReference());
            for (int H = 0; H < HandleCount; ++H)
            {
                if (ArrayHandle[H] != null && !DicObjectByCharacter.ContainsValue(ArrayHandle[H]))
                {
                    ArrayHandle[H].Step(Sounds);
                }
            }

            foreach (StoryEventObject ActiveCharacter in DicObjectByCharacter.Values)
            {
                ActiveCharacter.Step(Sounds);
            }

            Fade.Step();
        }

        private List<StoryEventCharacter> GetDrawnCharacters()
        {
            if (ListEditedCharacter != null)
            {
                return ListEditedCharacter;
            }

            return new List<StoryEventCharacter>(DicCharacterByNumber.Values);
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            foreach (StoryEventCharacter ActiveCharacter in GetDrawnCharacters())
            {
                if (ActiveCharacter.IsOutOfView)
                {
                    continue;
                }

                Stage.GetFloor().Lights.LightCharacter(Lighting, ActiveCharacter.GetDrawnWorld().Translation, true);
                ActiveCharacter.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
            }

            Spheda.Draw(g, View, Projection);
            Rain.Draw(g, View, Projection);
            DrawWorldSprites(g, View, Projection);
        }

        public void StepRain(Vector3 CameraPosition, Vector3 CameraReference)
        {
            StoryEventObject RainedCharacter = GetCharacter(Rain.GetCharacter());
            Vector3 HatPosition = Vector3.Zero;
            if (RainedCharacter != null)
            {
                HatPosition = RainedCharacter.GetNodeWorld(HatNode).Translation;
            }

            Rain.Step(CameraPosition, CameraReference, RainedCharacter != null, HatPosition);
        }

        /// <summary>
        /// The pictures that stand in the map.
        /// </summary>
        private void DrawWorldSprites(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            bool HasWorldSprite = false;
            foreach (StoryEventSprite ActiveSprite in ArraySprite)
            {
                HasWorldSprite |= ActiveSprite.IsShown && ActiveSprite.IsInWorld;
            }

            if (!HasWorldSprite)
            {
                return;
            }

            BeginWorldSprites(g, View, Projection);
            foreach (StoryEventSprite ActiveSprite in ArraySprite)
            {
                ActiveSprite.DrawInWorld(SpriteMesh);
            }

            SpriteMesh.End();
        }

        private void BeginWorldSprites(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            if (SpriteMesh == null)
            {
                SpriteMesh = new StoryEventSpriteMesh(g);
            }

            SpriteMesh.Begin(View, Projection);
        }

        /// <summary>
        /// The shots left over the ball of Spheda while the party walks.
        /// </summary>
        public void DrawSphedaCounter(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            Texture2D Picture = GetSphedaPicture();
            if (Picture == null)
            {
                return;
            }

            BeginWorldSprites(g, View, Projection);
            Spheda.DrawCounter(SpriteMesh, Picture);
            SpriteMesh.End();
        }

        public Texture2D GetSphedaPicture()
        {
            return Stage.LoadEventPicture(BrightSky2Content.SphedaPicture);
        }

        /// <summary>
        /// func_12034: the ball of both colours, only one of them being there, and the distortion with its light.
        /// </summary>
        public void PlaceSpheda()
        {
            string PinName = "bgool";
            if (Spheda.PinColor == StoryEventSpheda.Red)
            {
                PinName = "rgool";
            }

            LoadSphedaCharacter(StoryEventSpheda.BlueBallCharacter, "bball", Spheda.BallPosition, Spheda.BallColor == StoryEventSpheda.Blue);
            LoadSphedaCharacter(StoryEventSpheda.RedBallCharacter, "rball", Spheda.BallPosition, Spheda.BallColor == StoryEventSpheda.Red);
            LoadSphedaCharacter(StoryEventSpheda.PinCharacter, PinName, Spheda.PinPosition, true);
            LoadSphedaCharacter(StoryEventSpheda.PinLightCharacter, PinName + "2", Spheda.PinPosition, true);
        }

        private void LoadSphedaCharacter(int CharacterNumber, string PackName, Vector3 Position, bool IsActive)
        {
            LoadPack(CharacterNumber, BrightSky2Content.SphedaFolder + PackName + ".chr");
            StoryEventObject LoadedCharacter = GetCharacter(CharacterNumber);
            if (LoadedCharacter != null)
            {
                LoadedCharacter.SetPosition(Position);
                LoadedCharacter.IsActive = IsActive;
                LoadedCharacter.IsShown = true;
            }
        }

        public void SetOutOfView(int CharacterNumber, bool IsOutOfView)
        {
            StoryEventCharacter SeenCharacter;
            if (DicCharacterByNumber.TryGetValue(CharacterNumber, out SeenCharacter))
            {
                SeenCharacter.IsOutOfView = IsOutOfView;
            }
        }

        public void AddShadows(DungeonShadows Shadows, Vector3 Direction)
        {
            foreach (StoryEventCharacter ActiveCharacter in GetDrawnCharacters())
            {
                if (ActiveCharacter.IsCastingShadow && !ActiveCharacter.IsOutOfView)
                {
                    ActiveCharacter.PoseShadow();
                    Shadows.AddCaster(ActiveCharacter.Shadow, ActiveCharacter.GetDrawnWorld().Translation.Y - StoryEventCharacter.ShadowDrop, Direction);
                }
            }
        }

        /// <summary>
        /// The pictures over the scene, under its fade.
        /// </summary>
        public void DrawSprites(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            Interface.Begin(g, false);
            for (int S = 0; S < SpriteCount; ++S)
            {
                ArraySprite[S].Draw(g, Interface);
            }

            for (int P = 0; P < PictureCount; ++P)
            {
                ArrayPicture[P].Draw(g, Interface);
            }

            g.End();
        }

        private static StoryEventNode CreateVectorNode(StoryEventNode.NodeKinds NodeKind, Vector3 Value, int TickCount)
        {
            StoryEventNode NewNode = new StoryEventNode(NodeKind);
            NewNode.Value = new Vector4(Value, 0f);
            NewNode.TickCount = TickCount;
            return NewNode;
        }

        private static Vector3 GetVector(MonsterScriptMachine Machine, int Index)
        {
            return new Vector3(Machine.GetFloat(Index), Machine.GetFloat(Index + 1), Machine.GetFloat(Index + 2));
        }

        /// <summary>
        /// The colour a fade goes through, black without one.
        /// </summary>
        public static Vector3 GetFadeTint(MonsterScriptMachine Machine, int Index, int ArgumentCount)
        {
            if (ArgumentCount < 4)
            {
                return Vector3.Zero;
            }

            return GetVector(Machine, Index + 1);
        }

        /// <summary>
        /// The functions of the event table that act on the scene. False for the others.
        /// </summary>
        public bool CallFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            return CallCharacterFunction(Machine, Function, A, ArgumentCount) || CallHandleFunction(Machine, Function, A, ArgumentCount)
                || CallCameraFunction(Machine, Function, A, ArgumentCount) || CallSequenceFunction(Machine, Function, A, ArgumentCount)
                || CallSpriteFunction(Machine, Function, A, ArgumentCount) || CallPictureFunction(Machine, Function, A)
                || Spheda.CallFunction(Machine, Function, A, ArgumentCount);
        }

        private bool CallCharacterFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            StoryEventObject ActiveCharacter;
            switch (Function)
            {
                case 9: // _LOAD_CHARA(stack, pack, member, character)
                    string LoadedPath = CurrentFolder + Machine.GetString(A + 1);
                    if (LoadedPath == BrightSky2Content.MaxEventPath || LoadedPath == BrightSky2Content.MaxFaceEventPath)
                    {
                        AddCostume(Machine.GetInteger(A + 3), ActionCharacter.CharacterMax);
                    }
                    else if (LoadedPath == BrightSky2Content.MonicaEventPath || LoadedPath == BrightSky2Content.MonicaCastlePath)
                    {
                        AddCostume(Machine.GetInteger(A + 3), ActionCharacter.CharacterMonica);
                    }
                    else
                    {
                        LoadPack(Machine.GetInteger(A + 3), LoadedPath);
                    }

                    return true;

                case 568: // _GET_CHARA_ID(character, &index): the characters are known by their number here
                    int FoundCharacter = NoCharacter;
                    if (GetCharacter(Machine.GetInteger(A)) != null)
                    {
                        FoundCharacter = Machine.GetInteger(A);
                    }

                    Machine.SetInteger(A + 1, FoundCharacter);
                    return true;

                case 65: // _LOAD_CHARA_NPC(kind, stack, townsperson, character)
                    string TownspersonPath = Stage.GetTownspersonPackPath(Machine.GetInteger(A + 2), Machine.GetInteger(A) != 0);
                    if (TownspersonPath != string.Empty)
                    {
                        LoadPack(Machine.GetInteger(A + 3), TownspersonPath);
                    }

                    return true;

                case 511: // _LOAD_EQUIP(stack, member, part, info, character[, number]): the event's models have their clothes on, a weapon goes in the hand
                    if (ArgumentCount > 5)
                    {
                        LoadHeldWeapon(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), Machine.GetInteger(A + 4), Machine.GetInteger(A + 5));
                    }

                    return true;

                case 21: // _SET_RAIN(on)
                    Rain.SetFalling(Machine.GetInteger(A) != 0, GetCameraPosition(), GetCameraReference());
                    return true;

                case 98: // _SET_RAIN_CHARA_NO(character)
                    Rain.SetCharacter(Machine.GetInteger(A));
                    return true;

                case 30: // _LOAD_ITEM(stack, item, member, character)
                    LoadPack(Machine.GetInteger(A + 3), Stage.GetItemPackPath(Machine.GetInteger(A + 1)));
                    return true;

                case 89: // _COPY_CHARA(stack, source, copy)
                    CopyCharacter(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2));
                    return true;

                case 17: // _SET_CURRENT_DIR(folder)
                case 1081: // _CHANGE_DIR(folder)
                    CurrentFolder = Machine.GetString(A);
                    return true;

                case 19: // _LOAD_MOTION(stack, pack, member, character): the party's own models have the dungeons' already
                    string MotionPackPath = CurrentFolder + Machine.GetString(A + 1);
                    if (!BrightSky2Content.IsPartyMotionPack(MotionPackPath) && StoryEventPack.IsOnDisc(MotionPackPath))
                    {
                        AddMotionPack(Machine.GetInteger(A + 3), MotionPackPath);
                    }

                    return true;

                case 22: // _DEL_EXT_MOTION(character)
                    if (Machine.GetInteger(A) == PartyCharacter && DicMemberByCharacter.ContainsKey(PartyCharacter))
                    {
                        RestorePartyCharacter();
                    }

                    return true;

                case 18: // _DELETE_CHARA(character)
                    DeleteCharacter(Machine.GetInteger(A));
                    return true;

                case 10: // _CHARA_ACTIVE(character) puts it in the scene, (on, character) also takes it out
                    int ActivatedNumber = Machine.GetInteger(A);
                    bool IsActivated = true;
                    if (ArgumentCount > 1)
                    {
                        IsActivated = Machine.GetInteger(A) != 0;
                        ActivatedNumber = Machine.GetInteger(A + 1);
                    }

                    ActiveCharacter = GetCharacter(ActivatedNumber);
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.IsActive = IsActivated;
                    }

                    return true;

                case 100: // _GET_CHARA_POS(character, &x, &y, &z): on the map, whatever _SET_WORLD_COORD says
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        SetVector(Machine, A + 1, ActiveCharacter.GetPosition());
                    }

                    return true;

                case 103: // _SET_CHARA_POS(character, x, y, z)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.SetPosition(GetVector(Machine, A + 1));
                    }

                    return true;

                case 104: // _SET_CHARA_ROT(character, x, y, z)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        Vector3 Rotation = GetVector(Machine, A + 1);
                        ActiveCharacter.SetRotation(new Vector3(MathHelper.WrapAngle(Rotation.X), MathHelper.WrapAngle(Rotation.Y),
                            MathHelper.WrapAngle(Rotation.Z)));
                    }

                    return true;

                case 1020: // _ADD_CHARA_ROT(character, x, y, z)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        Vector3 TurnedRotation = ActiveCharacter.GetRotation() + GetVector(Machine, A + 1);
                        ActiveCharacter.SetRotation(new Vector3(MathHelper.WrapAngle(TurnedRotation.X), MathHelper.WrapAngle(TurnedRotation.Y),
                            MathHelper.WrapAngle(TurnedRotation.Z)));
                    }

                    return true;

                case 105: // _GET_CHARA_ROT(character, &x, &y, &z)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        SetVector(Machine, A + 1, ActiveCharacter.GetRotation());
                    }

                    return true;

                case 106: // _SET_MOTION(character, motion, flags, step, reset)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        SetCharacterMotion(ActiveCharacter, Machine, A, ArgumentCount);
                    }

                    return true;

                case 108: // _SET_TEX_ANIM(character, on, name)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        StoryEventSequence.SetTextureAnimation(ActiveCharacter, GetName(Machine, A + 2, ArgumentCount > 2), Machine.GetInteger(A + 1) != 0);
                    }

                    return true;

                case 109: // _SET_SCALE(character, x, y, z)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.Scale = GetVector(Machine, A + 1);
                    }

                    return true;

                case 110: // _SET_REFERENCE(host, frame, character): the character hangs from a frame of the host
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A + 2));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.SetParent(GetCharacter(Machine.GetInteger(A)), Machine.GetString(A + 1));
                    }

                    return true;

                case 111: // _DEL_REFERENCE(character)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.SetParent(null, string.Empty);
                    }

                    return true;

                case 117: // _SET_CHARA_SHOW(character, on, fade, speed)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        float FadeSpeed = 0f;
                        if (ArgumentCount > 3 && Machine.GetInteger(A + 2) != 0)
                        {
                            FadeSpeed = Machine.GetFloat(A + 3);
                        }

                        ActiveCharacter.Show(Machine.GetInteger(A + 1) != 0, FadeSpeed);
                    }

                    return true;

                case 586: // _SET_MODEL_LIGHT_SWITCH(character, on)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.SetLight(Machine.GetInteger(A + 1) != 0, new Vector3(CharacterModel.FullIntensity));
                    }

                    return true;

                case 587: // _SET_MODEL_LIGHT_COLOR(character, r, g, b, a)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.SetLight(false, GetVector(Machine, A + 1));
                    }

                    return true;

                case 1075: // _CHARA_NORMAL_DRIVE(character)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.DriveMotion();
                    }

                    return true;

                case 119: // _CHARA_DA_ENABLE
                case 589: // _SET_WIND
                case 1076: // _CHARA_RESET_DA: the swinging frames of the PS2 models, which the mod's do not have
                    return true;

                case 120: // _GET_MOT_NOW_WAIT(character, &progress)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        Machine.SetFloat(A + 1, ActiveCharacter.GetMotionProgress());
                    }

                    return true;

                case 121: // _CHECK_MOTION_END(character, &over)
                    ActiveCharacter = GetCharacter(Machine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        Machine.SetInteger(A + 1, GetFlag(ActiveCharacter.CheckMotionEnd()));
                    }

                    return true;

                case 1237: // _SEARCH_CHARA_NO(kind, &character): the people of a map have their own number, no other such character walks in it
                    Machine.SetInteger(A + 1, NoHandle);
                    int PersonCharacter = MapPerson.FirstCharacter + Machine.GetInteger(A);
                    if (GetCharacter(PersonCharacter) != null)
                    {
                        Machine.SetInteger(A + 1, PersonCharacter);
                    }

                    return true;

                default:
                    return false;
            }
        }

        private static void SetCharacterMotion(StoryEventObject ActiveCharacter, MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            int Flags = 0;
            float StepRate = StoryEventObject.OwnStep;
            if (ArgumentCount > 2)
            {
                Flags = Machine.GetInteger(A + 2);
            }

            if (ArgumentCount > 3)
            {
                StepRate = Machine.GetFloat(A + 3);
            }

            if (ArgumentCount > 4 && Machine.GetInteger(A + 4) != 0)
            {
                ActiveCharacter.ResetMotion();
            }

            ActiveCharacter.SetMotion(Machine.GetString(A + 1), Flags, StepRate);
        }

        private static string GetName(MonsterScriptMachine Machine, int Index, bool HasName)
        {
            if (!HasName)
            {
                return string.Empty;
            }

            return Machine.GetString(Index);
        }

        /// <summary>
        /// The first wall or ground between two points, and -1 when there is none.
        /// </summary>
        private void CheckIntersection(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            int HitArgument = HitArguments;
            if (ArgumentCount >= ReboundHitArguments)
            {
                HitArgument = ReboundHitArguments;
            }
            else if (ArgumentCount >= PointHitArguments)
            {
                HitArgument = PointHitArguments;
            }

            Vector3 From = GetVector(Machine, A + 1);
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            if (!Stage.GetFloor().Collision.GetSegmentHit(From, GetVector(Machine, A + 4), Machine.GetInteger(A), out HitPoint, out HitTriangle))
            {
                Machine.SetInteger(A + HitArgument - 1, NoHit);
                if (ArgumentCount > HitArgument)
                {
                    Machine.SetInteger(A + HitArgument, 0);
                }

                return;
            }

            if (HitArgument >= PointHitArguments)
            {
                SetVector(Machine, A + PointArgument, HitPoint);
            }

            if (HitArgument == ReboundHitArguments)
            {
                Vector3 Rebound = Vector3.Reflect(HitPoint - From, HitTriangle.Normal);
                if (Rebound.LengthSquared() > 0f)
                {
                    Rebound.Normalize();
                }

                SetVector(Machine, A + ReboundArgument, Rebound);
            }

            Machine.SetInteger(A + HitArgument - 1, 0);
            if (ArgumentCount > HitArgument)
            {
                Machine.SetInteger(A + HitArgument, HitTriangle.GroundKind);
            }
        }

        private static void SetVector(MonsterScriptMachine Machine, int Index, Vector3 Value)
        {
            Machine.SetFloat(Index, Value.X);
            Machine.SetFloat(Index + 1, Value.Y);
            Machine.SetFloat(Index + 2, Value.Z);
        }

        /// <summary>
        /// The _EOH_ functions and the speaker's mouth.
        /// </summary>
        private bool CallHandleFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            StoryEventObject ActiveObject = null;
            if (Function >= 700 && Function <= 723)
            {
                ActiveObject = GetHandle(Machine.GetInteger(A));
            }

            switch (Function)
            {
                case 700: // _EOH_SYNC_CHARA(handle, character): the weapons, 1 and 2, are drawn with their holder
                    SetHandle(Machine.GetInteger(A), GetHandledCharacter(Machine.GetInteger(A + 1)));
                    return true;

                case 725: // _EOH_SYNC_GEOSTONE(handle)
                    StoryEventCharacter Stone = Stage.GetGeoStone().Character;
                    if (Stone != null)
                    {
                        Stone.Origin = Origin;
                        SetHandle(Machine.GetInteger(A), Stone);
                    }

                    return true;

                case 1054: // _GEOSTONE_ANIME_OFF
                    Stage.GetGeoStone().StopFloating();
                    return true;

                case 1055: // _GEOSTONE_SET_FLAG(on)
                    if (Machine.GetInteger(A) == 0)
                    {
                        Stage.GetGeoStone().Remove();
                    }

                    return true;

                case 1056: // _GEOSTONE_SET_REFERENCE(character, frame)
                    Stage.GetGeoStone().HangFrom(GetCharacter(Machine.GetInteger(A)), Machine.GetString(A + 1));
                    return true;

                case 1057: // _GEOSTONE_DEL_REFERENCE
                    Stage.GetGeoStone().Release();
                    return true;

                case 701: // _EOH_SYNC_OBJ(handle, part, piece, frame), the whole piece without a frame, or the whole part without a piece
                    SetPartHandle(Machine, A, ArgumentCount, GetPartName(Machine, A + 1));
                    return true;

                case 728: // _EOH_SYNC_EDIT_OBJ(handle, template, piece): the first part of that template in the village
                    VillagePlacedPart EditPart = Stage.GetVillagePart(Machine.GetString(A + 1));
                    if (EditPart != null)
                    {
                        SetPartHandle(Machine, A, ArgumentCount, EditPart.Name);
                    }

                    return true;

                case 730: // _EOH_SYNC_FUNCP(handle, part, point), here a point light of the map itself
                    GridMapPointLight PointLight = Stage.GetFloor().Map.GetPointLight(Machine.GetString(A + 2));
                    if (PointLight != null)
                    {
                        SetHandle(Machine.GetInteger(A), new StoryEventPointLight(PointLight));
                    }

                    return true;

                case 715: // _EOH_SYNC_SPRITE(handle, sprite)
                    SetHandle(Machine.GetInteger(A), ArraySprite[Machine.GetInteger(A + 1)]);
                    return true;

                case 702: // _EOH_SET_POS(handle, x, y, z)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetScenePosition(GetVector(Machine, A + 1));
                    }

                    return true;

                case 703: // _EOH_SET_ROT(handle, x, y, z)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetSceneRotation(GetVector(Machine, A + 1));
                    }

                    return true;

                case 705: // _EOH_GET_ROT(handle, &x, &y, &z)
                    if (ActiveObject != null)
                    {
                        SetVector(Machine, A + 1, ActiveObject.GetSceneRotation());
                    }

                    return true;

                case 714: // _EOH_SET_TRANSLATE(handle, x, y, z)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetTranslation(GetVector(Machine, A + 1));
                    }

                    return true;

                case 709: // _EOH_SET_SCALE(handle, x, y, z)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetScale(GetVector(Machine, A + 1));
                    }

                    return true;

                case 706: // _EOH_SET_MOTION(handle, motion, flags, step)
                    if (ActiveObject != null)
                    {
                        SetCharacterMotion(ActiveObject, Machine, A, Math.Min(ArgumentCount, HandleMotionArguments));
                    }

                    return true;

                case 708: // _EOH_SET_TEX_ANIM(handle, on, name), (handle, name) to turn it on, or (handle, old name, new name)
                    if (ActiveObject != null)
                    {
                        SetHandleTextureAnimation(ActiveObject, Machine, A, ArgumentCount);
                    }

                    return true;

                case 718: // _EOH_GET_FRAME_POS(handle, frame, &x, &y, &z)
                    if (ActiveObject != null)
                    {
                        SetVector(Machine, A + 2, Origin.GetScenePosition(ActiveObject.GetNodeWorld(Machine.GetString(A + 1)).Translation));
                    }

                    return true;

                case 721: // _EOH_SYNC_CHROBJ(handle, character, frame)
                    StoryEventObject FrameOwner = GetCharacter(Machine.GetInteger(A + 1));
                    if (FrameOwner != null)
                    {
                        SetHandle(Machine.GetInteger(A), new StoryEventFrame(FrameOwner, Machine.GetString(A + 2)));
                    }

                    return true;

                case 727: // _EOH_NORMAL_DRIVE(handle)
                    if (ActiveObject != null)
                    {
                        ActiveObject.DriveMotion();
                    }

                    return true;

                case 723: // _EOH_RESET_DA_POSITION: as _CHARA_RESET_DA
                    return true;

                case 704: // _EOH_GET_POS(handle, &x, &y, &z)
                    if (ActiveObject != null)
                    {
                        SetVector(Machine, A + 1, ActiveObject.GetScenePosition());
                    }

                    return true;

                case 711: // _EOH_GET_SHOW(handle, &on)
                    Machine.SetInteger(A + 1, GetFlag(ActiveObject != null && ActiveObject.IsShown));
                    return true;

                case 710: // _EOH_SET_SHOW(handle, on)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetShown(Machine.GetInteger(A + 1) != 0);
                    }

                    return true;

                case 712: // _EOH_SET_FRAME_SHOW(handle, frame, on)
                case 717: // _EOH_SET_FRAME_STATUS(handle, frame, on)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetNodeShown(Machine.GetString(A + 1), Machine.GetInteger(A + 2) != 0);
                    }

                    return true;

                case 1249: // _ATRAMIRIA_ON_OFF(unit, character, on)
                    ShowAtlamillia(Machine.GetInteger(A), GetCharacter(Machine.GetInteger(A + 1)), Machine.GetInteger(A + 2) != 0);
                    return true;

                case 720: // _EOH_GET_FRAME_STATUS(handle, frame, &on)
                    if (ActiveObject != null)
                    {
                        Machine.SetInteger(A + 2, GetFlag(ActiveObject.IsNodeShown(Machine.GetString(A + 1))));
                    }

                    return true;

                case 713: // _EOH_SET_SHADOW(handle, on)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetShadow(Machine.GetInteger(A + 1) != 0);
                    }

                    return true;

                case 716: // _EOH_SET_FOOT_SOUND_ID(handle, ground)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetFootSound(Machine.GetInteger(A + 1));
                    }

                    return true;

                case 719: // _EOH_SET_SOUND_ID(handle, bank)
                    if (ActiveObject != null)
                    {
                        ActiveObject.SetSoundBank(StoryEventSoundBanks.GetBank(Machine.GetInteger(A + 1)));
                    }

                    return true;

                default:
                    return CallMouthFunction(Machine, Function, A);
            }
        }

        /// <summary>
        /// A part of the map by its name, or by its number of _GET_EVENT_DATA.
        /// </summary>
        public string GetPartName(MonsterScriptMachine Machine, int Index)
        {
            if (Machine.GetKind(Index) == MonsterScriptValue.ValueKinds.String)
            {
                return Machine.GetString(Index);
            }

            return Stage.GetFloor().GetRoomPartName(Machine.GetInteger(Index));
        }

        private void SetPartHandle(MonsterScriptMachine Machine, int A, int ArgumentCount, string PartName)
        {
            GridRoomPart RoomPart = Stage.GetFloor().GetRoomPart(PartName);
            if (RoomPart == null)
            {
                return;
            }

            if (ArgumentCount < 3)
            {
                SetHandle(Machine.GetInteger(A), new StoryEventPart(Stage.GetFloor(), RoomPart));
                return;
            }

            GridRoomPiece RoomPiece = RoomPart.GetPiece(Machine.GetString(A + 2));
            if (ArgumentCount > 3)
            {
                if (RoomPiece != null)
                {
                    string FrameName = Machine.GetString(A + 3);
                    Vector3 OwnPosition;
                    PlacedPartModel PieceModel = Stage.GetFloor().GetFrameModel(RoomPiece, FrameName, out OwnPosition);
                    if (PieceModel != null)
                    {
                        SetHandle(Machine.GetInteger(A), new StoryEventPieceFrame(PieceModel, FrameName, OwnPosition));
                    }
                }

                return;
            }

            if (RoomPiece != null)
            {
                SetHandle(Machine.GetInteger(A), new StoryEventPiece(Stage.GetFloor(), RoomPiece));
            }
        }

        private static void SetHandleTextureAnimation(StoryEventObject ActiveObject, MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Machine.GetKind(A + 1) != MonsterScriptValue.ValueKinds.String)
            {
                StoryEventSequence.SetTextureAnimation(ActiveObject, GetName(Machine, A + 2, ArgumentCount > 2),
                    ArgumentCount > 2 && Machine.GetInteger(A + 1) != 0);
                return;
            }

            if (ArgumentCount == 2)
            {
                ActiveObject.SetTextureAnimation(Machine.GetString(A + 1), true);
                return;
            }

            ActiveObject.SetTextureAnimation(Machine.GetString(A + 1), false);
            ActiveObject.SetTextureAnimation(Machine.GetString(A + 2), true);
        }

        private bool CallMouthFunction(MonsterScriptMachine Machine, int Function, int A)
        {
            switch (Function)
            {
                case 50: // _RESET_PAKU_ANIM
                    ResetMouthAnimation();
                    return true;

                case 58: // _RESET_PAKU_MOTION
                    ResetMouthMotion();
                    return true;

                case 51: // _TRG_PAKU_ANIM(on)
                    SetMouth(Machine.GetInteger(A) != 0);
                    return true;

                case 59: // _TRG_PAKU_MOTION(when)
                    SetMouthMotion(Machine.GetInteger(A));
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// _SET_PAKU_ANIM(handle, speaking, resting)
        /// </summary>
        private void ReadMouthAnimation(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            MouthHandle = Machine.GetInteger(A);
            MouthAnimation = Machine.GetString(A + 1);
            MouthRestAnimation = GetName(Machine, A + 2, ArgumentCount > 2);
        }

        /// <summary>
        /// _SET_PAKU_MOTION(handle, speaking, flags, resting, flags)
        /// </summary>
        private void ReadMouthMotion(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            ResetMouthMotion();
            MouthMotionHandle = Machine.GetInteger(A);
            MouthMotion = Machine.GetString(A + 1);
            MouthMotionFlags = Machine.GetInteger(A + 2);
            if (ArgumentCount > 4)
            {
                MouthRestMotion = Machine.GetString(A + 3);
                MouthRestMotionFlags = Machine.GetInteger(A + 4);
            }
        }

        public void SetMouth(bool IsSpeaking)
        {
            StoryEventObject Speaker = GetHandle(MouthHandle);
            if (Speaker == null)
            {
                return;
            }

            string StartedAnimation = MouthRestAnimation;
            string StoppedAnimation = MouthAnimation;
            if (IsSpeaking)
            {
                StartedAnimation = MouthAnimation;
                StoppedAnimation = MouthRestAnimation;
            }

            if (StoppedAnimation != string.Empty)
            {
                Speaker.SetTextureAnimation(StoppedAnimation, false);
            }

            if (StartedAnimation != string.Empty)
            {
                Speaker.SetTextureAnimation(StartedAnimation, true);
            }
        }

        private void SetMouthMotion(int When)
        {
            StoryEventObject Speaker = GetHandle(MouthMotionHandle);
            if (Speaker == null)
            {
                return;
            }

            if (When == MouthSpeak)
            {
                Speaker.SetMotion(MouthMotion, MouthMotionFlags, StoryEventObject.OwnStep);
                return;
            }

            bool IsStillSpeaking = When == MouthRestAfter && Speaker.GetMotionName() == MouthMotion && !Speaker.IsMotionOver();
            if (MouthRestMotion != string.Empty && !IsStillSpeaking)
            {
                Speaker.SetMotion(MouthRestMotion, MouthRestMotionFlags, StoryEventObject.OwnStep);
            }
        }

        /// <summary>
        /// _SET_FCAMERA_FOLLOW_OFS: how high over the point it follows the event's camera looks.
        /// </summary>
        public float GetFollowRise()
        {
            return Camera.FollowPointOffset.Y;
        }

        private bool CallCameraFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            StoryEventNode NewNode;
            switch (Function)
            {
                case 49: // _SET_PAKU_ANIM
                    ReadMouthAnimation(Machine, A, ArgumentCount);
                    return true;

                case 57: // _SET_PAKU_MOTION
                    ReadMouthMotion(Machine, A, ArgumentCount);
                    return true;

                case 78: // _SET_PROJECTION
                    ScriptProjection = Machine.GetFloat(A);
                    if (ScriptProjection > 0f)
                    {
                        ProjectionScale = ScriptProjection;
                    }

                    return true;

                case 79: // _GET_PROJECTION
                    Machine.SetFloat(A, ScriptProjection);
                    return true;

                case 206: // _SET_CAMERA_POS
                    Camera.Position = GetVector(Machine, A);
                    return true;

                case 208: // _SET_CAMERA_REF
                    Camera.Reference = GetVector(Machine, A);
                    return true;

                case 210: // _SET_CAMERA_SPEED
                    Camera.FollowSpeed = Math.Max(1f, Machine.GetFloat(A));
                    return true;

                case 529: // _SET_FCAMERA_FOLLOW_A(x, y, z)
                    Camera.FollowPoint = GetVector(Machine, A);
                    return true;

                case 530: // _SET_FCAMERA_FOLLOW_OFS(x, y, z)
                    Camera.FollowPointOffset = GetVector(Machine, A);
                    return true;

                case 531: // _SET_FCAMERA_FOLLOW_FLAG
                    Camera.SetFollowingPoint(Machine.GetInteger(A) == 1);
                    return true;

                case 534: // _SET_FCAMERA_HEIGHT
                    Camera.FollowHeight = Machine.GetFloat(A);
                    Stage.SetEventCameraHeight(Machine.GetFloat(A));
                    return true;

                case 527: // _CHK_INTERSECTION_POINT(ignored, from, to, boxes[, &hit point[, &rebound]], &hit[, &ground])
                    CheckIntersection(Machine, A, ArgumentCount);
                    return true;

                case 532: // _FCAMERA_STEP: the camera steps by itself once a tick
                    return true;

                case 533: // _SET_FCAMERA_ANGLE
                    Camera.FollowAngle = Machine.GetFloat(A);
                    return true;

                case 535: // _SET_FCAMERA_DIST
                    Camera.FollowDistance = Machine.GetFloat(A);
                    return true;

                case 539: // _SET_CAMERA_CTRL: the player's hand on the camera, taken back with the end of the event
                    Camera.SetFollowingPoint(false);
                    return true;

                case 207: // _GET_CAMERA_POS(&x, &y, &z)
                    if (Machine.GetKind(A) == MonsterScriptValue.ValueKinds.Reference)
                    {
                        SetVector(Machine, A, Camera.Position);
                    }

                    return true;

                case 209: // _GET_CAMERA_REF(&x, &y, &z)
                    if (Machine.GetKind(A) == MonsterScriptValue.ValueKinds.Reference)
                    {
                        SetVector(Machine, A, Camera.Reference);
                    }

                    return true;

                case 24: // _SET_WORLD_COORD(x, y, z, angle), or nothing for the map's own
                    SetOrigin(Machine, A, ArgumentCount);
                    return true;

                case 26: // _GET_DUN_WORLD_COORD(&x, &y, &z, &angle, 2): the floor's way in
                    SetVector(Machine, A, Stage.GetFloor().WayInPosition);
                    Machine.SetFloat(A + 3, Stage.GetFloor().WayInRotation);
                    return true;

                case 415: // _CMRS_SET_AHD(angle, height, distance)
                    Camera.Add(StoryEventCamera.Lanes.Orbit, CreateVectorNode(StoryEventNode.NodeKinds.Orbit, GetVector(Machine, A), 0));
                    return true;

                case 423: // _CMRS_PR_SLOWING(rate, ticks)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.Slow, Vector3.Zero, Machine.GetInteger(A + 1));
                    NewNode.Rate = Machine.GetFloat(A);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 400: // _CMRS_CHECK(&busy)
                    Machine.SetInteger(A, GetFlag(!Camera.IsEnd));
                    return true;

                case 401: // _CMRS_INIT
                    Camera.Clear();
                    return true;

                case 402: // _CMRS_PRDELAY(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Move, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 403: // _CMRS_SET_POS(x, y, z)
                    Camera.Add(StoryEventCamera.Lanes.Move, CreateVectorNode(StoryEventNode.NodeKinds.SetPosition, GetVector(Machine, A), 0));
                    return true;

                case 404: // _CMRS_SET_REF(x, y, z)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetReference);
                    NewNode.Reference = new Vector4(GetVector(Machine, A), 0f);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 405: // _CMRS_MOVE(position, reference, ticks)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.Move, GetVector(Machine, A), Machine.GetInteger(A + 6));
                    NewNode.Reference = new Vector4(GetVector(Machine, A + 3), 0f);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 406: // _CMRS_MOVE_REF(reference, ticks)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.MoveReference);
                    NewNode.Reference = new Vector4(GetVector(Machine, A), 0f);
                    NewNode.TickCount = Machine.GetInteger(A + 3);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 431: // _CMRS_MOVE2(position, reference, ticks, easing, eased part)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.MoveEased, GetVector(Machine, A), Machine.GetInteger(A + 6));
                    NewNode.Reference = new Vector4(GetVector(Machine, A + 3), 0f);
                    NewNode.Mode = Machine.GetInteger(A + 7);
                    NewNode.Rate = Machine.GetFloat(A + 8);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 407: // _CMRS_INIT_PAS
                    Camera.Add(StoryEventCamera.Lanes.Move, new StoryEventNode(StoryEventNode.NodeKinds.ClearPath));
                    return true;

                case 408: // _CMRS_SET_PAS_FRM(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Move, CreateVectorNode(StoryEventNode.NodeKinds.SetPathTicks, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 409: // _CMRS_ADD_PAS(position, reference)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.AddPathPoint, GetVector(Machine, A), 0);
                    NewNode.Reference = new Vector4(GetVector(Machine, A + 3), 0f);
                    Camera.Add(StoryEventCamera.Lanes.Move, NewNode);
                    return true;

                case 410: // _CMRS_START_PAS
                    Camera.Add(StoryEventCamera.Lanes.Move, new StoryEventNode(StoryEventNode.NodeKinds.StartPath));
                    return true;

                case 411: // _CMRS_AHDDELAY(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Orbit, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 416: // _CMRS_MOVE_AHD(angle, height, distance, ticks)
                    Camera.Add(StoryEventCamera.Lanes.Orbit, CreateVectorNode(StoryEventNode.NodeKinds.Orbit, GetVector(Machine, A), Machine.GetInteger(A + 3)));
                    return true;

                case 432: // _CMRS_MOVE_AHD2(angle, height, distance, ticks, easing, eased part)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.OrbitEased, GetVector(Machine, A), Machine.GetInteger(A + 3));
                    NewNode.Mode = Machine.GetInteger(A + 4);
                    NewNode.Rate = Machine.GetFloat(A + 5);
                    Camera.Add(StoryEventCamera.Lanes.Orbit, NewNode);
                    return true;

                case 433: // _CMRS_CHARA_DELAY(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Attach, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 434: // _CMRS_CHARA_ATTACH(character, distance, ticks)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.AttachObject);
                    NewNode.Target = GetCharacter(Machine.GetInteger(A));
                    NewNode.Rate = Machine.GetFloat(A + 1);
                    NewNode.TickCount = Machine.GetInteger(A + 2);
                    Camera.Add(StoryEventCamera.Lanes.Attach, NewNode);
                    return true;

                case 419: // _CMRS_FADE_DELAY(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Fade, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 420: // _CMRS_FADE_INIT does nothing in the game
                    return true;

                case 421: // _CMRS_FADE_IN(ticks, colour)
                    Camera.Add(StoryEventCamera.Lanes.Fade, CreateVectorNode(StoryEventNode.NodeKinds.FadeIn, GetFadeTint(Machine, A, ArgumentCount),
                        Machine.GetInteger(A)));
                    return true;

                case 422: // _CMRS_FADE_OUT(ticks, colour)
                    Camera.Add(StoryEventCamera.Lanes.Fade, CreateVectorNode(StoryEventNode.NodeKinds.FadeOut, GetFadeTint(Machine, A, ArgumentCount),
                        Machine.GetInteger(A)));
                    return true;

                case 429: // _CMRS_QUAKE_DELAY(ticks)
                    Camera.Add(StoryEventCamera.Lanes.Quake, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A)));
                    return true;

                case 430: // _CMRS_QUAKE(strength, ticks)
                    Camera.Add(StoryEventCamera.Lanes.Quake, CreateVectorNode(StoryEventNode.NodeKinds.Quake, GetVector(Machine, A), Machine.GetInteger(A + 3)));
                    return true;

                case 436: // _CMRS_QUAKE2(strength, ticks): only its height counts
                    Vector3 QuakeHeight = new Vector3(0f, Machine.GetFloat(A + 1), 0f);
                    Camera.Add(StoryEventCamera.Lanes.Quake, CreateVectorNode(StoryEventNode.NodeKinds.QuakeReference, QuakeHeight, Machine.GetInteger(A + 3)));
                    return true;

                case 617: // _CMRS_SYNC_OBJ(handle, offset, angle, height, distance)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.FollowObject, GetVector(Machine, A + 4), 0);
                    NewNode.Reference = new Vector4(GetVector(Machine, A + 1), 0f);
                    NewNode.Target = GetHandle(Machine.GetInteger(A));
                    Camera.Add(StoryEventCamera.Lanes.Orbit, NewNode);
                    return true;

                case 618: // _CMRS_RELEASE_OBJ
                    Camera.Add(StoryEventCamera.Lanes.Orbit, new StoryEventNode(StoryEventNode.NodeKinds.ReleaseObject));
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// The camera keeps its place in the map when the scene's own place changes.
        /// </summary>
        private void SetOrigin(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            Vector3 WorldPosition = GetCameraPosition();
            Vector3 WorldReference = GetCameraReference();
            if (ArgumentCount < 4)
            {
                Origin.Clear();
            }
            else
            {
                Origin.Set(GetVector(Machine, A), Machine.GetFloat(A + 3));
            }

            SetCamera(WorldPosition, WorldReference);
        }

        private static int GetFlag(bool IsSet)
        {
            if (IsSet)
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// The _OBJS_ functions: each gives an order to the lane of its kind.
        /// </summary>
        private bool CallSequenceFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            if (Function < 450 || Function > 491)
            {
                return false;
            }

            int SequenceNumber = Machine.GetInteger(A);
            if (SequenceNumber >= SequenceCount)
            {
                return true;
            }

            StoryEventSequence Sequence = ArraySequence[SequenceNumber];
            StoryEventNode NewNode;
            switch (Function)
            {
                case 450: // _OBJS_CHECK(sequence, &busy)
                    Machine.SetInteger(A + 1, GetFlag(!Sequence.IsEnd));
                    return true;

                case 451: // _OBJS_INIT(sequence)
                    Sequence.Clear();
                    ArraySequenceHandle[SequenceNumber] = NoHandle;
                    return true;

                case 452: // _OBJS_SYNC_OBJ(sequence, handle)
                    ArraySequenceHandle[SequenceNumber] = Machine.GetInteger(A + 1);
                    Sequence.Target = GetHandle(Machine.GetInteger(A + 1));
                    return true;

                case 453: // _OBJS_POS_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Position, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 454: // _OBJS_SET_POS(sequence, x, y, z)
                    Sequence.Add(StoryEventSequence.Lanes.Position, CreateVectorNode(StoryEventNode.NodeKinds.SetPosition, GetVector(Machine, A + 1), 0));
                    return true;

                case 483: // _OBJS_SET_EOH_FRAME_POS(sequence, handle, frame, x, y, z, ticks)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetFramePosition);
                    NewNode.Target = GetHandle(Machine.GetInteger(A + 1));
                    NewNode.Name = Machine.GetString(A + 2);
                    if (ArgumentCount > 5)
                    {
                        NewNode.Value = new Vector4(GetVector(Machine, A + 3), 0f);
                    }

                    if (ArgumentCount > 6)
                    {
                        NewNode.TickCount = Machine.GetInteger(A + 6);
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Position, NewNode);
                    return true;

                case 455: // _OBJS_MOVE(sequence, x, y, z, ticks, grounded)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.Move, GetVector(Machine, A + 1), Machine.GetInteger(A + 4));
                    if (ArgumentCount > 5)
                    {
                        NewNode.Mode = Machine.GetInteger(A + 5);
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Position, NewNode);
                    return true;

                case 488: // _OBJS_MOVE2(sequence, x, y, z, ticks, easing, eased part)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.MoveEased, GetVector(Machine, A + 1), Machine.GetInteger(A + 4));
                    NewNode.Mode = Machine.GetInteger(A + 5);
                    NewNode.Rate = Machine.GetFloat(A + 6);
                    Sequence.Add(StoryEventSequence.Lanes.Position, NewNode);
                    return true;

                case 484: // _OBJS_ADD_POS(sequence, x, y, z, ticks): in one tick when the ticks are left out
                    int AddTicks = 1;
                    if (ArgumentCount > 4)
                    {
                        AddTicks = Machine.GetInteger(A + 4);
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Position, CreateVectorNode(StoryEventNode.NodeKinds.AddPosition, GetVector(Machine, A + 1), AddTicks));
                    return true;

                case 490: // _OBJS_ROTATION2(sequence, x, y, z, ticks, easing, eased part)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.RotateEased, GetVector(Machine, A + 1), Machine.GetInteger(A + 4));
                    NewNode.Mode = Machine.GetInteger(A + 5);
                    NewNode.Rate = Machine.GetFloat(A + 6);
                    Sequence.Add(StoryEventSequence.Lanes.Rotation, NewNode);
                    return true;

                case 456: // _OBJS_INIT_PAS(sequence)
                    Sequence.Add(StoryEventSequence.Lanes.Position, new StoryEventNode(StoryEventNode.NodeKinds.ClearPath));
                    return true;

                case 457: // _OBJS_SET_PAS_FRM(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Position, CreateVectorNode(StoryEventNode.NodeKinds.SetPathTicks, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 458: // _OBJS_ADD_PAS(sequence, x, y, z)
                    Sequence.Add(StoryEventSequence.Lanes.Position, CreateVectorNode(StoryEventNode.NodeKinds.AddPathPoint, GetVector(Machine, A + 1), 0));
                    return true;

                case 459: // _OBJS_START_PAS(sequence)
                    Sequence.Add(StoryEventSequence.Lanes.Position, new StoryEventNode(StoryEventNode.NodeKinds.StartPath));
                    return true;

                case 473: // _OBJS_JUMP(sequence, x, y, z, gravity, ticks)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.Jump, GetVector(Machine, A + 1), Machine.GetInteger(A + 5));
                    NewNode.Rate = Machine.GetFloat(A + 4);
                    Sequence.Add(StoryEventSequence.Lanes.Position, NewNode);
                    return true;

                case 460: // _OBJS_ROT_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Rotation, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 461: // _OBJS_SET_ROT(sequence, x, y, z)
                    Sequence.Add(StoryEventSequence.Lanes.Rotation, CreateVectorNode(StoryEventNode.NodeKinds.SetRotation, GetVector(Machine, A + 1), 0));
                    return true;

                case 462: // _OBJS_ROTATION(sequence, x, y, z, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Rotation, CreateVectorNode(StoryEventNode.NodeKinds.Rotate, GetVector(Machine, A + 1),
                        Machine.GetInteger(A + 4)));
                    return true;

                case 463: // _OBJS_REFERENCE(sequence, x, y, z, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Rotation, CreateVectorNode(StoryEventNode.NodeKinds.TurnToward, GetVector(Machine, A + 1),
                        Machine.GetInteger(A + 4)));
                    return true;

                case 474: // _OBJS_COLOR_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Color, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 475: // _OBJS_SET_COLOR(sequence, r, g, b, a, ticks)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.SetColor, GetVector(Machine, A + 1), 0);
                    NewNode.Value.W = Machine.GetFloat(A + 4);
                    if (ArgumentCount > 5)
                    {
                        NewNode.TickCount = Machine.GetInteger(A + 5);
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Color, NewNode);
                    return true;

                case 478: // _OBJS_SET_SCALE(sequence, x, y, z, ticks)
                    NewNode = CreateVectorNode(StoryEventNode.NodeKinds.SetScale, GetVector(Machine, A + 1), 0);
                    if (ArgumentCount > 4)
                    {
                        NewNode.TickCount = Machine.GetInteger(A + 4);
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Scale, NewNode);
                    return true;

                default:
                    return CallSequenceMotionFunction(Sequence, Machine, Function, A, ArgumentCount);
            }
        }

        private static bool CallSequenceMotionFunction(StoryEventSequence Sequence, MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            StoryEventNode NewNode;
            switch (Function)
            {
                case 464: // _OBJS_MOTION_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 465: // _OBJS_SET_MOTION(sequence, motion, flags, step, driven)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, CreateMotionNode(StoryEventNode.NodeKinds.SetMotion, Machine, A, ArgumentCount));
                    if (ArgumentCount > 4 && Machine.GetInteger(A + 4) == 1)
                    {
                        Sequence.Add(StoryEventSequence.Lanes.Motion, new StoryEventNode(StoryEventNode.NodeKinds.DriveMotion));
                    }

                    return true;

                case 466: // _OBJS_NEXT_MOTION(sequence, motion, flags, step)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, CreateMotionNode(StoryEventNode.NodeKinds.NextMotion, Machine, A, ArgumentCount));
                    return true;

                case 467: // _OBJS_MOTION_WAIT(sequence)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, new StoryEventNode(StoryEventNode.NodeKinds.WaitMotion));
                    return true;

                case 476: // _OBJS_RESET_MOTION(sequence)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, new StoryEventNode(StoryEventNode.NodeKinds.ResetMotion));
                    return true;

                case 469: // _OBJS_CHENGE_STEP(sequence, blend)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetMotionBlend);
                    NewNode.Rate = Machine.GetFloat(A + 1);
                    if (NewNode.Rate <= 0f)
                    {
                        NewNode.Rate = ActionMotion.DefaultBlendSpeed;
                    }

                    Sequence.Add(StoryEventSequence.Lanes.Motion, NewNode);
                    return true;

                case 479: // _OBJS_SET_MOTION_NOW_TIME(sequence, time)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetMotionTime);
                    NewNode.Rate = Machine.GetFloat(A + 1);
                    Sequence.Add(StoryEventSequence.Lanes.Motion, NewNode);
                    return true;

                case 482: // _OBJS_SET_STEP(sequence, step)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetMotionStep);
                    NewNode.Rate = Machine.GetFloat(A + 1);
                    Sequence.Add(StoryEventSequence.Lanes.Motion, NewNode);
                    return true;

                case 491: // _OBJS_NORMAL_DRIVE(sequence)
                    Sequence.Add(StoryEventSequence.Lanes.Motion, new StoryEventNode(StoryEventNode.NodeKinds.DriveMotion));
                    return true;

                case 485: // _OBJS_SE_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.Sound, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero, Machine.GetInteger(A + 1)));
                    return true;

                case 486: // _OBJS_SE_PLAY(sequence, bank, sound)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.PlaySound);
                    NewNode.Name = StoryEventSoundBanks.GetBank(Machine.GetInteger(A + 1));
                    NewNode.TickCount = Machine.GetInteger(A + 2);
                    Sequence.Add(StoryEventSequence.Lanes.Sound, NewNode);
                    return true;

                case 470: // _OBJS_TEXA_DELAY(sequence, ticks)
                    Sequence.Add(StoryEventSequence.Lanes.TextureAnimation, CreateVectorNode(StoryEventNode.NodeKinds.Delay, Vector3.Zero,
                        Machine.GetInteger(A + 1)));
                    return true;

                case 471: // _OBJS_TEX_ANIME(sequence, on, name)
                    NewNode = new StoryEventNode(StoryEventNode.NodeKinds.SetTextureAnimation);
                    NewNode.TickCount = Machine.GetInteger(A + 1);
                    NewNode.Name = GetName(Machine, A + 2, ArgumentCount > 2);
                    Sequence.Add(StoryEventSequence.Lanes.TextureAnimation, NewNode);
                    return true;

                case 487: // _OBJS_RESET_DA_POSITION: the swinging frames of the PS2 models, which the mod's do not have
                    return true;

                default:
                    return false;
            }
        }

        private static StoryEventNode CreateMotionNode(StoryEventNode.NodeKinds NodeKind, MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            StoryEventNode NewNode = new StoryEventNode(NodeKind);
            NewNode.Name = Machine.GetString(A + 1);
            NewNode.Rate = StoryEventObject.OwnStep;
            if (ArgumentCount > 2)
            {
                NewNode.Mode = Machine.GetInteger(A + 2);
            }

            if (ArgumentCount > 3)
            {
                NewNode.Rate = Machine.GetFloat(A + 3);
            }

            return NewNode;
        }

        /// <summary>
        /// The _IMG_SET_ functions.
        /// </summary>
        private bool CallPictureFunction(MonsterScriptMachine Machine, int Function, int A)
        {
            switch (Function)
            {
                case 320: // _IMG_SET_DRAW(on, picture)
                    ArrayPicture[Machine.GetInteger(A + 1)].IsShown = Machine.GetInteger(A) != 0;
                    return true;

                case 321: // _IMG_SET_GET(picture, x, y, width, height)
                    ArrayPicture[Machine.GetInteger(A)].Source = GetRectangle(Machine, A + 1);
                    return true;

                case 322: // _IMG_SET_PUT(picture, x, y, width, height)
                    ArrayPicture[Machine.GetInteger(A)].Place = GetRectangle(Machine, A + 1);
                    return true;

                case 323: // _IMG_SET_NAME(picture, name)
                    ArrayPicture[Machine.GetInteger(A)].Picture = Stage.LoadEventPicture(Machine.GetString(A + 1));
                    return true;

                case 325: // _IMG_SET_FADE(picture, in, ticks)
                    ArrayPicture[Machine.GetInteger(A)].SetFade(Machine.GetInteger(A + 1) != 0, Machine.GetInteger(A + 2));
                    return true;

                case 326: // _IMG_SET_COLOR(picture, r, g, b, a)
                    ArrayPicture[Machine.GetInteger(A)].SetColor(GetVector(Machine, A + 1), Machine.GetInteger(A + 4));
                    return true;

                default:
                    return false;
            }
        }

        private static Rectangle GetRectangle(MonsterScriptMachine Machine, int Index)
        {
            return new Rectangle(Machine.GetInteger(Index), Machine.GetInteger(Index + 1), Machine.GetInteger(Index + 2), Machine.GetInteger(Index + 3));
        }

        private bool CallSpriteFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            if (Function < 350 || Function > 359)
            {
                return false;
            }

            int SpriteNumber = Machine.GetInteger(A);
            StoryEventSprite ActiveSprite = ArraySprite[SpriteNumber];
            switch (Function)
            {
                case 350: // _SPRITE_INIT(sprite)
                    ClearSprite(SpriteNumber);
                    break;

                case 351: // _SPRITE_SET_DRAW(sprite, on)
                    ActiveSprite.IsShown = Machine.GetInteger(A + 1) != 0;
                    break;

                case 352: // _SPRITE_SET_TYPE(sprite, in the map)
                    ActiveSprite.IsInWorld = Machine.GetInteger(A + 1) != 0;
                    break;

                case 359: // _SPRITE_SET_ALPHAB(sprite, blending)
                    ActiveSprite.IsAdditive = Machine.GetInteger(A + 1) == AdditiveBlend;
                    break;

                case 353: // _SPRITE_SET_TEXTURE(sprite, picture, block)
                    ActiveSprite.Picture = Stage.LoadEventPicture(Machine.GetString(A + 1));
                    ActiveSprite.HasPicture = true;
                    break;

                case 354: // _SPRITE_SET_POS(sprite, x, y), or its place in the map
                    float SpriteDepth = 0f;
                    if (ArgumentCount > 3)
                    {
                        SpriteDepth = Machine.GetFloat(A + 3);
                    }

                    ActiveSprite.SetPosition(new Vector3(Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), SpriteDepth));
                    break;

                case 355: // _SPRITE_SET_PUTSIZE(sprite, width, height)
                    ActiveSprite.PutSize = new Vector2(Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
                    if (ActiveSprite.PutSize.Y == EventScreenHeight || ActiveSprite.PutSize.Y == EventFrameHeight)
                    {
                        ActiveSprite.PutSize.Y += EventScreenMargin;
                    }

                    break;

                case 356: // _SPRITE_SET_UVSIZE(sprite, u, v, width, height)
                    ActiveSprite.Source = new Rectangle(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), Machine.GetInteger(A + 3), Machine.GetInteger(A + 4));
                    break;

                case 357: // _SPRITE_SET_COLOR(sprite, r, g, b, a)
                    ActiveSprite.Color = new Vector4(GetVector(Machine, A + 1), Machine.GetFloat(A + 4));
                    break;

                case 358: // _SPRITE_SET_SCALE(sprite, x, y)
                    ActiveSprite.Scale = new Vector3(Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), 1f);
                    break;
            }

            return true;
        }
    }
}
