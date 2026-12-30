using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The joints of a character at one moment: the place and the turn of each on its holder, and where that puts them in the model.
    /// </summary>
    public sealed class StageJointPose
    {
        private readonly StageJointTree Tree;
        private readonly Vector3[] ArrayPlace;
        private readonly Quaternion[] ArrayTurn;
        private readonly Vector3[] ArrayModelPlace;
        private readonly Quaternion[] ArrayModelTurn;
        // Those whose place in the model was already found.
        private readonly bool[] ArrayIsFound;
        // How much bigger than its model a rule makes a joint.
        public readonly Vector3[] ArraySize;

        public StageJointPose(StageJointTree Tree)
        {
            this.Tree = Tree;
            int JointCount = Tree.ArrayHolderIndex.Length;
            ArrayPlace = new Vector3[JointCount];
            ArrayTurn = new Quaternion[JointCount];
            ArrayModelPlace = new Vector3[JointCount];
            ArrayModelTurn = new Quaternion[JointCount];
            ArrayIsFound = new bool[JointCount];
            ArraySize = new Vector3[JointCount];
            Array.Fill(ArraySize, Vector3.One);
            Rest();
        }

        /// <summary>
        /// Puts every joint back where it is before any animation.
        /// </summary>
        public void Rest()
        {
            Array.Copy(Tree.ArrayRestPlace, ArrayPlace, ArrayPlace.Length);
            Array.Copy(Tree.ArrayRestTurn, ArrayTurn, ArrayTurn.Length);
            Array.Clear(ArrayIsFound, 0, ArrayIsFound.Length);
        }

        public Vector3 GetModelPlace(int JointIndex)
        {
            FindInModel(JointIndex);
            return ArrayModelPlace[JointIndex];
        }

        public Quaternion GetModelTurn(int JointIndex)
        {
            FindInModel(JointIndex);
            return ArrayModelTurn[JointIndex];
        }

        /// <summary>
        /// The turn of what holds a joint.
        /// </summary>
        public Quaternion GetHolderTurn(int JointIndex)
        {
            int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            if (HolderIndex < 0)
            {
                return Quaternion.Identity;
            }

            return GetModelTurn(HolderIndex);
        }

        /// <summary>
        /// A place that goes with a joint.
        /// </summary>
        public Vector3 GetSpot(int JointIndex, Vector3 Offset)
        {
            FindInModel(JointIndex);
            return ArrayModelPlace[JointIndex] + Vector3.Transform(Offset, ArrayModelTurn[JointIndex]);
        }

        public Vector3 GetPlace(int JointIndex)
        {
            return ArrayPlace[JointIndex];
        }

        public Quaternion GetTurn(int JointIndex)
        {
            return ArrayTurn[JointIndex];
        }

        public void SetPlace(int JointIndex, Vector3 Place)
        {
            ArrayPlace[JointIndex] = Place;
            Forget(JointIndex);
        }

        public void SetTurn(int JointIndex, Quaternion Turn)
        {
            ArrayTurn[JointIndex] = Turn;
            Forget(JointIndex);
        }

        /// <summary>
        /// Puts a joint somewhere in the model, whatever holds it.
        /// </summary>
        public void SetModelPlace(int JointIndex, Vector3 ModelPlace)
        {
            int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            if (HolderIndex < 0)
            {
                SetPlace(JointIndex, ModelPlace);
                return;
            }

            SetPlace(JointIndex, Vector3.Transform(ModelPlace - GetModelPlace(HolderIndex), Quaternion.Conjugate(GetModelTurn(HolderIndex))));
        }

        public void SetModelTurn(int JointIndex, Quaternion ModelTurn)
        {
            int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            if (HolderIndex < 0)
            {
                SetTurn(JointIndex, Quaternion.Normalize(ModelTurn));
                return;
            }

            SetTurn(JointIndex, Quaternion.Normalize(Quaternion.Conjugate(GetModelTurn(HolderIndex)) * ModelTurn));
        }

        /// <summary>
        /// Takes a joint as something else posed it in the model. What holds it has to be taken before it.
        /// </summary>
        public void TakeModelPose(int JointIndex, Vector3 ModelPlace, Quaternion ModelTurn)
        {
            ArrayModelPlace[JointIndex] = ModelPlace;
            ArrayModelTurn[JointIndex] = ModelTurn;
            ArrayIsFound[JointIndex] = true;
            int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            if (HolderIndex < 0)
            {
                ArrayPlace[JointIndex] = ModelPlace;
                ArrayTurn[JointIndex] = ModelTurn;
                return;
            }

            Quaternion FromHolder = Quaternion.Conjugate(ArrayModelTurn[HolderIndex]);
            ArrayPlace[JointIndex] = Vector3.Transform(ModelPlace - ArrayModelPlace[HolderIndex], FromHolder);
            ArrayTurn[JointIndex] = FromHolder * ModelTurn;
        }

        // What hangs from a joint is found after it, so it has nothing to forget while the joint is not found.
        private void Forget(int JointIndex)
        {
            if (!ArrayIsFound[JointIndex])
            {
                return;
            }

            ArrayIsFound[JointIndex] = false;
            foreach (int AttachedIndex in Tree.ArrayAttachedIndex[JointIndex])
            {
                ArrayIsFound[AttachedIndex] = false;
            }
        }

        private void FindInModel(int JointIndex)
        {
            if (ArrayIsFound[JointIndex])
            {
                return;
            }

            ArrayIsFound[JointIndex] = true;
            int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
            if (HolderIndex < 0)
            {
                ArrayModelPlace[JointIndex] = ArrayPlace[JointIndex];
                ArrayModelTurn[JointIndex] = ArrayTurn[JointIndex];
                return;
            }

            FindInModel(HolderIndex);
            ArrayModelPlace[JointIndex] = ArrayModelPlace[HolderIndex] + Vector3.Transform(ArrayPlace[JointIndex], ArrayModelTurn[HolderIndex]);
            ArrayModelTurn[JointIndex] = ArrayModelTurn[HolderIndex] * ArrayTurn[JointIndex];
        }
    }
}
