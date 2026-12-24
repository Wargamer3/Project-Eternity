namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the Notebook tells about something a townsperson asked for (quest1.cfg): its name, what it is about, and what Max thinks of it before and after.
    /// </summary>
    public class QuestNote
    {
        private const int CommentOpen = 1;
        private const int CommentCleared = 2;

        public readonly string Name;
        private readonly string[] ArrayComment;

        public QuestNote(string Name)
        {
            this.Name = Name;
            ArrayComment = new string[] { string.Empty, string.Empty, string.Empty };
        }

        public void SetComment(int CommentNumber, string Comment)
        {
            ArrayComment[CommentNumber] = Comment.Replace("\\n", "\n");
        }

        public string GetDescription()
        {
            return ArrayComment[0];
        }

        public string GetThought(bool IsCleared)
        {
            if (IsCleared)
            {
                return ArrayComment[CommentCleared];
            }

            return ArrayComment[CommentOpen];
        }
    }
}
