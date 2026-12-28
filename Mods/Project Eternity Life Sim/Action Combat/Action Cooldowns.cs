using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a fighter can't use again yet in an action fight, by the key of its capability (ActionShortcuts.GetKey).
    public sealed class ActionCooldowns
    {
        private readonly Dictionary<string, double> DicRemainingByKey;
        private readonly Dictionary<string, double> DicLengthByKey;

        public ActionCooldowns()
        {
            DicRemainingByKey = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            DicLengthByKey = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        }

        public void TakeOver(ActionCooldowns OtherCooldowns)
        {
            foreach (KeyValuePair<string, double> RunningCooldown in OtherCooldowns.DicRemainingByKey)
            {
                DicRemainingByKey[RunningCooldown.Key] = RunningCooldown.Value;
                DicLengthByKey[RunningCooldown.Key] = OtherCooldowns.DicLengthByKey[RunningCooldown.Key];
            }
        }

        public void Start(string CapabilityKey, double Seconds)
        {
            DicRemainingByKey[CapabilityKey] = Seconds;
            DicLengthByKey[CapabilityKey] = Seconds;
        }

        // What was started did nothing after all.
        public void Cancel(string CapabilityKey)
        {
            DicRemainingByKey.Remove(CapabilityKey);
        }

        public void Advance(double Seconds)
        {
            foreach (string CapabilityKey in new List<string>(DicRemainingByKey.Keys))
            {
                DicRemainingByKey[CapabilityKey] -= Seconds;
                if (DicRemainingByKey[CapabilityKey] <= 0d)
                {
                    DicRemainingByKey.Remove(CapabilityKey);
                }
            }
        }

        public bool IsReady(string CapabilityKey)
        {
            return !DicRemainingByKey.ContainsKey(CapabilityKey);
        }

        // 0 once it is ready.
        public double GetRemainingSeconds(string CapabilityKey)
        {
            double RemainingSeconds;
            DicRemainingByKey.TryGetValue(CapabilityKey, out RemainingSeconds);
            return RemainingSeconds;
        }

        // From 1 as it starts to 0 once it is ready.
        public float GetRemainingShare(string CapabilityKey)
        {
            if (IsReady(CapabilityKey))
            {
                return 0f;
            }

            return Convert.ToSingle(DicRemainingByKey[CapabilityKey] / DicLengthByKey[CapabilityKey]);
        }
    }
}
