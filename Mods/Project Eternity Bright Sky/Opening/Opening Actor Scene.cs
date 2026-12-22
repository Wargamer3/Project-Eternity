using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the settings after the square share: one character for each object of the script, that takes its motions from it and its place from the
    /// frame of its name in the camera's pack, and drops a shadow of its own volume.
    /// </summary>
    public abstract class OpeningActorScene : OpeningScene
    {
        private const int FootstepProgram = 21;
        private const int SecondStepDelay = 10;
        private const float SceneryShadowDrop = 20f;

        /// <summary>
        /// The ticks the cloths of a character just loaded take at once.
        /// </summary>
        protected const int ClothSettlingSteps = 10;

        protected readonly OpeningActor[] ArrayActor;

        /// <summary>
        /// The scene's wind, on the cloths of the characters IsActorInWind names, and the camera the cloths last stepped under.
        /// </summary>
        protected readonly DungeonWind Wind;
        private int ClothCamera;

        protected OpeningActorScene(OpeningStage Stage)
            : base(Stage)
        {
            ArrayActor = new OpeningActor[OpeningScript.ObjectCount];
            Wind = new DungeonWind(Stage.Randomizer);
            ClothCamera = OpeningScript.NoCamera;
        }

        protected bool IsActorShown(int ActorIndex)
        {
            return ArrayActor[ActorIndex] != null && ArrayActor[ActorIndex].Owner.IsShown;
        }

        /// <summary>
        /// Loads a character of a pack for an object; the eye pictures and shadow of the one it had go with it.
        /// </summary>
        protected void LoadActor(int ActorIndex, string PackPath, string ConfigName, float StartFrame)
        {
            ArrayActor[ActorIndex] = Stage.CreateActor(PackPath, ConfigName, ActorIndex, StartFrame);
        }

        protected void SetFace(int ActorIndex, OpeningFace NewFace)
        {
            if (ArrayActor[ActorIndex] == null || NewFace.Plate == null)
            {
                return;
            }

            ArrayActor[ActorIndex].Face = NewFace;
            Stage.WearPlate(ArrayActor[ActorIndex].Character.Model, NewFace.Plate);
        }

        /// <summary>
        /// A frame of an actor's model is not drawn from now on (draw_on 0).
        /// </summary>
        protected void HideActorNode(int ActorIndex, string FrameName)
        {
            if (ArrayActor[ActorIndex] == null || ArrayActor[ActorIndex].Character.Model == null)
            {
                return;
            }

            string NodeName = ArrayActor[ActorIndex].Character.Model.FindNodeName(FrameName);
            if (NodeName.Length > 0 && !ArrayActor[ActorIndex].Character.ListHiddenNode.Contains(NodeName))
            {
                ArrayActor[ActorIndex].Character.ListHiddenNode.Add(NodeName);
            }
        }

        protected void StepActorMotions(bool RestartsWhole)
        {
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A))
                {
                    ArrayActor[A].StepMotion(RestartsWhole);
                }
            }
        }

        /// <summary>
        /// The actor stands where the camera's pack puts the frame; it stays where it is without one.
        /// </summary>
        protected void PlaceActor(int ActorIndex, string FrameName)
        {
            Matrix FrameWorld;
            if (ArrayActor[ActorIndex] != null && Stage.Camera.GetFrame(FrameName, out FrameWorld))
            {
                ArrayActor[ActorIndex].Follow(FrameWorld, 0f);
            }
        }

        protected void StepActors()
        {
            Wind.Step();
            bool IsCut = Stage.Script.CameraNumber != ClothCamera;
            ClothCamera = Stage.Script.CameraNumber;
            for (int A = 0; A < ArrayActor.Length; ++A)
            {
                if (IsActorShown(A))
                {
                    ArrayActor[A].Step(Stage.Device, Stage.FrameStep, Stage.Randomizer);
                    int SettlingSteps = 0;
                    if (IsCut)
                    {
                        SettlingSteps = GetClothSettlingSteps(A, ClothCamera);
                    }

                    DungeonWind ActorWind = null;
                    if (IsActorInWind(A))
                    {
                        ActorWind = Wind;
                    }

                    ArrayActor[A].StepCloths(ActorWind, SettlingSteps);
                }
            }
        }

        protected virtual bool IsActorInWind(int ActorIndex)
        {
            return false;
        }

        /// <summary>
        /// ClothStep(-1) as a camera starts: the ticks an actor's cloths then take at once from rest, or 0 to go on as they hang.
        /// </summary>
        protected virtual int GetClothSettlingSteps(int ActorIndex, int CameraNumber)
        {
            return 0;
        }

        /// <summary>
        /// The way the shadows fall here: from the first light as it is, or zero when it is too level to reach the ground.
        /// </summary>
        protected static Vector3 GetShadowDirection(Vector3 LightDirection)
        {
            if (LightDirection.LengthSquared() == 0f)
            {
                return Vector3.Zero;
            }

            LightDirection.Normalize();
            if (Math.Abs(LightDirection.Y) <= DungeonShadows.LevelLight)
            {
                return Vector3.Zero;
            }

            return LightDirection;
        }

        protected void AddActorShadow(int ActorIndex, Vector3 Direction)
        {
            OpeningActor Caster = ArrayActor[ActorIndex];
            Caster.PoseShadow();
            if (Caster.ShadowModel == null)
            {
                return;
            }

            Stage.Shadows.AddCaster(Caster.ShadowMesh, Caster.ShadowModel, Caster.Character.ShadowWorld,
                Caster.Character.Position.Y - DungeonEventCharacter.ShadowDrop, Direction);
        }

        protected void AddPlaceShadow(OpeningModelPlace Place, Vector3 Direction)
        {
            if (Place.ShadowPath.Length == 0)
            {
                return;
            }

            CharacterModel ShadowModel = Stage.GetModel(Place.ShadowPath);
            if (ShadowModel != null)
            {
                Stage.Shadows.AddCaster(Stage.GetShadowMesh(Place.ShadowPath), ShadowModel, Place.World, Place.Position.Y - SceneryShadowDrop, Direction);
            }
        }

        /// <summary>
        /// The names of a place's hidden and turning frames, the game's without the codes after them, become those of its model's nodes; the
        /// hidden ones it lacks are dropped.
        /// </summary>
        protected void HidePlaceNodes(List<OpeningModelPlace> ListPlace, string[] ArrayFrameName)
        {
            foreach (OpeningModelPlace ActivePlace in ListPlace)
            {
                CharacterModel PlaceModel = Stage.GetModel(ActivePlace.ModelPath);
                if (PlaceModel == null)
                {
                    continue;
                }

                foreach (string FrameName in ArrayFrameName)
                {
                    string NodeName = PlaceModel.FindNodeName(FrameName);
                    if (NodeName.Length > 0)
                    {
                        ActivePlace.ListHiddenNode.Add(NodeName);
                    }
                }
            }
        }

        /// <summary>
        /// The fires of a cfg from one of its list on: those it flags burn, the others only glow.
        /// </summary>
        protected static List<DungeonFirePoint> GetFires(OpeningConfig Config, int First, int Count)
        {
            List<DungeonFirePoint> ListFire = new List<DungeonFirePoint>();
            for (int F = First; F < Config.ListFire.Count && F < First + Count; ++F)
            {
                int Layers = DungeonFirePoint.LightLayers;
                if (Config.ListFireFlag[F])
                {
                    Layers = DungeonFirePoint.TorchLayers;
                }

                ListFire.Add(new DungeonFirePoint(Config.ListFire[F].Position, Config.ListFire[F].CellCenter, Layers, Config.ListFire[F].Scale));
            }

            return ListFire;
        }

        /// <summary>
        /// A walk's two steps, at a frame of its motion and ten later, the second a key above the first. Wait is the ticks left since the last one,
        /// HeldTicks those a step holds the next; the ticks left now are returned.
        /// </summary>
        protected int StepFeet(int Wait, int HeldTicks, int WholeFrame, int FirstFrame, int FirstKey, Vector3 Position, float Near, float Far)
        {
            if (Wait > 0)
            {
                return Wait - 1;
            }

            if (WholeFrame == FirstFrame)
            {
                Stage.Sounds.Play(OpeningSounds.Ports.Effect, FootstepProgram, FirstKey, Position, Near, Far, Stage.Camera);
                return HeldTicks;
            }

            if (WholeFrame == FirstFrame + SecondStepDelay)
            {
                Stage.Sounds.Play(OpeningSounds.Ports.Effect, FootstepProgram, FirstKey + 1, Position, Near, Far, Stage.Camera);
                return HeldTicks;
            }

            return Wait;
        }
    }
}
