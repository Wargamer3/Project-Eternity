namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How much of an expression a face shows: from 0 for none of it to 1 for that expression alone.
    /// </summary>
    public sealed class SceneExpressionPart
    {
        public readonly SceneDialoguePage.Expressions Expression;
        public float Part;

        public SceneExpressionPart(SceneDialoguePage.Expressions Expression, float Part)
        {
            this.Expression = Expression;
            this.Part = Part;
        }
    }
}
