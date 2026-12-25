using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Runs a monster script the way the game's CRunScript does: a stack machine of 12-byte instructions that stops at each WAIT
    /// and continues from there the next time the monster is updated. External functions belong to the host that runs the script, the monster
    /// or the dungeon event, called through EXT.
    /// Where the game stops itself on a broken script (a stack overflow, a wrong operand, a division by zero), the script ends and keeps the reason.
    /// </summary>
    public class MonsterScriptMachine
    {
        public const int StackSize = 128;
        public const int CallStackSize = 512;

        /// <summary>
        /// Instructions one run or resume may take before the script is ended for never waiting. The game has no such limit.
        /// </summary>
        public const int MaximumInstructionsPerStep = 200000;

        private const int OperationLoad = 1;
        private const int OperationLoadAddress = 2;
        private const int OperationPushConstant = 3;
        private const int OperationPop = 4;
        private const int OperationStore = 5;
        private const int OperationAdd = 6;
        private const int OperationSubtract = 7;
        private const int OperationMultiply = 8;
        private const int OperationDivide = 9;
        private const int OperationModulo = 10;
        private const int OperationNegate = 11;
        private const int OperationIntegerToFloat = 12;
        private const int OperationFloatToInteger = 13;
        private const int OperationCompare = 14;
        private const int OperationReturn = 15;
        private const int OperationJump = 16;
        private const int OperationJumpIfFalse = 17;
        private const int OperationJumpIfTrue = 18;
        private const int OperationCall = 19;
        private const int OperationPrint = 20;
        private const int OperationExternal = 21;
        private const int OperationWait = 23;
        private const int OperationAnd = 24;
        private const int OperationOr = 25;
        private const int OperationNot = 26;
        private const int OperationEnd = 27;
        private const int OperationSkipEnd = 28;
        private const int OperationSine = 29;
        private const int OperationCosine = 30;

        private const int AddressLocal = 1;
        private const int AddressLocalIndex = 2;
        private const int AddressReferenceIndex = 4;
        private const int AddressLocalFloat = 8;
        private const int AddressLocalIndexFloat = 16;
        private const int AddressReferenceIndexFloat = 32;
        private const int AddressGlobal = 0x40;
        private const int AddressGlobalFloat = 0x200;

        private const int ConstantInteger = 1;
        private const int ConstantFloat = 2;
        private const int ConstantString = 3;

        private const int CompareEqual = 40;
        private const int CompareNotEqual = 41;
        private const int CompareLess = 42;
        private const int CompareLessOrEqual = 43;
        private const int CompareGreater = 44;
        private const int CompareGreaterOrEqual = 45;

        private const int NoAddress = -1;

        public readonly MonsterScript Script;

        private readonly MonsterScriptValue[] ArrayStack;
        private readonly int[] ArrayCallReturn;
        private readonly int[] ArrayCallFrame;
        private readonly int[] ArrayCallFunction;

        private int StackPointer;
        private int CallPointer;
        private int Frame;
        private int Function;
        private int ProgramCounter;
        private bool IsSkippingWaits;
        private bool IsPauseAsked;
        private bool IsEnded;
        private int _Result;
        private string _RuntimeError;

        /// <summary>
        /// True once the program has run to its end, as CRunScript::IsEnd. A program stopped at a WAIT is not ended.
        /// </summary>
        public bool IsEnd
        {
            get
            {
                return IsEnded;
            }
        }

        /// <summary>
        /// The value the program returned when it reached its end, as CRunScript::result.
        /// </summary>
        public int Result
        {
            get
            {
                return _Result;
            }
        }

        /// <summary>
        /// Why the script was ended early, or an empty string.
        /// </summary>
        public string RuntimeError
        {
            get
            {
                return _RuntimeError;
            }
        }

        public MonsterScriptMachine(MonsterScript Script)
        {
            this.Script = Script;
            ArrayStack = new MonsterScriptValue[StackSize];
            ArrayCallReturn = new int[CallStackSize];
            ArrayCallFrame = new int[CallStackSize];
            ArrayCallFunction = new int[CallStackSize];
            for (int G = 0; G < Script.GlobalCount; ++G)
            {
                ArrayStack[G] = new MonsterScriptValue(MonsterScriptValue.ValueKinds.Integer, 0);
            }

            StackPointer = Script.GlobalCount;
            CallPointer = 0;
            Frame = 0;
            Function = -1;
            ProgramCounter = NoAddress;
            IsSkippingWaits = false;            IsPauseAsked = false;

            IsEnded = false;
            _Result = 0;
            _RuntimeError = string.Empty;
        }

        public bool HasProgram(int Program)
        {
            return Script.HasProgram(Program);
        }

        /// <summary>
        /// The place among the script's calls of the one under way, for the host of a function without arguments.
        /// </summary>
        public int GetCallNumber(int ExternalFunction)
        {
            return Script.GetCallNumber(ExternalFunction, ProgramCounter);
        }

        /// <summary>
        /// CRunScript::run: starts a program from an empty stack and runs it to its first WAIT or its end.
        /// When the script has no such program nothing runs, as in the game. The global slots below the stack keep their values.
        /// </summary>
        public void Run(int Program, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            int ProgramFunction = Script.GetProgramFunction(Program);
            if (ProgramFunction < 0)
            {
                return;
            }

            RunFunctionDescription(ProgramFunction, Owner, Context);
        }

        /// <summary>
        /// Starts one of the script's own functions without arguments, named as a CALL names it (by its offset from the start of the code), as a
        /// program would start: some floor starts run a function program 100 calls, such as the Shipwreck's crane ride.
        /// </summary>
        public void RunFunction(int CodeFunctionOffset, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            RunFunctionDescription(Script.GetCalledFunction(CodeFunctionOffset), Owner, Context);
        }

        /// <summary>
        /// The same for a function that takes one integer, such as the cave's F_39e98, which program 100 gives cur_floor.
        /// </summary>
        public void RunFunction(int CodeFunctionOffset, int Argument, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            ArrayStack[Script.GlobalCount] = new MonsterScriptValue(MonsterScriptValue.ValueKinds.Integer, Argument);
            StartCalledFunction(Script.GetCalledFunction(CodeFunctionOffset), Script.GlobalCount + 1, Owner, Context);
        }

        private void RunFunctionDescription(int StartFunction, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            StartCalledFunction(StartFunction, Script.GlobalCount, Owner, Context);
        }

        /// <summary>
        /// Runs a function whose arguments end below ArgumentEnd on the stack.
        /// </summary>
        private void StartCalledFunction(int StartFunction, int ArgumentEnd, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            StackPointer = ArgumentEnd;
            CallPointer = 0;
            Function = StartFunction;

            Frame = StackPointer - Script.GetFunctionArgumentCount(Function);
            StackPointer = Frame + Script.GetFunctionSlotCount(Function);
            if (!CheckStack())
            {
                return;
            }

            ClearLocals();
            IsEnded = false;
            IsSkippingWaits = false;
            Execute(Script.GetFunctionAddress(Function), Owner, Context);
        }

        /// <summary>
        /// CRunScript::resume: continues after the last WAIT. An ended script does nothing.
        /// </summary>
        public void Resume(IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            if (ProgramCounter != NoAddress)
            {
                Execute(ProgramCounter, Owner, Context);
            }
        }

        /// <summary>
        /// CRunScript::skip: runs on without waiting, jumping nor calling anything, up to the end of what a scene lets the player skip.
        /// </summary>
        public void Skip(IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            IsSkippingWaits = true;
            Resume(Owner, Context);
        }

        /// <summary>
        /// The function called now keeps the script there until the next Resume, as if a WAIT followed it.
        /// </summary>
        public void Pause()
        {
            IsPauseAsked = true;
        }

        /// <summary>
        /// GetStackInt: an argument as an integer, a float argument cut to an integer.
        /// </summary>
        public int GetInteger(int Index)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Float)
            {
                return (int)Argument.Float;
            }

            return Argument.Bits;
        }

        /// <summary>
        /// GetStackFloat: an argument as a float, an integer argument converted.
        /// </summary>
        public float GetFloat(int Index)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Integer)
            {
                return Argument.Bits;
            }

            return Argument.Float;
        }

        /// <summary>
        /// The kind of an argument (RS_STACKDATA::type).
        /// </summary>
        public MonsterScriptValue.ValueKinds GetKind(int Index)
        {
            return ArrayStack[Index].Kind;
        }

        /// <summary>
        /// The kind of the variable a reference argument points at: what was last stored in it, as the game's pointer keeps no kind of its own.
        /// </summary>
        public MonsterScriptValue.ValueKinds GetReferencedKind(int Index)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Reference)
            {
                return ArrayStack[Argument.Bits].Kind;
            }

            return Argument.Kind;
        }

        /// <summary>
        /// stack->val.p->val.f: the bits of the variable a reference argument points at, read as a float whatever its kind.
        /// </summary>
        public float GetReferencedFloat(int Index)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Reference)
            {
                return ArrayStack[Argument.Bits].Float;
            }

            return GetFloat(Index);
        }

        public string GetString(int Index)
        {
            return Script.ReadString(ArrayStack[Index].Bits);
        }

        /// <summary>
        /// SetStack: writes through an argument that refers to a variable. Only the bits change, the variable keeps its kind.
        /// </summary>
        public void SetInteger(int Index, int Value)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Reference)
            {
                ArrayStack[Argument.Bits].Bits = Value;
            }
        }

        /// <summary>
        /// The stack slot a reference argument points to, to answer it later (as _ITEM_USE_WINDOW keeps its result's address), or -1.
        /// </summary>
        public int GetReference(int Index)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Reference)
            {
                return Argument.Bits;
            }

            return -1;
        }

        /// <summary>
        /// Writes an integer into a stack slot GetReference gave.
        /// </summary>
        public void SetIntegerAt(int Slot, int Value)
        {
            if (Slot >= 0 && Slot < ArrayStack.Length)
            {
                ArrayStack[Slot].Bits = Value;
            }
        }

        public void SetFloat(int Index, float Value)
        {
            MonsterScriptValue Argument = ArrayStack[Index];
            if (Argument.Kind == MonsterScriptValue.ValueKinds.Reference)
            {
                ArrayStack[Argument.Bits].Bits = BitConverter.SingleToInt32Bits(Value);
            }
        }

        private void ClearLocals()
        {
            int ArgumentCount = Script.GetFunctionArgumentCount(Function);
            int SlotCount = Script.GetFunctionSlotCount(Function);

            for (int S = Frame + ArgumentCount; S < Frame + SlotCount; ++S)
            {
                ArrayStack[S] = new MonsterScriptValue(MonsterScriptValue.ValueKinds.Integer, 0);
            }
        }

        private bool CheckStack()
        {
            if (StackPointer >= StackSize)
            {
                Stop("stack overflow");
                return false;
            }

            return true;
        }

        private void Stop(string Reason)
        {
            _RuntimeError = Reason;
            IsEnded = true;
            ProgramCounter = NoAddress;
        }

        private bool Push(MonsterScriptValue Value)
        {
            if (!CheckStack())
            {
                return false;
            }

            ArrayStack[StackPointer] = Value;
            ++StackPointer;
            return true;
        }

        private MonsterScriptValue Pop()
        {
            --StackPointer;
            return ArrayStack[StackPointer];
        }

        private bool PopInteger(out int Value)
        {
            MonsterScriptValue Popped = Pop();
            Value = Popped.Bits;

            if (Popped.Kind != MonsterScriptValue.ValueKinds.Integer)
            {
                Stop("operand is not integer");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Index of the variable a load or a load address names. Indexed modes pop the index.
        /// </summary>
        private bool GetVariableSlot(int Slot, int AddressMode, out int VariableSlot)
        {
            VariableSlot = 0;
            int Index;

            switch (AddressMode)
            {
                case AddressLocal:
                case AddressLocalFloat:
                    VariableSlot = Frame + Slot;
                    return true;

                case AddressLocalIndex:
                case AddressLocalIndexFloat:
                    if (!PopInteger(out Index))
                    {
                        return false;
                    }

                    VariableSlot = Frame + Slot + Index;
                    return true;

                case AddressReferenceIndex:
                case AddressReferenceIndexFloat:
                    if (!PopInteger(out Index))
                    {
                        return false;
                    }

                    VariableSlot = ArrayStack[Frame + Slot].Bits + Index;
                    return true;

                case AddressGlobal:
                case AddressGlobalFloat:
                    VariableSlot = Slot;
                    return true;
            }

            Stop("unknown address mode " + AddressMode);
            return false;
        }

        /// <summary>
        /// CRunScript::exe: runs from Address until a WAIT, the end of the program or an error.
        /// </summary>
        private void Execute(int Address, IScriptFunctionHost Owner, MonsterScriptContext Context)
        {
            ProgramCounter = Address;

            for (int I = 0; I < MaximumInstructionsPerStep; ++I)
            {
                int Operation = Script.GetOperation(ProgramCounter);
                int FirstArgument = Script.GetFirstArgument(ProgramCounter);
                int SecondArgument = Script.GetSecondArgument(ProgramCounter);
                MonsterScriptValue Value;
                int VariableSlot;

                switch (Operation)
                {
                    case OperationLoad:
                        if (!GetVariableSlot(FirstArgument, SecondArgument, out VariableSlot))
                        {
                            return;
                        }

                        if (SecondArgument == AddressLocalFloat || SecondArgument == AddressLocalIndexFloat || SecondArgument == AddressReferenceIndexFloat
                            || SecondArgument == AddressGlobalFloat)
                        {
                            ArrayStack[VariableSlot].Kind = MonsterScriptValue.ValueKinds.Float;
                        }

                        if (!Push(ArrayStack[VariableSlot]))
                        {
                            return;
                        }
                        break;

                    case OperationLoadAddress:
                        if (!GetVariableSlot(FirstArgument, SecondArgument, out VariableSlot)
                            || !Push(new MonsterScriptValue(MonsterScriptValue.ValueKinds.Reference, VariableSlot)))
                        {
                            return;
                        }
                        break;

                    case OperationStore:
                        Value = Pop();
                        ArrayStack[Pop().Bits] = Value;
                        if (!Push(Value))
                        {
                            return;
                        }
                        break;

                    case OperationPushConstant:
                        if (!PushConstant(FirstArgument, SecondArgument))
                        {
                            return;
                        }
                        break;

                    case OperationPop:
                        --StackPointer;
                        break;

                    case OperationJump:
                        if (!IsSkippingWaits)
                        {
                            ProgramCounter = FirstArgument;
                            continue;
                        }
                        break;

                    case OperationJumpIfTrue:
                        if (!IsSkippingWaits && Pop().IsTrue)
                        {
                            if (SecondArgument != 0 && !Push(MonsterScriptValue.CreateInteger(1)))
                            {
                                return;
                            }

                            ProgramCounter = FirstArgument;
                            continue;
                        }
                        break;

                    case OperationJumpIfFalse:
                        if (!IsSkippingWaits && !Pop().IsTrue)
                        {
                            if (SecondArgument != 0 && !Push(MonsterScriptValue.CreateInteger(0)))
                            {
                                return;
                            }

                            ProgramCounter = FirstArgument;
                            continue;
                        }
                        break;

                    case OperationCompare:
                    case OperationAdd:
                    case OperationSubtract:
                    case OperationMultiply:
                    case OperationDivide:
                        if (!ExecuteArithmetic(Operation, FirstArgument))
                        {
                            return;
                        }
                        break;

                    case OperationModulo:
                    case OperationAnd:
                    case OperationOr:
                        if (!ExecuteIntegerOperation(Operation))
                        {
                            return;
                        }
                        break;

                    case OperationNegate:
                    case OperationSine:
                    case OperationCosine:
                    case OperationIntegerToFloat:
                    case OperationFloatToInteger:
                    case OperationNot:
                        if (!ExecuteUnaryOperation(Operation))
                        {
                            return;
                        }
                        break;

                    case OperationPrint:
                        StackPointer -= FirstArgument;
                        break;

                    case OperationExternal:
                        StackPointer -= FirstArgument;
                        if (!IsSkippingWaits)
                        {
                            Owner.CallScriptFunction(this, ArrayStack[StackPointer].Bits, StackPointer + 1, FirstArgument - 1, Context);
                        }

                        if (IsPauseAsked)
                        {
                            IsPauseAsked = false;
                            ProgramCounter += MonsterScript.InstructionSize;
                            return;
                        }
                        break;

                    case OperationEnd:
                        IsEnded = true;
                        ProgramCounter = NoAddress;
                        return;

                    case OperationCall:
                        if (!CallFunction(Script.GetCalledFunction(SecondArgument)))
                        {
                            return;
                        }
                        continue;

                    case OperationReturn:
                        Value = Pop();

                        if (CallPointer == 0)
                        {
                            _Result = Value.Bits;
                            Push(Value);
                            IsEnded = true;
                            ProgramCounter = NoAddress;
                            return;
                        }

                        StackPointer = Frame;
                        --CallPointer;
                        Frame = ArrayCallFrame[CallPointer];
                        Function = ArrayCallFunction[CallPointer];
                        ProgramCounter = ArrayCallReturn[CallPointer];
                        if (!Push(Value))
                        {
                            return;
                        }
                        break;

                    case OperationWait:
                        if (!IsSkippingWaits)
                        {
                            ProgramCounter += MonsterScript.InstructionSize;
                            return;
                        }
                        break;

                    case OperationSkipEnd:
                        if (IsSkippingWaits)
                        {
                            IsSkippingWaits = false;
                            ProgramCounter += MonsterScript.InstructionSize;
                            return;
                        }
                        break;
                }

                ProgramCounter += MonsterScript.InstructionSize;
            }

            Stop("no WAIT in " + MaximumInstructionsPerStep + " instructions");
        }

        private bool PushConstant(int ConstantKind, int ConstantBits)
        {
            switch (ConstantKind)
            {
                case ConstantInteger:
                    return Push(MonsterScriptValue.CreateInteger(ConstantBits));

                case ConstantString:
                    return Push(new MonsterScriptValue(MonsterScriptValue.ValueKinds.String, ConstantBits));

                case ConstantFloat:
                    return Push(new MonsterScriptValue(MonsterScriptValue.ValueKinds.Float, ConstantBits));
            }

            return true;
        }

        /// <summary>
        /// CRunScript::call_func: the arguments the caller pushed become the start of the new frame and the rest of the frame is cleared.
        /// </summary>
        private bool CallFunction(int CalledFunction)
        {
            if (CallPointer >= CallStackSize)
            {
                Stop("call stack overflow");
                return false;
            }

            ArrayCallReturn[CallPointer] = ProgramCounter;
            ArrayCallFunction[CallPointer] = Function;
            ArrayCallFrame[CallPointer] = Frame;
            ++CallPointer;

            Frame = StackPointer - Script.GetFunctionArgumentCount(CalledFunction);
            StackPointer = Frame + Script.GetFunctionSlotCount(CalledFunction);
            Function = CalledFunction;

            if (!CheckStack())
            {
                return false;
            }

            ClearLocals();
            ProgramCounter = Script.GetFunctionAddress(CalledFunction);
            return true;
        }

        /// <summary>
        /// Comparisons and the four operations: integers stay integers, a float on either side makes a float.
        /// </summary>
        private bool ExecuteArithmetic(int Operation, int Comparison)
        {
            MonsterScriptValue Right = Pop();

            if (Operation == OperationDivide && Right.Bits == 0)
            {
                Stop("Divide by 0");
                return false;
            }

            MonsterScriptValue Left = Pop();
            bool IsLeftInteger = Left.Kind == MonsterScriptValue.ValueKinds.Integer;
            bool IsRightInteger = Right.Kind == MonsterScriptValue.ValueKinds.Integer;

            if (IsLeftInteger && IsRightInteger)
            {
                int LeftInteger = Left.Bits;
                int RightInteger = Right.Bits;

                switch (Operation)
                {
                    case OperationCompare:
                        return Push(MonsterScriptValue.CreateInteger(Compare(Comparison, LeftInteger.CompareTo(RightInteger))));

                    case OperationAdd:
                        return Push(MonsterScriptValue.CreateInteger(LeftInteger + RightInteger));

                    case OperationSubtract:
                        return Push(MonsterScriptValue.CreateInteger(LeftInteger - RightInteger));

                    case OperationMultiply:
                        return Push(MonsterScriptValue.CreateInteger(LeftInteger * RightInteger));

                    default:
                        return Push(MonsterScriptValue.CreateInteger(LeftInteger / RightInteger));
                }
            }

            if ((!IsLeftInteger && Left.Kind != MonsterScriptValue.ValueKinds.Float) || (!IsRightInteger && Right.Kind != MonsterScriptValue.ValueKinds.Float))
            {
                Stop("operand is not number");
                return false;
            }

            float LeftFloat = Left.Float;
            if (IsLeftInteger)
            {
                LeftFloat = Left.Bits;
            }

            float RightFloat = Right.Float;
            if (IsRightInteger)
            {
                RightFloat = Right.Bits;
            }

            switch (Operation)
            {
                case OperationCompare:
                    return Push(MonsterScriptValue.CreateInteger(CompareFloats(Comparison, LeftFloat, RightFloat)));

                case OperationAdd:
                    return Push(MonsterScriptValue.CreateFloat(LeftFloat + RightFloat));

                case OperationSubtract:
                    return Push(MonsterScriptValue.CreateFloat(LeftFloat - RightFloat));

                case OperationMultiply:
                    return Push(MonsterScriptValue.CreateFloat(LeftFloat * RightFloat));

                default:
                    return Push(MonsterScriptValue.CreateFloat(LeftFloat / RightFloat));
            }
        }

        private static int Compare(int Comparison, int Order)
        {
            switch (Comparison)
            {
                case CompareEqual:
                    return BoolToInteger(Order == 0);

                case CompareNotEqual:
                    return BoolToInteger(Order != 0);

                case CompareLess:
                    return BoolToInteger(Order < 0);

                case CompareLessOrEqual:
                    return BoolToInteger(Order <= 0);

                case CompareGreater:
                    return BoolToInteger(Order > 0);

                case CompareGreaterOrEqual:
                    return BoolToInteger(Order >= 0);
            }

            return 0;
        }

        /// <summary>
        /// Float comparisons keep IEEE rules: every comparison with NaN but != is false.
        /// </summary>
        private static int CompareFloats(int Comparison, float Left, float Right)
        {
            switch (Comparison)
            {
                case CompareEqual:
                    return BoolToInteger(Left == Right);

                case CompareNotEqual:
                    return BoolToInteger(Left != Right);

                case CompareLess:
                    return BoolToInteger(Left < Right);

                case CompareLessOrEqual:
                    return BoolToInteger(Left <= Right);

                case CompareGreater:
                    return BoolToInteger(Left > Right);

                case CompareGreaterOrEqual:
                    return BoolToInteger(Left >= Right);
            }

            return 0;
        }

        private static int BoolToInteger(bool Value)
        {
            if (Value)
            {
                return 1;
            }

            return 0;
        }

        private bool ExecuteIntegerOperation(int Operation)
        {
            int Right;
            int Left;

            if (!PopInteger(out Right))
            {
                return false;
            }

            if (Operation == OperationModulo && Right == 0)
            {
                Stop("Modulo by 0");
                return false;
            }

            if (!PopInteger(out Left))
            {
                return false;
            }

            switch (Operation)
            {
                case OperationModulo:
                    return Push(MonsterScriptValue.CreateInteger(Left % Right));

                case OperationAnd:
                    return Push(MonsterScriptValue.CreateInteger(Left & Right));

                default:
                    return Push(MonsterScriptValue.CreateInteger(Left | Right));
            }
        }

        private bool ExecuteUnaryOperation(int Operation)
        {
            MonsterScriptValue Operand = Pop();
            bool IsInteger = Operand.Kind == MonsterScriptValue.ValueKinds.Integer;

            if (Operation == OperationNot)
            {
                if (!IsInteger)
                {
                    Stop("operand of NOT is not integer");
                    return false;
                }

                return Push(MonsterScriptValue.CreateInteger(BoolToInteger(Operand.Bits == 0)));
            }

            if (!IsInteger && Operand.Kind != MonsterScriptValue.ValueKinds.Float)
            {
                Stop("operand is not number");
                return false;
            }

            float OperandFloat = Operand.Float;
            if (IsInteger)
            {
                OperandFloat = Operand.Bits;
            }

            switch (Operation)
            {
                case OperationNegate:
                    if (IsInteger)
                    {
                        return Push(MonsterScriptValue.CreateInteger(-Operand.Bits));
                    }

                    return Push(MonsterScriptValue.CreateFloat(-OperandFloat));

                case OperationSine:
                    return Push(MonsterScriptValue.CreateFloat((float)Math.Sin(OperandFloat)));

                case OperationCosine:
                    return Push(MonsterScriptValue.CreateFloat((float)Math.Cos(OperandFloat)));

                case OperationIntegerToFloat:
                    return Push(MonsterScriptValue.CreateFloat(OperandFloat));

                default:
                    if (IsInteger)
                    {
                        return Push(Operand);
                    }

                    return Push(MonsterScriptValue.CreateInteger((int)OperandFloat));
            }
        }
    }
}
