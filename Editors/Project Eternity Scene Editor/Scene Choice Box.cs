using System.Collections.Generic;
using System.Drawing;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A box of the tree of answers: a dialogue that asks something or a button to press, one of its answers, or a place the answers lead to.
    /// </summary>
    public sealed class SceneChoiceBox
    {
        // What the box shows: a question, or an answer to one. Both are null for a place.
        public readonly SceneChoice Question;
        public readonly SceneAnswer Answer;
        // The other scene a place stands for; empty for any other box.
        public readonly string ScenePath;
        public readonly Color Color;
        public readonly string Title;
        public readonly string Detail;
        // When an answer is offered, or taken by itself; empty for one always offered.
        public readonly string Condition;
        public readonly List<SceneChoiceBox> ListNextBox;
        public Rectangle Bounds;
        // The row under the answers of a question by which the scene goes on without any.
        public int PassY;

        public SceneChoiceBox(SceneChoice Question, SceneAnswer Answer, string ScenePath, Color Color, string Title, string Detail, string Condition)
        {
            this.Question = Question;
            this.Answer = Answer;
            this.ScenePath = ScenePath;
            this.Color = Color;
            this.Title = Title;
            this.Detail = Detail;
            this.Condition = Condition;
            ListNextBox = new List<SceneChoiceBox>();
        }
    }
}
