using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A tip of a tutorial, the original's FISeqAct_TutorialTipsAnim: the trigger event group it waits for, the values the event must carry,
    /// the occurrence of those events that shows it, the delay before it shows, and its text, with FIButtons markups.
    /// A checkpoint event carries the checkpoint's number, 0 for the start gate, and a lap event the laps completed. A pickup, a shot, a shot fired backward and a hit
    /// on the player carry the weapon. A tip without values takes any event of its group. Every tip of the original shows once.
    /// </summary>
    public class RacingTutorialAction
    {
        public enum TriggerGroups { MapStarted, RaceStarted, Checkpoint, Lap, Pickup, Fired, FiredBackward, ImpactOnPlayer, OpponentDestroyed }

        public readonly TriggerGroups TriggerGroup;
        public readonly List<int> ListValue;
        public readonly List<RacingWeapon.WeaponTypes> ListWeaponType;
        public readonly int Occurrence;
        public readonly float Delay;
        public readonly string Text;

        public RacingTutorialAction(Dictionary<string, string> DicActionValueByField)
        {
            TriggerGroup = Enum.Parse<TriggerGroups>(DicActionValueByField["Trigger"]);
            ListValue = new List<int>();
            if (DicActionValueByField.ContainsKey("Values"))
            {
                foreach (string ActiveValue in DicActionValueByField["Values"].Split(','))
                {
                    ListValue.Add(int.Parse(ActiveValue, CultureInfo.InvariantCulture));
                }
            }

            ListWeaponType = new List<RacingWeapon.WeaponTypes>();
            if (DicActionValueByField.ContainsKey("Weapons"))
            {
                foreach (string WeaponName in DicActionValueByField["Weapons"].Split(','))
                {
                    ListWeaponType.Add(Enum.Parse<RacingWeapon.WeaponTypes>(WeaponName));
                }
            }

            Occurrence = 1;
            if (DicActionValueByField.ContainsKey("Occurrence"))
            {
                Occurrence = int.Parse(DicActionValueByField["Occurrence"], CultureInfo.InvariantCulture);
            }

            Delay = 0f;
            if (DicActionValueByField.ContainsKey("Delay"))
            {
                Delay = float.Parse(DicActionValueByField["Delay"], CultureInfo.InvariantCulture);
            }

            Text = DicActionValueByField["Text"];
        }

        public bool IsTriggeredByValue(int EventValue)
        {
            return ListValue.Count == 0 || ListValue.Contains(EventValue);
        }

        public bool IsTriggeredByWeapon(RacingWeapon.WeaponTypes EventWeaponType)
        {
            return ListWeaponType.Count == 0 || ListWeaponType.Contains(EventWeaponType);
        }
    }
}
