using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// MENU_ASK_MODE_ROD_POINTS: the page where a rod's fishing points raise its five abilities, 100 of them for one point of an ability.
    /// </summary>
    public class DarkCloud2RodPoints
    {
        public enum Steps { Closed, Adjust, AskKeep, AskLeave }

        public enum PointResults { None, Cursor, Nothing, Keep, Leave, Kept, Left, Back }

        private const int AbilityCount = 5;
        private const int RepeatDelay = 20;
        private const int RepeatInterval = 3;

        public Steps Step;
        public int Ability;
        private OwnedWeapon Rod;
        private readonly int[] ArraySavedAbility;
        private int SavedPoints;
        private int HeldUpdates;

        public DarkCloud2RodPoints()
        {
            Step = Steps.Closed;
            Ability = 0;
            Rod = null;
            ArraySavedAbility = new int[AbilityCount];
            SavedPoints = 0;
            HeldUpdates = 0;
        }

        public void Open(OwnedWeapon NewRod)
        {
            Rod = NewRod;
            Ability = 0;
            HeldUpdates = 0;
            SavedPoints = Rod.SynthPoints;
            for (int A = 0; A < AbilityCount; ++A)
            {
                ArraySavedAbility[A] = Rod.Attributes.GetValue(A);
            }

            Step = Steps.Adjust;
        }

        /// <summary>
        /// One update of the page: Side is the held direction, 1 to raise the ability and -1 to take back what was just given.
        /// </summary>
        public PointResults Update(bool IsUpPressed, bool IsDownPressed, int Side, bool IsConfirmPressed, bool IsCancelPressed)
        {
            if (IsConfirmPressed)
            {
                if (Rod.SynthPoints == SavedPoints)
                {
                    return PointResults.Nothing;
                }

                Step = Steps.AskKeep;
                return PointResults.Keep;
            }

            if (IsCancelPressed)
            {
                Step = Steps.AskLeave;
                return PointResults.Leave;
            }

            if (IsUpPressed && Ability > 0)
            {
                --Ability;
                return PointResults.Cursor;
            }

            if (IsDownPressed && Ability < AbilityCount - 1)
            {
                ++Ability;
                return PointResults.Cursor;
            }

            if (Side == 0)
            {
                HeldUpdates = 0;
                return PointResults.None;
            }

            ++HeldUpdates;
            if (HeldUpdates != 1 && (HeldUpdates < RepeatDelay || HeldUpdates % RepeatInterval != 0))
            {
                return PointResults.None;
            }

            int Value = Rod.Attributes.GetValue(Ability);
            if (Side < 0 && Value > ArraySavedAbility[Ability])
            {
                Rod.Attributes.SetValue(Ability, Value - 1);
                Rod.SynthPoints += DarkCloud2FishingRod.AbilityPrice;
                return PointResults.Cursor;
            }

            if (Side > 0 && Rod.SynthPoints >= DarkCloud2FishingRod.AbilityPrice && Value < DarkCloud2FishingRod.AbilityLimit)
            {
                Rod.Attributes.SetValue(Ability, Value + 1);
                Rod.SynthPoints -= DarkCloud2FishingRod.AbilityPrice;
                return PointResults.Cursor;
            }

            return PointResults.None;
        }

        /// <summary>
        /// The answer to the question: yes keeps or gives back the points and closes the page.
        /// </summary>
        public PointResults Answer(bool IsYes)
        {
            if (!IsYes)
            {
                Step = Steps.Adjust;
                return PointResults.Back;
            }

            if (Step == Steps.AskKeep)
            {
                Step = Steps.Closed;
                return PointResults.Kept;
            }

            for (int A = 0; A < AbilityCount; ++A)
            {
                Rod.Attributes.SetValue(A, ArraySavedAbility[A]);
            }

            Rod.SynthPoints = SavedPoints;
            Step = Steps.Closed;
            return PointResults.Left;
        }
    }
}
