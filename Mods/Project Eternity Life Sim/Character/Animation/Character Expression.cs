using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How far an expression takes each shape of a face: 0 leaves it at rest and 1 takes it all the way.
    /// </summary>
    public sealed class CharacterExpression
    {
        public readonly SceneDialoguePage.Expressions Expression;
        // At most four shapes, both lists together: the mouth and the lids move over them, and a face mixes eight at a time.
        public readonly Dictionary<string, float> DicPartByShapeName;
        // The shapes of the lids: a blink takes their place.
        public readonly Dictionary<string, float> DicPartByLidShapeName;
        // How far the eyes stay closed between two blinks.
        public readonly float ClosedLidPart;
        // How far the mouth stays round while it says nothing.
        public readonly float RoundMouthPart;

        public CharacterExpression(SceneDialoguePage.Expressions Expression)
        {
            this.Expression = Expression;
            DicPartByShapeName = new Dictionary<string, float>();
            DicPartByLidShapeName = new Dictionary<string, float>();
            switch (Expression)
            {
                case SceneDialoguePage.Expressions.Smiling:
                    DicPartByShapeName.Add(CharacterFace.SmileName, .7f);
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, .25f);
                    break;

                case SceneDialoguePage.Expressions.Happy:
                    DicPartByShapeName.Add(CharacterFace.SmileName, 1f);
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, .5f);
                    // The eyes only narrow: closed further, they look like they laugh.
                    AddLidShapes(CharacterFace.LeftJoyName, CharacterFace.RightJoyName, .2f);
                    break;

                case SceneDialoguePage.Expressions.Sad:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, 1f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .8f);
                    DicPartByShapeName.Add(CharacterFace.LowLookName, .5f);
                    ClosedLidPart = .22f;
                    break;

                case SceneDialoguePage.Expressions.Worried:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .85f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .4f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, .45f);
                    break;

                case SceneDialoguePage.Expressions.Angry:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, 1f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .7f);
                    ClosedLidPart = .2f;
                    break;

                case SceneDialoguePage.Expressions.Surprised:
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, 1f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, 1f);
                    RoundMouthPart = .6f;
                    break;
            }
        }

        private void AddLidShapes(string LeftShapeName, string RightShapeName, float Part)
        {
            DicPartByLidShapeName.Add(LeftShapeName, Part);
            DicPartByLidShapeName.Add(RightShapeName, Part);
        }
    }
}
