using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Stands for the world of the open game, so the workbench finds, marks and moves its characters. The game alone draws it.
    /// </summary>
    public sealed class SceneGameWorld : ICinematicWorld
    {
        public readonly SceneViewCast Cast;
        // In the order of the cast.
        private readonly List<SceneGameBody> ListBody;

        // The view of the game's own camera isn't known here: nothing can be marked before the scene shows a camera.
        public Matrix View
        {
            get
            {
                return Matrix.Identity;
            }
        }

        public Matrix Projection
        {
            get
            {
                return Matrix.Identity;
            }
        }

        public float NearPlane
        {
            get
            {
                return Cast.NearPlane;
            }
        }

        public float FarPlane
        {
            get
            {
                return Cast.FarPlane;
            }
        }

        public SceneGameWorld(SceneViewCast Cast)
        {
            this.Cast = Cast;
            ListBody = new List<SceneGameBody>();
            foreach (SceneViewCharacter CastCharacter in Cast.ListCharacter)
            {
                ListBody.Add(new SceneGameBody(CastCharacter));
            }
        }

        public void SetPoses(List<Matrix[]> ListBodyPose)
        {
            for (int B = 0; B < ListBody.Count; B++)
            {
                ListBody[B].SetPose(ListBodyPose[B]);
            }
        }

        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            for (int C = 0; C < Cast.ListCharacter.Count; C++)
            {
                SceneViewCharacter CastCharacter = Cast.ListCharacter[C];
                if (CastCharacter.WorldName == CharacterName)
                {
                    return new CinematicWorldCharacter(CharacterName, ListBody[C], CastCharacter.Position, CastCharacter.Rotation, CastCharacter.Scale);
                }
            }

            // The game wasn't asked for that one yet.
            SceneGameBody MissingBody = new SceneGameBody(new SceneViewCharacter(CharacterName));
            return new CinematicWorldCharacter(CharacterName, MissingBody, Vector3.Zero, Quaternion.Identity, Vector3.One);
        }

        public void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter)
        {
        }
    }
}
