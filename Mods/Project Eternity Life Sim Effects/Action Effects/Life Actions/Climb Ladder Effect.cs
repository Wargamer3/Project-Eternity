using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Climbing up or down the built ladder the activation context targets.
    /// </summary>
    public class ClimbLadderEffect : LifeFurnitureEffect
    {
        public const string ClimbLadderEffectName = "Climb Ladder";

        private bool _Descends;

        public ClimbLadderEffect()
            : base(ClimbLadderEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Descends);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ClimbLadderEffect LoadedEffect = new ClimbLadderEffect();

            LoadedEffect._Descends = BR.ReadBoolean();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        // A climber above the middle of the ladder can only go down, one below can only go up.
        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            if (!IsTargetingFurniture() || ActivationContext.TargetObject.Tag != BuiltLadder.Name || !ActivationContext.User.Movement.Body.CanLadder)
            {
                return false;
            }

            NavOffMeshLink LadderLink = GetTargetedLadderLink();
            if (LadderLink == null)
            {
                return false;
            }

            bool IsClimberAtTheTop = ActivationContext.User.Position.Z > (LadderLink.Start.Z + LadderLink.End.Z) * .5f;

            return IsClimberAtTheTop == _Descends;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            ActivateAutomatedAction();
        }

        // The walk to the other end of the ladder crosses its climb link.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            NavOffMeshLink LadderLink = GetTargetedLadderLink();
            Vector3 Destination = LadderLink.End;

            if (_Descends)
            {
                Destination = LadderLink.Start;
            }

            CharacterJourney.QueueWalk(ActivationContext.User, Destination, ActivationContext.TargetObject.Chunk);
        }

        // The climb link of the targeted ladder inside the structure that holds it, or null when the ladder leads nowhere.
        private NavOffMeshLink GetTargetedLadderLink()
        {
            BelievedObject TargetLadder = Params.ActivationContext.TargetObject;
            Vector3 LadderPosition = ChunkOrigin.PieceToChunk(TargetLadder.Chunk, TargetLadder.Furniture, TargetLadder.Furniture.Position);
            List<Structure> ListNearbyStructure = new List<Structure>();
            List<PieceGroup> ListNearbyGroup = new List<PieceGroup>();

            StructureWorld.Near(TargetLadder.Chunk, LadderPosition.X, LadderPosition.Y, LadderPosition.X, LadderPosition.Y, ListNearbyStructure, ListNearbyGroup);
            foreach (PieceGroup NearbyGroup in ListNearbyGroup)
            {
                if (NearbyGroup.Furniture.Contains(TargetLadder.Furniture))
                {
                    return BuiltLadder.Link(TargetLadder.Furniture, NearbyGroup.Buildings, TargetLadder.Chunk, NearbyGroup.Shift);
                }
            }

            return null;
        }

        #region Properties

        [Category("Ladder")]
        [Description("True to climb down from the top, false to climb up from the bottom.")]
        [DefaultValue(false)]
        public bool Descends
        {
            get
            {
                return _Descends;
            }
            set
            {
                _Descends = value;
            }
        }

        #endregion
    }
}
