using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectEternity.Core
{
    public abstract class FormulaParser
    {
        public string Evaluate(string Expression)
        {
            if (IsPlainWholeNumber(Expression))
            {
                return Expression;
            }

#if !WINDOWS_UAP
            if (Expression.StartsWith("//C#"))
            {
                return EvaluateWithRoslyn(Expression);
            }


#endif
            Expression = Expression.ToLower();
            //Expression = Expression.Replace(" ", "");
            Expression = Expression.Replace("true", "1");
            Expression = Expression.Replace("false", "0");

            Stack<string> StackOperation = new Stack<string>();

            string ValueBuffer = "";
            for (int E = 0; E < Expression.Length; E++)
            {
                char ActiveChar = Expression.Substring(E, 1)[0];
                // pick up any logical operators of 2 characters first and skip to the next character.
                if (E < Expression.Length - 1)
                {
                    string op = Expression.Substring(E, 2);
                    if (op == "<=" || op == ">=" || op == "==" || op == "!=" || op == "&&" || op == "||")
                    {
                        if (!string.IsNullOrWhiteSpace(ValueBuffer))
                        {
                            StackOperation.Push(ValueBuffer); //Add the digit or variable found before the sign.
                        }

                        ValueBuffer = ""; //Reset the value.
                        StackOperation.Push(op); //Add the operator.
                        E++; //Skip to the next character.
                        continue;
                    }
                }

                if (ActiveChar.Equals('-') && StackOperation.Count == 0 && ValueBuffer == "")
                {
                    ValueBuffer += ActiveChar;
                }

        #region Process brackets.
                else if (ActiveChar.Equals('('))
                {
                    if (!string.IsNullOrWhiteSpace(ValueBuffer))
                    {
                        StackOperation.Push(ValueBuffer);
                    }

                    ValueBuffer = "";

                    string BracketBuffer = "";
                    ++E; //Fetch Next Character
                    int BracketCount = 0;
                    for (; E < Expression.Length; E++)
                    {
                        ActiveChar = Expression.Substring(E, 1)[0];

                        //An other bracket as been found, count it.
                        if (ActiveChar.Equals('('))
                        {
                            BracketCount++;
                        }


                        //Found the end of a bracket, decrement the bracket count.
                        if (ActiveChar.Equals(')'))
                        { //End of the first bracket, end the loop.
                            if (BracketCount == 0)
                            {
                                break;
                            }

                            BracketCount--;
                        }

                        //Add the current character to the bracket buffer.
                        BracketBuffer += ActiveChar;
                    }

                    //Compute the value of the BracketBuffer.
                    StackOperation.Push(Evaluate(BracketBuffer));
                }

        #endregion
                else if (ActiveChar.Equals('+') || ActiveChar.Equals('-') || ActiveChar.Equals('*') || ActiveChar.Equals('/') || ActiveChar.Equals('%') || ActiveChar.Equals('<')
                    || ActiveChar.Equals('>'))
                {
                    if (!string.IsNullOrWhiteSpace(ValueBuffer))
                    {
                        StackOperation.Push(ValueBuffer);
                    }

                    ValueBuffer = "";

                    StackOperation.Push(ActiveChar.ToString());
                }
                else if (ActiveChar == ' ')
                {
                //Ignore whitespaces
                }
                else if (char.IsLetter(ActiveChar) || (ValueBuffer != "" && char.IsLetter(ValueBuffer[0])))
                {
                    ValueBuffer += ActiveChar;
                }
                //It's a number or a point from a decimal, add the character to the buffer.
                else if (char.IsDigit(ActiveChar) || ActiveChar == '.')
                {
                    ValueBuffer += ActiveChar;
                    //Number have more then 1 point. (Ex: 1.1.1.1)
                    if (ValueBuffer.Split('.').Length > 2)
                    {
                        throw new Exception("Invalid decimal.");
                    }
                }
                else
                {
                    throw new Exception("Invalid character.");
                }


                //End of string reached.
                if (E == (Expression.Length - 1))
                {
                    if (!string.IsNullOrWhiteSpace(ValueBuffer))
                    {
                        StackOperation.Push(ValueBuffer);
                    }
                }
            }


            if (StackOperation.Count == 1)
            {
                return ComputeValue(StackOperation.Pop());
            }


            List<string> ListOperation = StackOperation.ToList();

            ProcessOperators(ListOperation, new string[] { "*", "/", "%" });
            ProcessOperators(ListOperation, new string[] { "+", "-" });
            ProcessOperators(ListOperation, new string[] { "<", "<=", ">", ">=" });
            ProcessOperators(ListOperation, new string[] { "==", "!=" });
            ProcessOperators(ListOperation, new string[] { "&&" });
            ProcessOperators(ListOperation, new string[] { "||" });

            if (ListOperation.Count == 1)
            {
                return ListOperation[0];
            }
            else
            {
                throw new Exception(StackOperation.ToString() + " is invalid");
            }
        }

        private static bool IsPlainWholeNumber(string Expression)
        {
            if (Expression.Length == 0)
            {
                return false;
            }

            foreach (char ActiveChar in Expression)
            {
                if (ActiveChar < '0' || ActiveChar > '9')
                {
                    return false;
                }
            }

            return true;
        }

        private void ProcessOperators(List<string> ListOperation, string[] ArrayOperator)
        {
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (Array.IndexOf(ArrayOperator, ListOperation[O]) < 0)
                {
                    continue;
                }

                ListOperation[O] = ApplyOperator(ListOperation[O], ListOperation[O + 1], ListOperation[O - 1]);
                ListOperation.RemoveAt(O + 1);
                ListOperation.RemoveAt(O - 1);
                --O;
            }
        }

        private string ApplyOperator(string Operator, string Left, string Right)
        {
            bool RightIsNumber;
            bool LeftIsNumber;
            double RightValue;
            double LeftValue;
            ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

            if (RightIsNumber && LeftIsNumber)
            {
                return ApplyNumberOperator(Operator, LeftValue, RightValue, Left, Right);
            }

            if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
            {
                return ApplyVectorOperator(Operator, Left, Right);
            }

            if (!RightIsNumber && !LeftIsNumber && Operator == "==")
            {
                return ToBooleanText(Left == Right);
            }

            if (!RightIsNumber && !LeftIsNumber && Operator == "!=")
            {
                return ToBooleanText(Left != Right);
            }

            throw new Exception(Left + Operator + Right);
        }

        private static string ApplyNumberOperator(string Operator, double LeftValue, double RightValue, string Left, string Right)
        {
            switch (Operator)
            {
                case "*":
                    return (LeftValue * RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "/":
                    return (LeftValue / RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "%":
                    return (LeftValue % RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "+":
                    return (LeftValue + RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "-":
                    return (LeftValue - RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);

                case "<":
                    return ToBooleanText(LeftValue < RightValue);

                case "<=":
                    return ToBooleanText(LeftValue <= RightValue);

                case ">":
                    return ToBooleanText(LeftValue > RightValue);

                case ">=":
                    return ToBooleanText(LeftValue >= RightValue);

                case "==":
                    return ToBooleanText(LeftValue == RightValue);

                case "!=":
                    return ToBooleanText(LeftValue != RightValue);
            }

            if ((LeftValue != 0 && LeftValue != 1) || (RightValue != 0 && RightValue != 1))
            {
                throw new Exception(Left + Operator + Right + ", one of the values isn't a boolean.");
            }

            if (Operator == "&&")
            {
                return ToBooleanText(LeftValue == 1 && RightValue == 1);
            }

            return ToBooleanText(LeftValue == 1 || RightValue == 1);
        }

        private static string ApplyVectorOperator(string Operator, string Left, string Right)
        {
            string[] ArrayRightExpression = Right.Split(',', '[', ']');
            string[] ArrayLeftExpression = Left.Split(',', '[', ']');

            double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
            double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

            double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
            double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

            switch (Operator)
            {
                case "*":
                    return ToVectorText(LeftX * RightX, LeftY * RightY);

                case "/":
                    return ToVectorText(LeftX / RightX, LeftY / RightY);

                case "%":
                    return ToVectorText(LeftX % RightX, LeftY % RightY);

                case "+":
                    return ToVectorText(LeftX + RightX, LeftY + RightY);

                case "-":
                    return ToVectorText(LeftX - RightX, LeftY - RightY);

                case "<":
                    return ToBooleanText(LeftX + LeftY < RightX + RightY);

                case "<=":
                    return ToBooleanText(LeftX + LeftY <= RightX + RightY);

                case ">":
                    return ToBooleanText(LeftX + LeftY > RightX + RightY);

                case ">=":
                    return ToBooleanText(LeftX + LeftY >= RightX + RightY);

                case "==":
                    return ToBooleanText(LeftX == RightX && LeftY == RightY);

                case "!=":
                    return ToBooleanText(LeftX != RightX || LeftY != RightY);
            }

            throw new Exception(Left + Operator + Right + ", " + Operator + " operation not supported on 2D points.");
        }

        private static string ToVectorText(double X, double Y)
        {
            return "[" + X.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + Y.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
        }

        private static string ToBooleanText(bool Value)
        {
            if (Value)
            {
                return "1";
            }

            return "0";
        }

#if !WINDOWS_UAP
        private string EvaluateWithRoslyn(string Expression)
        {
            return Roslyn.RoslynWrapper.EvaluateAsync<string>(Expression);
        }

#endif
        protected void ComputeValues(ref string Right, ref string Left, out double RightValue, out double LeftValue, out bool RightIsNumber, out bool LeftIsNumber)
        {
            string RightNumber = Right.Replace(" ", "");
            string LeftNumber = Left.Replace(" ", "");
            //Just remove space from numbers. Need to remove space so IsNumber work.
            if (char.IsNumber(RightNumber[0]))
            {
                Right = RightNumber;
            }

            if (char.IsNumber(LeftNumber[0]))
            {
                Left = LeftNumber;
            }


            RightValue = 0;
            LeftValue = 0;

            if (char.IsNumber(Right[0]) || (Right[0] == '-' && char.IsNumber(Right[1])))
            {
                RightValue = Convert.ToDouble(Right, System.Globalization.CultureInfo.InvariantCulture);
                RightIsNumber = true;
            }
            else
            {
                Right = GenericValueFromVariable(Right);

                if (char.IsNumber(Right[0]) || (Right[0] == '-' && char.IsNumber(Right[1])))
                {
                    RightValue = Convert.ToDouble(Right, System.Globalization.CultureInfo.InvariantCulture);
                    RightIsNumber = true;
                }
                else
                {
                    RightIsNumber = false;
                }
            }

            if (char.IsNumber(Left[0]) || (Left[0] == '-' && char.IsNumber(Left[1])))
            {
                LeftValue = Convert.ToDouble(Left, System.Globalization.CultureInfo.InvariantCulture);
                LeftIsNumber = true;
            }
            else
            {
                Left = GenericValueFromVariable(Left);

                if (char.IsNumber(Left[0]) || (Left[0] == '-' && char.IsNumber(Left[1])))
                {
                    LeftValue = Convert.ToDouble(Left, System.Globalization.CultureInfo.InvariantCulture);
                    LeftIsNumber = true;
                }
                else
                {
                    LeftIsNumber = false;
                }
            }
        }

        protected string ComputeValue(string Input)
        {
            string RightNumber = Input.Replace(" ", "");
            //Just remove space from numbers. Need to remove space so IsNumber work.
            if (char.IsNumber(RightNumber[0]))
            {
                Input = RightNumber;
            }

            bool IsNegativeVariable = Input.Length > 1 && Input[0] == '-' && char.IsLetter(Input[1]);
            if (IsNegativeVariable || (!char.IsNumber(Input[0]) && Input[0] != '-'))
            {
                return GenericValueFromVariable(Input);
            }

            return Input;
        }

        private string GenericValueFromVariable(string Input)
        {
            if (Input.StartsWith("random."))
            {
                return GetRandomValue(Input.Substring(7));
            }

            if (Input.Length > 1 && Input[0] == '-')
            {
                string Value = ValueFromVariable(Input.Substring(1));
                if (Value.StartsWith("-"))
                {
                    return Value.Substring(1);
                }

                return "-" + Value;
            }
            else
            {
                return ValueFromVariable(Input);
            }
        }

        private string GetRandomValue(string Input)
        {
            if (char.IsNumber(Input[0]))
            {
                int Value = Convert.ToInt32(Input, System.Globalization.CultureInfo.InvariantCulture);
                return RandomHelper.Next(Value).ToString();
            }

            return Input;
        }

        protected abstract string ValueFromVariable(string Input);
    }
}
