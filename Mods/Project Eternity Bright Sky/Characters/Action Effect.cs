using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One running effect of Dark Cloud 2 (_EFF_SCRIPT): its script (dungeon/eff_script/*.stb, program 200 started on its first step) moves its
    /// own copy of the effect's model, may carry one hit (a CColPrim, owned by the character the effect belongs to) and may start more
    /// effects. The effect ends with its script. Effects drawn with pictures ask for their sprites (_SPT_ASSIGN_SPRITE), name the picture of
    /// their texture block they draw (_SPT_SET_TEXNAME) and set each sprite; the sprites move after the script each tick.
    /// </summary>
    public class ActionEffect : IScriptFunctionHost
    {
        public const int ProgramMain = 200;
        public const int ProgramFinish = 300;
        public const int ProgramRunning = -1;

        /// <summary>
        /// EFF_SPT_VALUE_MAX: the values the starting script hands the effect (_ESM_SET_VALUE).
        /// </summary>
        public const int ValueCount = 8;

        /// <summary>
        /// _CHR_SET_SHOW always fades at this much a tick (CObject::FarClip).
        /// </summary>
        private const float FadeSpeed = 0.1f;
        private const float FadeInStart = 0.0001f;
        private const float IntersectionMargin = 10f;

        public readonly MonsterEffect Definition;
        public readonly IEffectOwner OwnerDefinition;
        public int UserId;
        public readonly int Slot;
        public readonly CharacterModel Model;
        public readonly ActionMotion Motion;
        private readonly ActionEffects Manager;
        private readonly MonsterScriptMachine Machine;
        private readonly int[] ArrayValue;

        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;
        public Vector3 WorkVector1;
        public Vector3 WorkVector2;
        public int TargetId;
        public ActionCollisionPrimitive Primitive;
        public int ProgramNumber;
        public bool IsEnded;

        /// <summary>
        /// The sprites the script asked for, null before; the picture they draw; whether they take the light's colour (_SET_LIGHT_FLAG).
        /// </summary>
        public ActionSprite[] ArraySprite;
        public string TextureName;
        public bool IsLit;

        /// <summary>
        /// The model's colour attribute (_CHR_SET_LIGHT_COLOR), 128 full: its colour, its alpha, and whether it is drawn unlit.
        /// </summary>
        public Vector3 ModelColor;
        public float ModelColorAlpha;
        public bool IsModelUnlit;

        /// <summary>
        /// CEffectScriptMan::Pause(1): its model and sprites go on without its script.
        /// </summary>
        public bool IsScriptPaused;

        /// <summary>
        /// The frames of its model the script hides (_CHR_SET_FRAME_SHOW).
        /// </summary>
        public readonly List<string> ListHiddenNode;

        /// <summary>
        /// Where the model and the sprites are drawn from (_SET_ORIGIN), and whether that follows the target character, or a frame of its
        /// model (_AUTO_SET_OFFSET).
        /// </summary>
        public Vector3 Origin;
        private bool IsAutoOffset;
        private string OffsetFrame;
        private bool IsShown;
        private bool IsFading;
        private float FadeAlpha;

        /// <summary>
        /// The model's world matrix: scaled, then turned about z, x (down for positive angles) and y, as CCharacter2 builds it.
        /// </summary>
        public Matrix World
        {
            get
            {
                return Matrix.CreateScale(Scale) * Matrix.CreateRotationZ(Rotation.Z) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y)
                    * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// How opaque the model draws: its fade while it fades, else whether it is shown.
        /// </summary>
        public float DrawAlpha
        {
            get
            {
                if (IsFading)
                {
                    return Math.Max(0f, FadeAlpha);
                }

                if (IsShown)
                {
                    return 1f;
                }

                return 0f;
            }
        }

        /// <summary>
        /// CEffectScriptMan::CreateEffSpt: a fresh effect whose model waits far below the floor until its script places it.
        /// </summary>
        public ActionEffect(MonsterEffect Definition, IEffectOwner OwnerDefinition, MonsterScript Script, CharacterModel Model, ActionEffects Manager, int UserId,
            int Slot)
        {
            this.Definition = Definition;
            this.OwnerDefinition = OwnerDefinition;
            this.Model = Model;
            this.Manager = Manager;
            this.UserId = UserId;
            this.Slot = Slot;
            Machine = new MonsterScriptMachine(Script);
            ArrayValue = new int[ValueCount];
            Motion = null;
            if (Model != null)
            {
                Motion = new ActionMotion(Definition.ListMotion, Definition.ListMotionName);
            }

            Position = new Vector3(0f, -10000f, 0f);
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
            WorkVector1 = Vector3.Zero;
            WorkVector2 = Vector3.Zero;
            TargetId = -1;
            Primitive = null;
            ProgramNumber = ProgramMain;
            IsEnded = false;
            IsShown = true;
            IsFading = false;
            FadeAlpha = -1f;
            ArraySprite = null;
            TextureName = string.Empty;
            IsLit = false;
            ModelColor = new Vector3(CharacterModel.FullIntensity);
            ModelColorAlpha = CharacterModel.FullIntensity;
            IsModelUnlit = false;
            IsScriptPaused = false;
            ListHiddenNode = new List<string>();
            Origin = Vector3.Zero;
            IsAutoOffset = false;
            OffsetFrame = string.Empty;
        }

        /// <summary>
        /// CEffectScriptMan::Draw's offset: the origin, from the target character (or its frame) when the effect follows it.
        /// </summary>
        public Vector3 GetDrawOffset()
        {
            Vector3 Offset = Vector3.Zero;
            if (IsAutoOffset && Manager.GetCharacterPosition(TargetId, out Offset) && OffsetFrame != string.Empty)
            {
                Vector3 FramePosition;
                if (Manager.GetCharacterFramePosition(TargetId, OffsetFrame, out FramePosition))
                {
                    Offset = FramePosition;
                }
            }

            return Offset + Origin;
        }

        public void SetValue(int Index, int Bits)
        {
            if (Index >= 0 && Index < ValueCount)
            {
                ArrayValue[Index] = Bits;
            }
        }

        /// <summary>
        /// One tick of CEffectScriptMan::Step: the script starts or goes on (an effect whose script ends on its first run is gone at once), then
        /// the model moves while it can be seen; the effect ends with its script.
        /// </summary>
        public void Step()
        {
            if (ProgramNumber != ProgramRunning)
            {
                if (Machine.HasProgram(ProgramNumber))
                {
                    Machine.Run(ProgramNumber, this, null);
                    if (Machine.IsEnd)
                    {
                        IsEnded = true;
                        return;
                    }

                    ProgramNumber = ProgramRunning;
                }
            }
            else if (!IsScriptPaused)
            {
                Machine.Resume(this, null);
            }

            if (Motion != null && CheckDraw())
            {
                Motion.NormalDrive();
            }

            StepFade();

            if (ArraySprite != null)
            {
                foreach (ActionSprite ActiveSprite in ArraySprite)
                {
                    ActiveSprite.Step();
                }
            }

            if (Machine.IsEnd)
            {
                IsEnded = true;
            }
        }

        /// <summary>
        /// CObject::CheckDraw: a fading model moves until it has faded out, another while it is shown.
        /// </summary>
        private bool CheckDraw()
        {
            if (IsFading)
            {
                return FadeAlpha != 0f;
            }

            return IsShown;
        }

        /// <summary>
        /// CObject::FarClip's fade, once a tick.
        /// </summary>
        private void StepFade()
        {
            if (FadeAlpha < 0f)
            {
                if (IsShown)
                {
                    FadeAlpha = 1f;
                }
                else
                {
                    FadeAlpha = 0f;
                }
            }

            if (!IsFading)
            {
                return;
            }

            if (IsShown)
            {
                FadeAlpha = Math.Min(1f, FadeAlpha + FadeSpeed);
            }
            else
            {
                FadeAlpha = Math.Max(0f, FadeAlpha - FadeSpeed);
            }
        }

        /// <summary>
        /// The effect script functions (effscript.cpp's ext_func), by number. Results go back through the arguments that are references.
        /// </summary>
        public void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            int A = FirstArgument;

            switch (Function)
            {
                case 0: // _ZERO_VECTOR
                    SetVector(Machine, A, Vector3.Zero);
                    break;

                case 1: // _NORMAL_VECTOR
                    Vector3 Normal = GetReferencedVector(Machine, A);
                    if (Normal.LengthSquared() > 0f)
                    {
                        Normal.Normalize();
                    }

                    SetVector(Machine, A, Normal);
                    break;

                case 2: // _COPY_VECTOR
                    SetVector(Machine, A, GetVector(Machine, A + 3));
                    break;

                case 3: // _ADD_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) + GetVector(Machine, A + 3));
                    break;

                case 4: // _SUB_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) - GetVector(Machine, A + 3));
                    break;

                case 5: // _SCALE_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) * Machine.GetFloat(A + 3));
                    break;

                case 6: // _DIV_VECTOR(x, y, z, divisor): in place, nothing for 0
                    if (ArgumentCount == 4 && Machine.GetFloat(A + 3) != 0f)
                    {
                        SetVector(Machine, A, GetReferencedVector(Machine, A) / Machine.GetFloat(A + 3));
                    }

                    break;

                case 7: // _DIST_VECTOR(vector, out): its length
                    if (ArgumentCount == 4)
                    {
                        Machine.SetFloat(A + 3, GetVector(Machine, A).Length());
                    }

                    break;

                case 8: // _DIST_VECTOR2(from, to, out)
                    if (ArgumentCount == 7)
                    {
                        Machine.SetFloat(A + 6, Vector3.Distance(GetVector(Machine, A), GetVector(Machine, A + 3)));
                    }

                    break;

                case 10: // _ATAN2F(y, x, out)
                    if (ArgumentCount == 3)
                    {
                        Machine.SetFloat(A + 2, (float)Math.Atan2(Machine.GetFloat(A), Machine.GetFloat(A + 1)));
                    }

                    break;

                case 11: // _ANGLE_CMP(a, b, tolerance, out): mgAngleCmp
                    if (ArgumentCount == 4)
                    {
                        Machine.SetInteger(A + 3, CompareAngles(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2)));
                    }

                    break;

                case 12: // _ANGLE_LIMIT(angle): in place
                    if (ArgumentCount == 1)
                    {
                        Machine.SetFloat(A, ActionSprite.AngleLimit(Machine.GetReferencedFloat(A)));
                    }

                    break;

                case 13: // _GET_RAND(range, out): from 0 up to the range, a float for a float range, else an integer
                    if (ArgumentCount == 2)
                    {
                        SetRandom(Machine, A);
                    }

                    break;

                case 14: // _GET_REF_ROT(from, to, yaw) or (from, to, pitch, yaw, 0)
                    SetRotationToward(Machine, A, ArgumentCount);
                    break;

                case 15: // _GET_DIR_VECTOR
                    if (ArgumentCount == 6)
                    {
                        SetVector(Machine, A + 3, GetDirection(GetVector(Machine, A)));
                    }

                    break;

                case 50: // _SET_ORIGIN
                    Origin = GetVector(Machine, A);
                    break;

                case 51: // _GET_ORIGIN
                    if (ArgumentCount == 3)
                    {
                        SetVector(Machine, A, Origin);
                    }

                    break;

                case 52: // _AUTO_SET_OFFSET(on[, frame])
                    IsAutoOffset = Machine.GetInteger(A) != 0;
                    OffsetFrame = string.Empty;
                    if (ArgumentCount >= 2)
                    {
                        OffsetFrame = Machine.GetString(A + 1);
                    }

                    break;

                case 53: // _GET_WORK_VECT1
                    SetVector(Machine, A, WorkVector1);
                    break;

                case 54: // _GET_WORK_VECT2
                    SetVector(Machine, A, WorkVector2);
                    break;

                case 55: // _GET_TARGET_ID
                    Machine.SetInteger(A, TargetId);
                    break;

                case 56: // _GET_USER_ID
                    Machine.SetInteger(A, UserId);
                    break;

                case 57: // _GET_VALUE: as an integer or a float by the kind of the variable it goes into
                    GetValue(Machine, A);
                    break;

                case 58: // _SET_VALUE
                    SetScriptValue(Machine, A);
                    break;

                case 100: // _CHR_SET_SHOW
                    SetShow(Machine, A, ArgumentCount);
                    break;

                case 101: // _CHR_GET_SHOW
                    Machine.SetInteger(A, BoolToInteger(IsShown));
                    break;

                case 102: // _CHR_SET_POS
                    Position = GetVector(Machine, A);
                    break;

                case 103: // _CHR_GET_POS
                    SetVector(Machine, A, Position);
                    break;

                case 104: // _CHR_SET_ROT
                    SetRotation(Machine, A, ArgumentCount);
                    break;

                case 105: // _CHR_GET_ROT
                    SetVector(Machine, A, Rotation);
                    break;

                case 251: // _GET_EOH_POS(handle, &x, &y, &z)
                    Vector3 ObjectPosition;
                    if (Manager.GetEventObjectPosition(Machine.GetInteger(A), out ObjectPosition))
                    {
                        SetVector(Machine, A + 1, ObjectPosition);
                    }

                    break;

                case 106: // _CHR_SET_SCALE
                    Scale = GetVector(Machine, A);
                    break;

                case 107: // _CHR_GET_SCALE
                    SetVector(Machine, A, Scale);
                    break;

                case 108: // _CHR_SET_MOTION
                    SetMotion(Machine, A, ArgumentCount);
                    break;

                case 110: // _CHR_GET_DIR_VECTOR
                    SetVector(Machine, A, GetFacingDirection());
                    break;

                case 111: // _CHR_GET_REF_ROT
                    GetReferenceRotation(Machine, A, ArgumentCount);
                    break;

                case 200: // _SCN_GET_CHR_POS
                    Vector3 CharacterPosition;
                    if (Manager.GetCharacterPosition(Machine.GetInteger(A), out CharacterPosition))
                    {
                        SetVector(Machine, A + 1, CharacterPosition);
                    }

                    break;

                case 201: // _SCN_GET_CHR_ROT
                    GetCharacterRotation(Machine, A, ArgumentCount);
                    break;

                case 202: // _SCN_GET_CHR_FRM_POS
                    Vector3 FramePosition;
                    if (ArgumentCount == 5 && Manager.GetCharacterFramePosition(Machine.GetInteger(A), Machine.GetString(A + 1), out FramePosition))
                    {
                        SetVector(Machine, A + 2, FramePosition);
                    }

                    break;

                case 233: // _SCN_GET_CHR_FRM_ROT(character, frame, out): the angles of the way the frame points
                    Vector3 FrameDirection;
                    if (Manager.GetCharacterFrameDirection(Machine.GetInteger(A), Machine.GetString(A + 1), out FrameDirection))
                    {
                        float Flat = new Vector2(FrameDirection.X, FrameDirection.Z).Length();
                        float Pitch = -(float)Math.Atan2(FrameDirection.Y, Flat);
                        SetVector(Machine, A + 2, new Vector3(Pitch, (float)Math.Atan2(FrameDirection.X, FrameDirection.Z), 0f));
                    }

                    break;

                case 231: // _SCN_GET_CHR_ENTOBJ_POS(character, group, out)
                    Vector3 EntryPosition;
                    if (ArgumentCount == 5 && Manager.GetCharacterEntryPosition(Machine.GetInteger(A), Machine.GetInteger(A + 1), out EntryPosition))
                    {
                        SetVector(Machine, A + 2, EntryPosition);
                    }

                    break;

                case 234: // _SCN_GET_ENTRY_OBJ_POS(character, 0, out): the first entry object, whatever its group
                    Vector3 FirstEntryPosition;
                    if (Manager.GetFirstEntryPosition(Machine.GetInteger(A), out FirstEntryPosition))
                    {
                        SetVector(Machine, A + 2, FirstEntryPosition);
                    }

                    break;

                case 203: // _INTERSECTION_POINT
                    GetIntersectionPoint(Machine, A, ArgumentCount);
                    break;

                case 210: // _COLPRIM_CREATE
                    CreatePrimitive(Machine, A, ArgumentCount);
                    break;

                case 211: // _COLPRIM_SET_COORD
                    SetPrimitiveCoord(Machine, A, ArgumentCount);
                    break;

                case 212: // _COLPRIM_DELETE
                    Manager.Primitives.Delete(Primitive);
                    Primitive = null;
                    break;

                case 213: // _COLPRIM_GET_HITCNT
                    if (Primitive != null)
                    {
                        Machine.SetInteger(A, Primitive.HitNumber);
                    }

                    break;

                case 215: // _COLPRIM_GET_HIT_POS(&x, &y, &z): where the shell struck
                    if (Primitive != null)
                    {
                        SetVector(Machine, A, Primitive.HitPosition);
                    }

                    break;

                case 216: // _COLPRIM_GET_GIFT(first, second, third): the Gift Capsule's items go with the hit
                    if (Primitive != null)
                    {
                        for (int G = 0; G < PartyBagSlot.GiftItemCount; ++G)
                        {
                            Primitive.ArrayGift[G] = Machine.GetInteger(A + G);
                        }

                        Primitive.HasGift = true;
                    }

                    break;

                case 214: // _COLPRIM_SET_DAMAGE
                    if (Primitive != null)
                    {
                        Primitive.Damage = Machine.GetInteger(A);
                    }

                    break;

                case 217: // _COLPRIM_GET_REVCNT(&sent back, &x, &y, &z)
                    if (Primitive != null)
                    {
                        Machine.SetInteger(A, 0);
                        if (Primitive.IsSentBack)
                        {
                            Machine.SetInteger(A, 1);
                        }

                        if (ArgumentCount == 4)
                        {
                            SetVector(Machine, A + 1, Primitive.SentBackVector);
                        }
                    }

                    break;

                case 240: // _ES_CREATE
                    CreateEffect(Machine, A, ArgumentCount);
                    break;

                case 241: // _ES_SET_VECT1
                    if (ArgumentCount == 3)
                    {
                        Manager.SetWorkVector1(UserId, -1, GetVector(Machine, A));
                    }
                    else if (ArgumentCount == 4)
                    {
                        Manager.SetWorkVector1(UserId, Machine.GetInteger(A), GetVector(Machine, A + 1));
                    }

                    break;

                case 242: // _ES_SET_VECT2
                    if (ArgumentCount == 3)
                    {
                        Manager.SetWorkVector2(UserId, -1, GetVector(Machine, A));
                    }
                    else if (ArgumentCount == 4)
                    {
                        Manager.SetWorkVector2(UserId, Machine.GetInteger(A), GetVector(Machine, A + 1));
                    }

                    break;

                case 245: // _ES_SET_VALUE([slot,] index, value): the last effect started without a slot, an integer or a float's bits
                    SetEffectValue(Machine, A, ArgumentCount);
                    break;

                case 220: // _MON_SE_PLAY
                    if (UserId > -1)
                    {
                        PlaySound(Machine, A, ArgumentCount, Manager.GetCharacterSoundBank(UserId), 1);
                    }

                    break;

                case 221: // _MON_SE_STOP
                    if (UserId > -1)
                    {
                        StopSound(Manager.GetCharacterSoundBank(UserId), Machine.GetInteger(A));
                    }

                    break;

                case 222: // _BTL_SE_PLAY
                    PlaySound(Machine, A, ArgumentCount, Manager.BattleSoundBank, 1);
                    break;

                case 223: // _BTL_SE_STOP
                    StopSound(Manager.BattleSoundBank, Machine.GetInteger(A));
                    break;

                case 224: // _BSE_SE_PLAY
                    if (Manager.Sounds != null)
                    {
                        Manager.Sounds.Play(Manager.BaseSoundBank, Machine.GetInteger(A));
                    }

                    break;

                case 225: // _BSE_SE_STOP
                    StopSound(Manager.BaseSoundBank, Machine.GetInteger(A));
                    break;

                case 226: // _MON_SE_PLAY2
                    if (ArgumentCount == 2 || ArgumentCount == 5)
                    {
                        PlaySound(Machine, A + 1, ArgumentCount - 1, Manager.GetCharacterSoundBank(Machine.GetInteger(A)), 1);
                    }

                    break;

                case 227: // _MON_SE_STOP2
                    StopSound(Manager.GetCharacterSoundBank(Machine.GetInteger(A)), Machine.GetInteger(A + 1));
                    break;

                case 136: // _CHR_SET_LIGHT_COLOR
                    SetModelColor(Machine, A, ArgumentCount);
                    break;

                case 230: // _SET_LIGHT_FLAG
                    IsLit = Machine.GetInteger(A) != 0;
                    break;

                case 109: // _CHR_SET_MOT_STEP(speed)
                    if (Motion != null)
                    {
                        Motion.StepRate = Machine.GetFloat(A);
                    }

                    break;

                case 133: // _CHR_GET_MOT_WAIT(&progress)
                    if (Motion != null)
                    {
                        Machine.SetFloat(A, Motion.FrameRatio);
                    }

                    break;

                case 252: // _CHR_SET_FRAME_SHOW(frame, shown, attributes): the frame's drawing, the only attribute a script names
                    ListHiddenNode.Remove(Machine.GetString(A));
                    if (Machine.GetInteger(A + 1) == 0)
                    {
                        ListHiddenNode.Add(Machine.GetString(A));
                    }

                    break;

                case 253: // _CHR_CHK_MOT_END: whether the effect's model reached the end of its motion; nothing without a model
                    if (ArgumentCount == 1 && Motion != null)
                    {
                        Machine.SetInteger(A, BoolToInteger(Motion.CheckMotionEnd()));
                    }

                    break;

                default:
                    if (Function >= 150 && Function <= 186)
                    {
                        CallSpriteFunction(Machine, Function, A, ArgumentCount);
                    }
                    else
                    {
                        Manager.AddUnknownFunction(Function);
                    }

                    break;

            }
        }

        /// <summary>
        /// _CHR_SET_LIGHT_COLOR: the model's colour and alpha (SetAttrParam with MG_FRAME_ATTR_COLOR), and with a fifth value whether it is
        /// unlit (MG_FRAME_ATTR_NO_LIGHT). Nothing without a model.
        /// </summary>
        private void SetModelColor(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if ((ArgumentCount != 4 && ArgumentCount != 5) || Model == null)
            {
                return;
            }

            ModelColor = new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
            ModelColorAlpha = Machine.GetFloat(A + 3);
            if (ArgumentCount == 5)
            {
                IsModelUnlit = Machine.GetInteger(A + 4) != 0;
            }
        }

        /// <summary>
        /// _MON_SE_PLAY and the like: an entry of a bank, from a position when three more values follow (sndGetVolPan), else at full volume.
        /// </summary>
        private void PlaySound(MonsterScriptMachine Machine, int A, int ArgumentCount, string Bank, int PlainCount)
        {
            if (Manager.Sounds == null)
            {
                return;
            }

            if (ArgumentCount == PlainCount)
            {
                Manager.Sounds.Play(Bank, Machine.GetInteger(A));
            }
            else if (ArgumentCount == PlainCount + 3)
            {
                Manager.Sounds.Play(Bank, Machine.GetInteger(A), GetVector(Machine, A + 1));
            }
        }

        private void StopSound(string Bank, int SoundNumber)
        {
            if (Manager.Sounds != null)
            {
                Manager.Sounds.Stop(Bank, SoundNumber);
            }
        }

        /// <summary>
        /// The _SPT functions (150 to 186). Most set a range of sprites: the first, the values, then how many when the call gives one more argument.
        /// A range past the sprites stops where they end.
        /// </summary>
        private void CallSpriteFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            int First = Machine.GetInteger(A);

            switch (Function)
            {
                case 150: // _SPT_ASSIGN_SPRITE(count[, ok])
                    AssignSprites(Machine, A, ArgumentCount);
                    break;

                case 151: // _SPT_DELETE_SPRITE
                    ArraySprite = null;
                    break;

                case 152: // _SPT_SET_TEXNAME
                    TextureName = Machine.GetString(A);
                    break;

                case 153: // _SPT_SET_ALPHAB(first, mode[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.Blend = Machine.GetInteger(A + 1);
                    }

                    break;

                case 154: // _SPT_INIT_SPRITE(first[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 1, ArgumentCount, 2)))
                    {
                        ActiveSprite.Initialize();
                    }

                    break;

                case 155: // _SPT_SET_DRAW_FLAG(first, flag[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.IsDrawn = Machine.GetInteger(A + 1) != 0;
                    }

                    break;

                case 156: // _SPT_GET_DRAW_FLAG(index, out)
                    ActionSprite DrawnSprite = GetSprite(First);
                    if (DrawnSprite != null)
                    {
                        Machine.SetInteger(A + 1, BoolToInteger(DrawnSprite.IsDrawn));
                    }

                    break;

                case 157: // _SPT_SET_UV_SIZE(first, u, v, w, h[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 5, ArgumentCount, 6)))
                    {
                        ActiveSprite.SourceRectangle = GetVector4(Machine, A + 1);
                    }

                    break;

                case 158: // _SPT_SET_PUT_SIZE(first, w, h[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 3, ArgumentCount, 4)))
                    {
                        ActiveSprite.PutSize = GetVector2(Machine, A + 1);
                    }

                    break;

                case 159: // _SPT_SET_POS(first, position[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        ActiveSprite.Position = GetVector(Machine, A + 1);
                    }

                    break;

                case 160: // _SPT_GET_POS(index, x, y, z)
                    ActionSprite PlacedSprite = GetSprite(First);
                    if (PlacedSprite != null)
                    {
                        SetVector(Machine, A + 1, PlacedSprite.Position);
                    }

                    break;

                case 161: // _SPT_SET_ROTZ(first, angle[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.RotationZ = Machine.GetFloat(A + 1);
                    }

                    break;

                case 162: // _SPT_GET_ROTZ(index, out)
                    ActionSprite TurnedSprite = GetSprite(First);
                    if (TurnedSprite != null)
                    {
                        Machine.SetFloat(A + 1, TurnedSprite.RotationZ);
                    }

                    break;

                case 163: // _SPT_SET_SCALE(first, x, y[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 3, ArgumentCount, 4)))
                    {
                        ActiveSprite.Scale = GetVector2(Machine, A + 1);
                    }

                    break;

                case 164: // _SPT_GET_SCALE(index, x, y)
                    ActionSprite ScaledSprite = GetSprite(First);
                    if (ScaledSprite != null)
                    {
                        Machine.SetFloat(A + 1, ScaledSprite.Scale.X);
                        Machine.SetFloat(A + 2, ScaledSprite.Scale.Y);
                    }

                    break;

                case 165: // _SPT_SET_COLOR(first, r, g, b, a[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 5, ArgumentCount, 6)))
                    {
                        ActiveSprite.Color = GetVector4(Machine, A + 1);
                    }

                    break;

                case 166: // _SPT_GET_COLOR(index, r, g, b, a)
                    ActionSprite ColoredSprite = GetSprite(First);
                    if (ColoredSprite != null)
                    {
                        Machine.SetFloat(A + 1, ColoredSprite.Color.X);
                        Machine.SetFloat(A + 2, ColoredSprite.Color.Y);
                        Machine.SetFloat(A + 3, ColoredSprite.Color.Z);
                        Machine.SetFloat(A + 4, ColoredSprite.Color.W);
                    }

                    break;

                case 167: // _SPT_VAN_SET_POS(first, position, velocity, acceleration[, count]): each next sprite one step further
                    Vector3 SeriesPosition = GetVector(Machine, A + 1);
                    Vector3 SeriesVelocity = GetVector(Machine, A + 4);
                    Vector3 SeriesAcceleration = GetVector(Machine, A + 7);
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 10, ArgumentCount, 11)))
                    {
                        ActiveSprite.Position = SeriesPosition;
                        SeriesPosition += SeriesVelocity;
                        SeriesVelocity += SeriesAcceleration;
                    }

                    break;

                case 168: // _SPT_VAN_SET_ROT(first, angle, velocity, acceleration[, count])
                    float SeriesAngle = Machine.GetFloat(A + 1);
                    float SeriesTurn = Machine.GetFloat(A + 2);
                    float SeriesTurnChange = Machine.GetFloat(A + 3);
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        SeriesAngle = ActionSprite.AngleLimit(SeriesAngle);
                        ActiveSprite.RotationZ = SeriesAngle;
                        SeriesAngle += SeriesTurn;
                        SeriesTurn += SeriesTurnChange;
                    }

                    break;

                case 169: // _SPT_ADD_POS(first, offset[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        ActiveSprite.Position += GetVector(Machine, A + 1);
                    }

                    break;

                case 170: // _SPT_ADD_ROTZ(first, angle[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.RotationZ = ActionSprite.AngleLimit(ActiveSprite.RotationZ + Machine.GetFloat(A + 1));
                    }

                    break;

                case 171: // _SPT_ADD_COLOR(first, r, g, b, a[, count]), kept within 0 to 255
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 5, ArgumentCount, 6)))
                    {
                        ActiveSprite.Color = Vector4.Clamp(ActiveSprite.Color + GetVector4(Machine, A + 1), Vector4.Zero, new Vector4(255f, 255f, 255f, 255f));
                    }

                    break;

                case 172: // _SPT_WORLD_ROT(first, angle[, count]): the positions turned about y around the origin
                    Matrix Turn = Matrix.CreateRotationY(Machine.GetFloat(A + 1));
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.Position = Vector3.Transform(ActiveSprite.Position, Turn);
                    }

                    break;

                case 173: // _SPT_SET_LIFE does nothing
                    break;

                case 174: // _SPT_SET_VELO_POS(first, velocity[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        ActiveSprite.PositionVelocity = GetVector(Machine, A + 1);
                    }

                    break;

                case 175: // _SPT_SET_ACC_POS(first, acceleration[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        ActiveSprite.PositionAcceleration = GetVector(Machine, A + 1);
                    }

                    break;

                case 176: // _SPT_SET_VELO_ROTZ(first, velocity[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.RotationVelocity = Machine.GetFloat(A + 1);
                    }

                    break;

                case 177: // _SPT_SET_ACC_ROTZ(first, acceleration[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 2, ArgumentCount, 3)))
                    {
                        ActiveSprite.RotationAcceleration = Machine.GetFloat(A + 1);
                    }

                    break;

                case 178: // _SPT_SET_VELO_COL(first, r, g, b, a[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 5, ArgumentCount, 6)))
                    {
                        ActiveSprite.ColorVelocity = GetVector4(Machine, A + 1);
                    }

                    break;

                case 179: // _SPT_SET_ACC_COL(first, r, g, b, a[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 5, ArgumentCount, 6)))
                    {
                        ActiveSprite.ColorAcceleration = GetVector4(Machine, A + 1);
                    }

                    break;

                case 180: // _SPT_SET_BLINKING(first, r, g, b, a, speed[, count]): the phase starts again
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 6, ArgumentCount, 7)))
                    {
                        ActiveSprite.BlinkAmplitude = GetVector4(Machine, A + 1);
                        ActiveSprite.BlinkSpeed = Machine.GetFloat(A + 5);
                        ActiveSprite.BlinkPhase = 0f;
                    }

                    break;

                case 181: // _SPT_VAN_SET_COL(first, colour, velocity, acceleration[, count]); the game reads a count when there is none
                    Vector4 SeriesColor = GetVector4(Machine, A + 1);
                    Vector4 SeriesColorVelocity = GetVector4(Machine, A + 5);
                    Vector4 SeriesColorAcceleration = GetVector4(Machine, A + 9);
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 13, ArgumentCount, 14)))
                    {
                        ActiveSprite.Color = SeriesColor;
                        SeriesColor += SeriesColorVelocity;
                        SeriesColorVelocity += SeriesColorAcceleration;
                    }

                    break;

                case 182: // _SPT_SET_VELO_SCL(first, x, y[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 3, ArgumentCount, 4)))
                    {
                        ActiveSprite.ScaleVelocity = GetVector2(Machine, A + 1);
                    }

                    break;

                case 183: // _SPT_SET_ACC_SCL(first, x, y[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 3, ArgumentCount, 4)))
                    {
                        ActiveSprite.ScaleAcceleration = GetVector2(Machine, A + 1);
                    }

                    break;

                case 184: // _SPT_VAN_SET_SCL(first, x, y, vx, vy, ax, ay[, count])
                    Vector2 SeriesScale = GetVector2(Machine, A + 1);
                    Vector2 SeriesScaleVelocity = GetVector2(Machine, A + 3);
                    Vector2 SeriesScaleAcceleration = GetVector2(Machine, A + 5);
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 7, ArgumentCount, 8)))
                    {
                        ActiveSprite.Scale = SeriesScale;
                        SeriesScale += SeriesScaleVelocity;
                        SeriesScaleVelocity += SeriesScaleAcceleration;
                    }

                    break;

                case 185: // _SPT_SCALE_CONV(first, x, y, divisor[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 4, ArgumentCount, 5)))
                    {
                        ActiveSprite.ScaleTarget = GetVector2(Machine, A + 1);
                        ActiveSprite.ScaleDivisor = Machine.GetFloat(A + 3);
                    }

                    break;

                case 186: // _SPT_COLOR_CONV(first, r, g, b, a, divisor[, count])
                    foreach (ActionSprite ActiveSprite in GetSprites(First, GetCount(Machine, A + 6, ArgumentCount, 7)))
                    {
                        ActiveSprite.ColorTarget = GetVector4(Machine, A + 1);
                        ActiveSprite.ColorDivisor = Machine.GetFloat(A + 5);
                    }

                    break;
            }
        }

        /// <summary>
        /// _SPT_ASSIGN_SPRITE: the sprites, once; with a second argument it says whether they were given.
        /// </summary>
        private void AssignSprites(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if ((ArgumentCount != 1 && ArgumentCount != 2) || ArraySprite != null)
            {
                return;
            }

            int Count = Machine.GetInteger(A);
            if (Count <= 0)
            {
                if (ArgumentCount >= 2)
                {
                    Machine.SetInteger(A + 1, 0);
                }

                return;
            }

            ArraySprite = new ActionSprite[Count];
            for (int S = 0; S < Count; ++S)
            {
                ArraySprite[S] = new ActionSprite();
            }

            if (ArgumentCount >= 2)
            {
                Machine.SetInteger(A + 1, 1);
            }
        }

        /// <summary>
        /// The count of a range, read when the call has at least CountArgumentCount arguments, else 1.
        /// </summary>
        private static int GetCount(MonsterScriptMachine Machine, int CountArgument, int ArgumentCount, int CountArgumentCount)
        {
            if (ArgumentCount >= CountArgumentCount)
            {
                return Machine.GetInteger(CountArgument);
            }

            return 1;
        }

        private ActionSprite GetSprite(int Index)
        {
            if (ArraySprite == null || Index < 0 || Index >= ArraySprite.Length)
            {
                return null;
            }

            return ArraySprite[Index];
        }

        /// <summary>
        /// The sprites First to First + Count - 1 that exist (GetSpritePtr stops the range at the first one that does not).
        /// </summary>
        private List<ActionSprite> GetSprites(int First, int Count)
        {
            List<ActionSprite> ListRange = new List<ActionSprite>();
            for (int S = First; S < First + Count; ++S)
            {
                ActionSprite ActiveSprite = GetSprite(S);
                if (ActiveSprite == null)
                {
                    break;
                }

                ListRange.Add(ActiveSprite);
            }

            return ListRange;
        }

        private static Vector2 GetVector2(MonsterScriptMachine Machine, int A)
        {
            return new Vector2(Machine.GetFloat(A), Machine.GetFloat(A + 1));
        }

        private static Vector4 GetVector4(MonsterScriptMachine Machine, int A)
        {
            return new Vector4(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3));
        }

        /// <summary>
        /// _GET_DIR_VECTOR: the unit vector the rotation points (0, 0, 1) at, turned about x (positive is down) then about y.
        /// </summary>
        public static Vector3 GetDirection(Vector3 Angles)
        {
            float CosineX = (float)Math.Cos(Angles.X);
            return new Vector3(CosineX * (float)Math.Sin(Angles.Y), -(float)Math.Sin(Angles.X), CosineX * (float)Math.Cos(Angles.Y));
        }

        private void GetValue(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            if (Index < 0 || Index >= ValueCount)
            {
                return;
            }

            MonsterScriptValue.ValueKinds Kind = Machine.GetReferencedKind(A + 1);
            if (Kind == MonsterScriptValue.ValueKinds.Integer)
            {
                Machine.SetInteger(A + 1, ArrayValue[Index]);
            }
            else if (Kind == MonsterScriptValue.ValueKinds.Float)
            {
                Machine.SetFloat(A + 1, BitConverter.Int32BitsToSingle(ArrayValue[Index]));
            }
        }

        private void SetScriptValue(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            MonsterScriptValue.ValueKinds Kind = Machine.GetKind(A + 1);
            if (Kind == MonsterScriptValue.ValueKinds.Float)
            {
                SetValue(Index, BitConverter.SingleToInt32Bits(Machine.GetFloat(A + 1)));
            }
            else
            {
                SetValue(Index, Machine.GetInteger(A + 1));
            }
        }

        /// <summary>
        /// _CHR_SET_SHOW(show[, fade[, speed]]): the model fades in or out at 0.1 a tick, starting from nothing or from fully seen when asked.
        /// The speed argument is read and not used.
        /// </summary>
        private void SetShow(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Model == null)
            {
                return;
            }

            bool IsShow = Machine.GetInteger(A) != 0;
            bool IsFadeStart = false;
            if (ArgumentCount >= 2)
            {
                IsFadeStart = Machine.GetInteger(A + 1) == 1;
            }

            IsShown = IsShow;
            IsFading = true;
            if (IsFadeStart && IsShow)
            {
                FadeAlpha = FadeInStart;
            }
            else if (IsFadeStart)
            {
                FadeAlpha = 1f;
            }
        }

        /// <summary>
        /// _CHR_SET_ROT(x, y, z[, steps]): a part of the way to the rotation, each angle the short way round.
        /// </summary>
        private void SetRotation(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Model == null)
            {
                return;
            }

            int Steps = 1;
            if (ArgumentCount >= 4)
            {
                Steps = Machine.GetInteger(A + 3);
            }

            Vector3 Wanted = GetVector(Machine, A);
            Vector3 Turn = new Vector3(MathHelper.WrapAngle(Wanted.X - Rotation.X), MathHelper.WrapAngle(Wanted.Y - Rotation.Y),
                MathHelper.WrapAngle(Wanted.Z - Rotation.Z)) / Steps;
            Rotation = new Vector3(MathHelper.WrapAngle(Rotation.X + Turn.X), MathHelper.WrapAngle(Rotation.Y + Turn.Y), MathHelper.WrapAngle(Rotation.Z + Turn.Z));
        }

        /// <summary>
        /// _CHR_SET_MOTION(name[, step[, mode]]): the model's next motion, with its own step unless one is given.
        /// </summary>
        private void SetMotion(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Motion == null)
            {
                return;
            }

            float Step = -1f;
            int Mode = 0;
            if (ArgumentCount >= 2)
            {
                Step = Machine.GetFloat(A + 1);
            }

            if (ArgumentCount >= 3)
            {
                Mode = Machine.GetInteger(A + 2);
            }

            Motion.SetMotion(Machine.GetString(A), Mode);
            if (Step >= 0f)
            {
                Motion.StepRate = Step;
            }
        }

        /// <summary>
        /// _CHR_GET_REF_ROT(x, y, z, yaw) or (x, y, z, pitch, yaw, roll): the angles from the model to a point, pitch positive downward.
        /// </summary>
        private void GetReferenceRotation(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Model == null || (ArgumentCount != 4 && ArgumentCount != 6))
            {
                return;
            }

            Vector3 Direction = GetVector(Machine, A) - Position;
            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            float Yaw = (float)Math.Atan2(Direction.X, Direction.Z);
            if (ArgumentCount == 4)
            {
                Machine.SetFloat(A + 3, Yaw);
                return;
            }

            float Pitch = -(float)Math.Atan2(Direction.Y, Math.Sqrt(Direction.X * Direction.X + Direction.Z * Direction.Z));
            SetVector(Machine, A + 3, new Vector3(Pitch, Yaw, 0f));
        }

        /// <summary>
        /// _SCN_GET_CHR_ROT(character, yaw) or (character, x, y, z).
        /// </summary>
        private void GetCharacterRotation(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            float Facing;
            if (!Manager.GetCharacterFacing(Machine.GetInteger(A), out Facing))
            {
                return;
            }

            if (ArgumentCount == 2)
            {
                Machine.SetFloat(A + 1, Facing);
            }
            else if (ArgumentCount == 4)
            {
                SetVector(Machine, A + 1, new Vector3(0f, Facing, 0f));
            }
        }

        /// <summary>
        /// _INTERSECTION_POINT(mask, start, end, ...): where the move from start to end first meets the floor through the mask (CheckHit),
        /// with the bounced direction when asked: the triangle's index or -1, then its area kind and foot sound (not kept).
        /// </summary>
        private void GetIntersectionPoint(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount < 8 || ArgumentCount > 16)
            {
                return;
            }

            int Mode = Machine.GetInteger(A);
            Vector3 Start = GetVector(Machine, A + 1);
            Vector3 End = GetVector(Machine, A + 4);
            int Output = A + 7;

            Vector3 HitPosition = Vector3.Zero;
            Vector3 Reflection = Vector3.Zero;
            int HitNumber = -1;
            int PieceNumber;
            Vector3 HitNormal;
            Vector3 FoundPosition;
            if (Manager.Collision != null && Manager.Collision.GetSurfaceHit(Start, End - Start, Mode, out FoundPosition, out PieceNumber, out HitNormal))
            {
                HitNumber = 0;
                HitPosition = FoundPosition;
                Vector3 Incoming = HitPosition - Start;
                Reflection = Incoming - 2f * Vector3.Dot(Incoming, HitNormal) * HitNormal;
                if (Reflection.LengthSquared() > 0f)
                {
                    Reflection.Normalize();
                }
            }

            if (ArgumentCount >= 14)
            {
                SetVector(Machine, Output, HitPosition);
                SetVector(Machine, Output + 3, Reflection);
                Output += 6;
            }
            else if (ArgumentCount >= 11)
            {
                SetVector(Machine, Output, HitPosition);
                Output += 3;
            }

            Machine.SetInteger(Output, HitNumber);
        }

        private void SetEffectValue(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            int Slot = -1;
            if (ArgumentCount == 3)
            {
                Slot = Machine.GetInteger(A);
                ++A;
            }
            else if (ArgumentCount != 2)
            {
                return;
            }

            int Index = Machine.GetInteger(A);
            MonsterScriptValue.ValueKinds Kind = Machine.GetKind(A + 1);
            if (Kind == MonsterScriptValue.ValueKinds.Integer)
            {
                Manager.SetValue(UserId, Slot, Index, Machine.GetInteger(A + 1));
            }
            else if (Kind == MonsterScriptValue.ValueKinds.Float)
            {
                Manager.SetValue(UserId, Slot, Index, BitConverter.SingleToInt32Bits(Machine.GetFloat(A + 1)));
            }
        }

        /// <summary>
        /// _COLPRIM_CREATE(hit[, owner]): the effect's hit, in place of the one it had, owned by the effect's character unless another is given.
        /// </summary>
        private void CreatePrimitive(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            Manager.Primitives.Delete(Primitive);
            Primitive = null;

            int Owner = UserId;
            if (ArgumentCount >= 2)
            {
                Owner = Machine.GetInteger(A + 1);
            }

            ActionHit Hit = OwnerDefinition.GetHit(Machine.GetString(A));
            if (Hit != null)
            {
                Primitive = Manager.Primitives.Create(Hit, Owner);
            }
        }

        /// <summary>
        /// _COLPRIM_SET_COORD(position, radius) or (start, end, radius). The forms with the model's frames are not used by the ported effects.
        /// </summary>
        private void SetPrimitiveCoord(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Primitive == null)
            {
                return;
            }

            if (ArgumentCount == 4)
            {
                Primitive.SetCoord(GetVector(Machine, A), Machine.GetFloat(A + 3));
            }
            else if (ArgumentCount == 7)
            {
                Primitive.SetCoord(GetVector(Machine, A), GetVector(Machine, A + 3), Machine.GetFloat(A + 6));
            }
            else
            {
                Manager.AddUnknownFunction(211);
            }
        }

        /// <summary>
        /// _ES_CREATE(name[, slot]): another effect of the same character; with a slot argument it takes one of the character's slots and
        /// gives its number, or -1.
        /// </summary>
        private void CreateEffect(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            string EffectName = Machine.GetString(A);
            if (ArgumentCount == 1)
            {
                Manager.Create(EffectName, OwnerDefinition, UserId, false);
            }
            else if (ArgumentCount == 2)
            {
                int NewSlot = -1;
                if (UserId >= 0)
                {
                    ActionEffect NewEffect = Manager.Create(EffectName, OwnerDefinition, UserId, true);
                    if (NewEffect != null)
                    {
                        NewSlot = NewEffect.Slot;
                    }
                }

                Machine.SetInteger(A + 1, NewSlot);
            }
        }

        private static int BoolToInteger(bool Value)
        {
            if (Value)
            {
                return 1;
            }

            return 0;
        }

        private static Vector3 GetVector(MonsterScriptMachine Machine, int A)
        {
            return new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
        }

        /// <summary>
        /// stack[n].val.p->val.f: the floats the three reference arguments point at.
        /// </summary>
        /// <summary>
        /// mgAngleCmp: 0 when the angles are within the tolerance (their difference wrapped once into -pi..pi), 1 when a is the larger, else -1.
        /// </summary>
        public static int CompareAngles(float First, float Second, float Tolerance)
        {
            float Delta = First - Second;
            if (Delta == 0f)
            {
                return 0;
            }

            if (Delta > MathHelper.Pi)
            {
                Delta -= MathHelper.TwoPi;
            }

            if (Delta < -MathHelper.Pi)
            {
                Delta += MathHelper.TwoPi;
            }

            if (Delta > Tolerance)
            {
                return 1;
            }

            if (Delta < -Tolerance)
            {
                return -1;
            }

            return 0;
        }

        private void SetRandom(MonsterScriptMachine Machine, int A)
        {
            Random EffectRandom = Manager.Monsters.MonsterRandom;
            if (Machine.GetKind(A) == MonsterScriptValue.ValueKinds.Float)
            {
                Machine.SetFloat(A + 1, Machine.GetFloat(A) * (float)EffectRandom.NextDouble());
            }
            else
            {
                Machine.SetInteger(A + 1, (int)(Machine.GetInteger(A) * (float)EffectRandom.NextDouble()));
            }
        }

        private static void SetRotationToward(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            Vector3 Direction = GetVector(Machine, A + 3) - GetVector(Machine, A);
            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            float Yaw = (float)Math.Atan2(Direction.X, Direction.Z);
            float Pitch = -(float)Math.Atan2(Direction.Y, Math.Sqrt(Direction.X * Direction.X + Direction.Z * Direction.Z));
            if (ArgumentCount == 7)
            {
                Machine.SetFloat(A + 6, Yaw);
            }
            else if (ArgumentCount == 9)
            {
                Machine.SetFloat(A + 6, Pitch);
                Machine.SetFloat(A + 7, Yaw);
                Machine.SetFloat(A + 8, 0f);
            }
        }

        private static Vector3 GetReferencedVector(MonsterScriptMachine Machine, int A)
        {
            return new Vector3(Machine.GetReferencedFloat(A), Machine.GetReferencedFloat(A + 1), Machine.GetReferencedFloat(A + 2));
        }

        /// <summary>
        /// Straight ahead, turned by the effect's own turn about X, then Y; its turn about Z does not count.
        /// </summary>
        private Vector3 GetFacingDirection()
        {
            return Vector3.TransformNormal(Vector3.UnitZ, Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y));
        }

        private static void SetVector(MonsterScriptMachine Machine, int A, Vector3 Value)
        {
            Machine.SetFloat(A, Value.X);
            Machine.SetFloat(A + 1, Value.Y);
            Machine.SetFloat(A + 2, Value.Z);
        }
    }
}
