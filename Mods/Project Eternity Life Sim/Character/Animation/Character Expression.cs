using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How far an expression takes each shape of a face: 0 leaves it at rest and 1 takes it all the way.
    /// </summary>
    public sealed class CharacterExpression
    {
        private static readonly Dictionary<SceneDialoguePage.Expressions, CharacterExpression> DicShownExpression = CreateExpressions();

        public readonly Dictionary<string, float> DicPartByShapeName;
        // The shapes of the lids: a blink takes their place.
        public readonly Dictionary<string, float> DicPartByLidShapeName;
        // How far the eyes stay closed between two blinks.
        public float ClosedLidPart { get; private set; }
        // How far the eyes stay down while they look at nothing.
        public float LowLookPart { get; private set; }
        // How far the mouth stays round while it says nothing.
        public float RoundMouthPart { get; private set; }
        // How far it opens, and shows the teeth, once the scene asks for its open side.
        public float OpenMouthPart { get; private set; }
        public float WideMouthPart { get; private set; }

        private CharacterExpression(SceneDialoguePage.Expressions Expression)
        {
            DicPartByShapeName = new Dictionary<string, float>();
            DicPartByLidShapeName = new Dictionary<string, float>();
            OpenMouthPart = .2f;
            switch (Expression)
            {
                case SceneDialoguePage.Expressions.Serious:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, .4f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .2f);
                    break;

                case SceneDialoguePage.Expressions.Gentle:
                    DicPartByShapeName.Add(CharacterFace.SmileName, .4f);
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .2f);
                    ClosedLidPart = .1f;
                    break;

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

                case SceneDialoguePage.Expressions.Laughing:
                    DicPartByShapeName.Add(CharacterFace.SmileName, 1f);
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, .6f);
                    AddLidShapes(CharacterFace.LeftJoyName, CharacterFace.RightJoyName, 1f);
                    OpenMouthPart = .8f;
                    break;

                case SceneDialoguePage.Expressions.Delighted:
                    DicPartByShapeName.Add(CharacterFace.SmileName, 1f);
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, .9f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, .4f);
                    OpenMouthPart = .5f;
                    break;

                case SceneDialoguePage.Expressions.Angry:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, 1f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .7f);
                    ClosedLidPart = .2f;
                    SetTeeth(.5f);
                    break;

                case SceneDialoguePage.Expressions.Annoyed:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, .6f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .45f);
                    ClosedLidPart = .35f;
                    break;

                case SceneDialoguePage.Expressions.Furious:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, 1.3f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, 1f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, .35f);
                    SetTeeth(.8f);
                    break;

                case SceneDialoguePage.Expressions.Tense:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, .5f);
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .3f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .5f);
                    SetTeeth(.45f);
                    break;

                case SceneDialoguePage.Expressions.Worried:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .85f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .4f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, .45f);
                    break;

                case SceneDialoguePage.Expressions.Sad:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, 1f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .8f);
                    LowLookPart = .5f;
                    ClosedLidPart = .22f;
                    break;

                case SceneDialoguePage.Expressions.Surprised:
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, 1f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, 1f);
                    RoundMouthPart = .6f;
                    break;

                case SceneDialoguePage.Expressions.Scared:
                    DicPartByShapeName.Add(CharacterFace.RaisedBrowName, .5f);
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .9f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .4f);
                    AddLidShapes(CharacterFace.LeftWideEyeName, CharacterFace.RightWideEyeName, .9f);
                    SetTeeth(.4f);
                    break;

                case SceneDialoguePage.Expressions.Weary:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .4f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .2f);
                    LowLookPart = .25f;
                    ClosedLidPart = .45f;
                    break;

                case SceneDialoguePage.Expressions.Disappointed:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .6f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .6f);
                    LowLookPart = .7f;
                    ClosedLidPart = .3f;
                    break;

                case SceneDialoguePage.Expressions.Crying:
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, 1.2f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, 1f);
                    LowLookPart = .5f;
                    ClosedLidPart = .65f;
                    OpenMouthPart = .35f;
                    break;

                case SceneDialoguePage.Expressions.Hurt:
                    DicPartByShapeName.Add(CharacterFace.AngryBrowName, .6f);
                    DicPartByShapeName.Add(CharacterFace.SadBrowName, .6f);
                    DicPartByShapeName.Add(CharacterFace.FrownName, .7f);
                    ClosedLidPart = .6f;
                    SetTeeth(.7f);
                    break;

                case SceneDialoguePage.Expressions.Asleep:
                    ClosedLidPart = 1f;
                    break;
            }
        }

        private static Dictionary<SceneDialoguePage.Expressions, CharacterExpression> CreateExpressions()
        {
            Dictionary<SceneDialoguePage.Expressions, CharacterExpression> DicCreatedExpression = new Dictionary<SceneDialoguePage.Expressions, CharacterExpression>();
            foreach (SceneDialoguePage.Expressions Expression in Enum.GetValues(typeof(SceneDialoguePage.Expressions)))
            {
                DicCreatedExpression.Add(Expression, new CharacterExpression(Expression));
            }

            return DicCreatedExpression;
        }

        public static CharacterExpression Get(SceneDialoguePage.Expressions Expression)
        {
            return DicShownExpression[Expression];
        }

        private void AddLidShapes(string LeftShapeName, string RightShapeName, float Part)
        {
            DicPartByLidShapeName.Add(LeftShapeName, Part);
            DicPartByLidShapeName.Add(RightShapeName, Part);
        }

        // The mouth opens on clenched teeth.
        private void SetTeeth(float Part)
        {
            OpenMouthPart = 0f;
            WideMouthPart = Part;
        }
    }
}
