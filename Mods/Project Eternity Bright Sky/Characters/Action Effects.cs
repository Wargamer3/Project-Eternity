using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The running effects of a dungeon floor (CEffectScriptMan): Max and the monsters start them by name (_ESM_CREATE) from their own effect
    /// list, effects start more, and each steps once a tick after the monsters think and before the hits are checked. An effect started into
    /// one of its character's slots can be reached again by that slot; the last one started is the one the setters reach without a slot.
    /// Their sounds go to the floor's sound requests: a character's own bank, the scene's battle bank and its base bank.
    /// </summary>
    public class ActionEffects
    {
        /// <summary>
        /// EFF_SPT_OWNER_MAX and EFF_SPT_OWNER_SLOT_MAX.
        /// </summary>
        public const int OwnerCount = 128;
        public const int OwnerSlotCount = 8;

        public readonly ActionCollisionPrimitives Primitives;
        public readonly List<int> ListUnknownFunction;
        private readonly List<ActionEffect> ListEffect;
        private readonly ActionEffect[] ArraySlotEffect;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly Dictionary<string, MonsterScript> DicScriptByPath;

        public DungeonCollision Collision;
        public ActionMonsters Monsters;
        public ActionSounds Sounds;
        public StoryEventScene EventScene;

        /// <summary>
        /// The scene's battle bank (se_battle_id, FG_nnn) and base bank (se_base_id, BS_nnn).
        /// </summary>
        public string BattleSoundBank;
        public string BaseSoundBank;
        private ActionEffect NowEffect;

        public ActionEffects(ActionCollisionPrimitives Primitives, Dictionary<string, CharacterModel> DicModelByPath,
            Dictionary<string, MonsterScript> DicScriptByPath)
        {
            this.Primitives = Primitives;
            this.DicModelByPath = DicModelByPath;
            this.DicScriptByPath = DicScriptByPath;
            ListUnknownFunction = new List<int>();
            ListEffect = new List<ActionEffect>();
            ArraySlotEffect = new ActionEffect[OwnerCount * OwnerSlotCount];
            Sounds = null;
            BattleSoundBank = string.Empty;
            BaseSoundBank = string.Empty;
            NowEffect = null;
        }

        public List<ActionEffect> GetEffects()
        {
            return ListEffect;
        }

        public void AddUnknownFunction(int Function)
        {
            if (!ListUnknownFunction.Contains(Function))
            {
                ListUnknownFunction.Add(Function);
            }
        }

        /// <summary>
        /// CEffectScriptMan::CreateEffSpt: the effect of that name from its character's effect list, with its script and its model loaded
        /// beforehand (_LOAD_EFFECT_SCRIPT). With a slot it takes the character's first free one, and there is none past eight.
        /// </summary>
        public ActionEffect Create(string EffectName, IEffectOwner OwnerDefinition, int UserId, bool IsSlotUsed)
        {
            return Create(EffectName, OwnerDefinition, UserId, IsSlotUsed, null);
        }

        /// <summary>
        /// CreateEffSpt then SetCharacter: the effect draws ModelOverride (a thrown item's model) in place of its own when it is given.
        /// </summary>
        public ActionEffect Create(string EffectName, IEffectOwner OwnerDefinition, int UserId, bool IsSlotUsed, CharacterModel ModelOverride)
        {
            NowEffect = null;
            MonsterEffect Definition = OwnerDefinition.GetEffect(EffectName);
            if (Definition == null)
            {
                return null;
            }

            MonsterScript Script;
            if (!DicScriptByPath.TryGetValue(Definition.ScriptPath, out Script) || Script == null)
            {
                return null;
            }

            int Slot = -1;
            if (IsSlotUsed)
            {
                if (UserId < 0 || UserId >= OwnerCount)
                {
                    return null;
                }

                for (int S = 0; S < OwnerSlotCount && Slot == -1; ++S)
                {
                    if (ArraySlotEffect[UserId * OwnerSlotCount + S] == null)
                    {
                        Slot = S;
                    }
                }

                if (Slot == -1)
                {
                    return null;
                }
            }

            CharacterModel Model = null;
            if (Definition.ModelPath != string.Empty && !DicModelByPath.TryGetValue(Definition.ModelPath, out Model))
            {
                Model = null;
            }

            if (ModelOverride != null)
            {
                Model = ModelOverride;
            }

            ActionEffect NewEffect = new ActionEffect(Definition, OwnerDefinition, Script, Model, this, UserId, Slot);
            if (Slot >= 0)
            {
                ArraySlotEffect[UserId * OwnerSlotCount + Slot] = NewEffect;
            }

            ListEffect.Add(NewEffect);
            NowEffect = NewEffect;
            return NewEffect;
        }

        /// <summary>
        /// CEffectScriptMan::DeleteEffSpt: the effect, its slot and its hit are gone.
        /// </summary>
        public void Delete(ActionEffect DeletedEffect)
        {
            if (DeletedEffect.Slot >= 0)
            {
                ArraySlotEffect[DeletedEffect.UserId * OwnerSlotCount + DeletedEffect.Slot] = null;
            }

            Primitives.Delete(DeletedEffect.Primitive);
            DeletedEffect.Primitive = null;
            if (NowEffect == DeletedEffect)
            {
                NowEffect = null;
            }

            ListEffect.Remove(DeletedEffect);
        }

        public void Clear()
        {
            for (int E = ListEffect.Count - 1; E >= 0; --E)
            {
                Delete(ListEffect[E]);
            }

            NowEffect = null;
        }

        /// <summary>
        /// CEffectScriptMan::ClearEffectFromChrid: every effect of a character.
        /// </summary>
        public void DeleteOwned(int UserId)
        {
            for (int E = ListEffect.Count - 1; E >= 0; --E)
            {
                if (ListEffect[E].UserId == UserId)
                {
                    Delete(ListEffect[E]);
                }
            }
        }

        /// <summary>
        /// CEffectScriptMan::Step: every effect in the order they were started, including the ones started during this step; the ones whose
        /// script ended are gone.
        /// </summary>
        public void Step()
        {
            for (int E = 0; E < ListEffect.Count; ++E)
            {
                ActionEffect ActiveEffect = ListEffect[E];
                ActiveEffect.Step();
                if (ActiveEffect.IsEnded)
                {
                    Delete(ActiveEffect);
                    --E;
                }
            }

            NowEffect = null;
        }

        /// <summary>
        /// SetScriptVect1: the effect in a slot of the character, or the last one started when the slot is -1.
        /// </summary>
        public bool SetWorkVector1(int UserId, int Slot, Vector3 Value)
        {
            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect == null)
            {
                return false;
            }

            ActiveEffect.WorkVector1 = Value;
            return true;
        }

        public bool SetWorkVector2(int UserId, int Slot, Vector3 Value)
        {
            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect == null)
            {
                return false;
            }

            ActiveEffect.WorkVector2 = Value;
            return true;
        }

        /// <summary>
        /// SetScriptTargetId and SetScriptUserId: who the effect goes for, and whose it is.
        /// </summary>
        public void SetTargetId(int UserId, int Slot, int NewTargetId)
        {
            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect != null)
            {
                ActiveEffect.TargetId = NewTargetId;
            }
        }

        public void SetUserId(int UserId, int Slot, int NewUserId)
        {
            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect != null)
            {
                ActiveEffect.UserId = NewUserId;
            }
        }

        /// <summary>
        /// SetValue: a value given as an integer or as the bits of a float.
        /// </summary>
        public bool SetValue(int UserId, int Slot, int Index, int Bits)
        {
            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect == null || Index < 0 || Index >= ActionEffect.ValueCount)
            {
                return false;
            }

            ActiveEffect.SetValue(Index, Bits);
            return true;
        }

        /// <summary>
        /// SetScriptProgNo: the effect in a slot of the character starts another of its programs on its next step.
        /// </summary>
        public bool SetProgram(int UserId, int Slot, int Program)
        {
            if (Slot < 0)
            {
                return false;
            }

            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect == null)
            {
                return false;
            }

            ActiveEffect.ProgramNumber = Program;
            return true;
        }

        /// <summary>
        /// DeleteEffSpt by slot.
        /// </summary>
        public bool DeleteSlot(int UserId, int Slot)
        {
            if (Slot < 0)
            {
                return false;
            }

            ActionEffect ActiveEffect = GetEffect(UserId, Slot);
            if (ActiveEffect != null)
            {
                Delete(ActiveEffect);
            }

            return true;
        }

        private ActionEffect GetEffect(int UserId, int Slot)
        {
            if (Slot < 0)
            {
                return NowEffect;
            }

            if (UserId < 0 || UserId >= OwnerCount || Slot >= OwnerSlotCount)
            {
                return null;
            }

            return ArraySlotEffect[UserId * OwnerSlotCount + Slot];
        }

        /// <summary>
        /// CScene::GetCharacter's position: the player is character 0, the monsters 24 on.
        /// </summary>
        public bool GetCharacterPosition(int CharacterId, out Vector3 Position)
        {
            Position = Vector3.Zero;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                Position = FloorPlayer.Position;
                return true;
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null)
            {
                return GetEventCharacterPosition(CharacterId, out Position);
            }

            Position = ActiveMonster.Position;
            return true;
        }

        /// <summary>
        /// The characters a story event brings have the numbers before the monsters'.
        /// </summary>
        private bool GetEventCharacterPosition(int CharacterId, out Vector3 Position)
        {
            Position = Vector3.Zero;
            if (EventScene == null)
            {
                return false;
            }

            StoryEventObject EventCharacter = EventScene.GetCharacter(CharacterId);
            if (EventCharacter == null)
            {
                return false;
            }

            Position = EventCharacter.GetPosition();
            return true;
        }

        /// <summary>
        /// Where the object a handle of the story event holds is, such as the train its smoke follows.
        /// </summary>
        public bool GetEventObjectPosition(int HandleNumber, out Vector3 Position)
        {
            Position = Vector3.Zero;
            if (EventScene == null)
            {
                return false;
            }

            StoryEventObject EventObject = EventScene.GetHandle(HandleNumber);
            if (EventObject == null)
            {
                return false;
            }

            Position = EventObject.GetPosition();
            return true;
        }

        public bool GetCharacterFacing(int CharacterId, out float Facing)
        {
            Facing = 0f;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                Facing = FloorPlayer.Facing;
                return true;
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null)
            {
                return false;
            }

            Facing = ActiveMonster.Facing;
            return true;
        }

        /// <summary>
        /// The bank of a character's sounds (CScene::GetCharacter's sound_info.se_bank), empty when there is no such character.
        /// </summary>
        public string GetCharacterSoundBank(int CharacterId)
        {
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                return FloorPlayer.Character.SoundBank;
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null)
            {
                return string.Empty;
            }

            return ActiveMonster.Definition.SoundBank;
        }

        /// <summary>
        /// CCharacter2::GetEntryObjectPos(index): where the first entry object of a group (0 to 2) stands, or the character's position when it
        /// has none; false when there is no such character.
        /// </summary>
        public bool GetCharacterEntryPosition(int CharacterId, int Group, out Vector3 Position)
        {
            Position = Vector3.Zero;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                Position = FloorPlayer.GetEntryPosition(Group);
                return true;
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null)
            {
                return false;
            }

            float Size;
            if (Group < ActionEntryObject.GroupTarget || Group > ActionEntryObject.GroupHit
                || !ActiveMonster.GetEntryObjectPosition(Group, 0, out Position, out Size))
            {
                Position = ActiveMonster.Position;
            }

            return true;
        }

        public bool GetFirstEntryPosition(int CharacterId, out Vector3 Position)
        {
            Position = Vector3.Zero;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                Position = FloorPlayer.GetEntryPosition(ActionEntryObject.GroupTarget);
                return true;
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null)
            {
                return false;
            }

            Position = ActiveMonster.GetFirstEntryPosition();
            return true;
        }

        /// <summary>
        /// Where a frame of a character's model stands (GetWorldPosition0).
        /// </summary>
        public bool GetCharacterFramePosition(int CharacterId, string FrameName, out Vector3 Position)
        {
            Position = Vector3.Zero;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                return FloorPlayer.GetFramePosition(FrameName, out Position);
            }

            ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
            if (ActiveMonster == null || !ActiveMonster.Model.HasNode(FrameName))
            {
                return false;
            }

            Position = ActiveMonster.GetFramePosition(FrameName);
            return true;
        }

        /// <summary>
        /// Where a frame of a character's model points, or false without that frame.
        /// </summary>
        public bool GetCharacterFrameDirection(int CharacterId, string FrameName, out Vector3 Direction)
        {
            Matrix FrameWorld = Matrix.Identity;
            bool HasFrame = false;
            ActionCharacter FloorPlayer = Monsters.GetTarget(CharacterId);
            if (FloorPlayer != null)
            {
                HasFrame = FloorPlayer.GetObjectWorld(FrameName, out FrameWorld);
            }
            else
            {
                ActionMonster ActiveMonster = Monsters.GetMonster(CharacterId);
                if (ActiveMonster != null && ActiveMonster.Model.HasNode(FrameName))
                {
                    FrameWorld = ActiveMonster.GetFrameWorld(FrameName);
                    HasFrame = true;
                }
            }

            Direction = Vector3.Normalize(FrameWorld.Backward);
            return HasFrame;
        }
    }
}
