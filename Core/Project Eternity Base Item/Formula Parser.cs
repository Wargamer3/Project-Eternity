using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectEternity.Core
{
    public abstract class FormulaParser
    {
        public string Evaluate(string Expression)
        {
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

        #region Process sign operations
            bool RightIsNumber;
            bool LeftIsNumber;
            string Right;
            string Left;
            double RightValue;
            double LeftValue;

        #region Process divisions
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "/")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        ListOperation[O] = (LeftValue / RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        ListOperation[O] = "[" + (LeftX / RightX) + "," + (LeftY / RightY) + "]";
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process multiplications
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "*")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        ListOperation[O] = (LeftValue * RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        ListOperation[O] = "[" + (LeftX * RightX) + "," + (LeftY * RightY) + "]";
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process modulos.
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "%")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        ListOperation[O] = (LeftValue % RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        ListOperation[O] = "[" + (LeftX % RightX) + "," + (LeftY % RightY) + "]";
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process additions.
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "+")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        ListOperation[O] = (LeftValue + RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        ListOperation[O] = "[" + (LeftX + RightX) + "," + (LeftY + RightY) + "]";
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process subtractions.
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "-")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        ListOperation[O] = (LeftValue - RightValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        ListOperation[O] = "[" + (LeftX - RightX) + "," + (LeftY - RightY) + "]";
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #endregion
        #region Proccess comparison operations
        #region Process <, <=, >, >=
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "<" || ListOperation[O] == "<=" || ListOperation[O] == ">" || ListOperation[O] == ">=")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        if (ListOperation[O] == "<")
                        {
                            ListOperation[O] = (LeftValue < RightValue) ? "1" : "0";
                        }
                        else if (ListOperation[O] == "<=")
                        {
                            ListOperation[O] = (LeftValue <= RightValue) ? "1" : "0";
                        }
                        else if (ListOperation[O] == ">")
                        {
                            ListOperation[O] = (LeftValue > RightValue) ? "1" : "0";
                        }
                        else if (ListOperation[O] == ">=")
                        {
                            ListOperation[O] = (LeftValue >= RightValue) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right);
                        }
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        if (ListOperation[O] == "<")
                        {
                            ListOperation[O] = (LeftX + LeftY < RightX + RightY) ? "1" : "0";
                        }
                        else if (ListOperation[O] == "<=")
                        {
                            ListOperation[O] = (LeftX + LeftY <= RightX + RightY) ? "1" : "0";
                        }
                        else if (ListOperation[O] == ">")
                        {
                            ListOperation[O] = (LeftX + LeftY > RightX + RightY) ? "1" : "0";
                        }
                        else if (ListOperation[O] == ">=")
                        {
                            ListOperation[O] = (LeftX + LeftY >= RightX + RightY) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right);
                        }
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process ==, !=
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "==" || ListOperation[O] == "!=")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        if (ListOperation[O] == "==")
                        {
                            ListOperation[O] = (LeftValue == RightValue) ? "1" : "0";
                        }
                        else if (ListOperation[O] == "!=")
                        {
                            ListOperation[O] = (LeftValue != RightValue) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right);
                        }
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        string[] ArrayRightExpression = Right.Split(',', '[', ']');
                        string[] ArrayLeftExpression = Left.Split(',', '[', ']');

                        double RightX = Convert.ToDouble(ArrayRightExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double RightY = Convert.ToDouble(ArrayRightExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        double LeftX = Convert.ToDouble(ArrayLeftExpression[0], System.Globalization.CultureInfo.InvariantCulture);
                        double LeftY = Convert.ToDouble(ArrayLeftExpression[1], System.Globalization.CultureInfo.InvariantCulture);

                        if (ListOperation[O] == "<")
                        {
                            ListOperation[O] = (LeftX == RightX && LeftY == RightY) ? "1" : "0";
                        }
                        else if (ListOperation[O] == "<=")
                        {
                            ListOperation[O] = (LeftX != RightX || LeftY != RightY) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Right + ListOperation[O] + Left);
                        }

                        ListOperation[O] = "[" + (LeftX / RightX) + "," + (LeftY / RightY) + "]";
                    }
                    else if (!RightIsNumber && !LeftIsNumber)
                    {
                        if (ListOperation[O] == "==")
                        {
                            ListOperation[O] = (Left == Right) ? "1" : "0";
                        }
                        else if (ListOperation[O] == "!=")
                        {
                            ListOperation[O] = (Left != Right) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right);
                        }
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #endregion
        #region Proccess logical operations
        #region Process logical AND (&&)
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "&&")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        if ((LeftValue == 0 || LeftValue == 1) && (RightValue == 0 || RightValue == 1))
                        {
                            ListOperation[O] = (LeftValue == 1 && RightValue == 1) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right + ", one of the values isn't a boolean.");
                        }
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        throw new Exception(Left + ListOperation[O] + Right + ", && operation not supported on 2D points.");
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #region Process logical OR (||)
            for (int O = ListOperation.Count - 2; O >= 0; --O)
            {
                if (ListOperation[O] == "||")
                {
                    Right = ListOperation[O - 1];
                    Left = ListOperation[O + 1];

                    ComputeValues(ref Right, ref Left, out RightValue, out LeftValue, out RightIsNumber, out LeftIsNumber);

                    if (RightIsNumber && LeftIsNumber)
                    {
                        if ((LeftValue == 0 || LeftValue == 1) && (RightValue == 0 || RightValue == 1))
                        {
                            ListOperation[O] = (LeftValue == 1 || RightValue == 1) ? "1" : "0";
                        }
                        else
                        {
                            throw new Exception(Left + ListOperation[O] + Right + ", one of the values isn't a boolean.");
                        }
                    }
                    else if (Right[0].Equals('[') && Right.Last().Equals(']') && Left[0].Equals('[') && Left.Last().Equals(']'))
                    {
                        throw new Exception(Left + ListOperation[O] + Right + ", || operation not supported on 2D points.");
                    }
                    else
                    {
                        throw new Exception(Left + ListOperation[O] + Right);
                    }


                    ListOperation.RemoveAt(O + 1);
                    ListOperation.RemoveAt(O - 1);
                    --O;
                }
            }


        #endregion
        #endregion
            if (ListOperation.Count == 1)
            {
                return ListOperation[0];
            }
            else
            {
                throw new Exception(StackOperation.ToString() + " is invalid");
            }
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

            if (!char.IsNumber(Input[0]) && Input[0] != '-')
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
                return "-" + ValueFromVariable(Input.Substring(1));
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
