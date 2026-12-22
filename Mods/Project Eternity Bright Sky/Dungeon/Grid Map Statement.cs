using System.Text;
using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One statement of a Dark Cloud 2 text script (a .map file), "TAG a, b, ...;", as CScriptInterpreter splits it.
    /// Quoted arguments keep their text. An unquoted argument ends at its first white space, so a forgotten comma loses the argument after it. The game reads an unquoted argument holding any letter as 0 (so 8.4208e-007 is 0), which GetNumber keeps.
    /// </summary>
    public class GridMapStatement
    {
        public readonly string Tag;
        public readonly List<string> ListArgument;

        public GridMapStatement(string Tag, List<string> ListArgument)
        {
            this.Tag = Tag;
            this.ListArgument = ListArgument;
        }

        public string GetText(int Index)
        {
            if (Index < ListArgument.Count)
            {
                return ListArgument[Index];
            }

            return string.Empty;
        }

        public float GetNumber(int Index)
        {
            return ReadNumber(GetText(Index));
        }

        public int GetInteger(int Index)
        {
            return (int)GetNumber(Index);
        }

        /// <summary>
        /// The arguments the statement lacks are those that the statements before it left on the interpreter's stack (s05.cfg's boxes 503 and 507).
        /// </summary>
        public void AddLeftArguments(List<string> ListStack)
        {
            for (int A = ListArgument.Count; A < ListStack.Count; ++A)
            {
                ListArgument.Add(ListStack[A]);
            }
        }

        /// <summary>
        /// CScriptInterpreter::PushStack: the arguments go over those of the statements before.
        /// </summary>
        public void PushArguments(List<string> ListStack)
        {
            for (int A = 0; A < ListArgument.Count; ++A)
            {
                if (A < ListStack.Count)
                {
                    ListStack[A] = ListArgument[A];
                }
                else
                {
                    ListStack.Add(ListArgument[A]);
                }
            }
        }

        public static float ReadNumber(string Token)
        {
            if (Token.Length == 0)
            {
                return 0f;
            }

            foreach (char ActiveCharacter in Token)
            {
                if (char.IsLetter(ActiveCharacter))
                {
                    return 0f;
                }
            }

            float Value;
            if (float.TryParse(Token, NumberStyles.Float, CultureInfo.InvariantCulture, out Value))
            {
                return Value;
            }

            return 0f;
        }

        /// <summary>
        /// Every statement of a script, skipping // and /* */ comments.
        /// </summary>
        public static List<GridMapStatement> Split(string Text)
        {
            List<GridMapStatement> ListStatement = new List<GridMapStatement>();
            int Position = 0;

            while (Position < Text.Length)
            {
                if (Text[Position] == '/' && Position + 1 < Text.Length && Text[Position + 1] == '/')
                {
                    int LineEnd = Text.IndexOf('\n', Position);
                    if (LineEnd < 0)
                    {
                        Position = Text.Length;
                    }
                    else
                    {
                        Position = LineEnd + 1;
                    }

                    continue;
                }

                if (Text[Position] == '/' && Position + 1 < Text.Length && Text[Position + 1] == '*')
                {
                    int CommentEnd = Text.IndexOf("*/", Position + 2, System.StringComparison.Ordinal);
                    if (CommentEnd < 0)
                    {
                        Position = Text.Length;
                    }
                    else
                    {
                        Position = CommentEnd + 2;
                    }

                    continue;
                }

                if (Text[Position] < 'A' || Text[Position] > 'Z')
                {
                    ++Position;
                    continue;
                }

                int TagStart = Position;
                while (Position < Text.Length && (char.IsLetterOrDigit(Text[Position]) || Text[Position] == '_'))
                {
                    ++Position;
                }

                string Tag = Text.Substring(TagStart, Position - TagStart);
                List<string> ListArgument = new List<string>();
                StringBuilder Token = new StringBuilder();
                bool IsQuoted = false;
                bool HasToken = false;
                bool IsTokenEnded = false;

                while (Position < Text.Length)
                {
                    char ActiveCharacter = Text[Position];
                    ++Position;

                    if (IsQuoted)
                    {
                        if (ActiveCharacter == '"')
                        {
                            IsQuoted = false;
                        }
                        else
                        {
                            Token.Append(ActiveCharacter);
                        }

                        continue;
                    }

                    if (ActiveCharacter == '"')
                    {
                        IsQuoted = true;
                        HasToken = true;
                    }
                    else if (ActiveCharacter == ',' || ActiveCharacter == ';')
                    {
                        if (HasToken || ActiveCharacter == ',')
                        {
                            ListArgument.Add(Token.ToString().Trim());
                        }

                        Token.Clear();
                        HasToken = false;
                        IsTokenEnded = false;
                        if (ActiveCharacter == ';')
                        {
                            break;
                        }
                    }
                    else if (char.IsWhiteSpace(ActiveCharacter))
                    {
                        IsTokenEnded = HasToken;
                    }
                    else if (!IsTokenEnded)
                    {
                        Token.Append(ActiveCharacter);
                        HasToken = true;
                    }
                }

                ListStatement.Add(new GridMapStatement(Tag, ListArgument));
            }

            return ListStatement;
        }
    }
}
