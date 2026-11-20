using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActiveCondition
    {
        public string Name = "";
        public int Value = 1;
        public int Floor;
        public string Status = "";
        public string Circumstance = "";
        public int CircumstanceValue;
        public int Actions;
        public int FlatCheck;
        public int CastCheck;
        public string Clock = "";
        public int Rounds;
        public string Flag = "";
        public int Speed;
        public bool LosesReaction;
        public bool Help;
        public float Weight;
        public PlayerCharacter Source;

        public static ActiveCondition From(RollCondition Incoming, PlayerCharacter Source)
        {
            ActiveCondition Made = new ActiveCondition();
            Made.Copy(Incoming, Source);
            return Made;
        }

        public void Copy(RollCondition Incoming, PlayerCharacter Source)
        {
            Name = Incoming.Name;
            Value = Incoming.Value;
            Floor = Incoming.Floor;
            Status = Incoming.Status;
            Circumstance = Incoming.Circumstance;
            CircumstanceValue = Incoming.CircumstanceValue;
            Actions = Incoming.Actions;
            FlatCheck = Incoming.FlatCheck;
            CastCheck = Incoming.CastCheck;
            Clock = Incoming.Clock;
            Rounds = Incoming.Rounds;
            Flag = Incoming.Flag;
            Speed = Incoming.Speed;
            LosesReaction = Incoming.LosesReaction;
            Help = Incoming.Help;
            Weight = Incoming.Weight;
            if (Incoming.Clock == "Source")
            {
                this.Source = Source;
            }
        }
    }

    public class TypedDefense
    {
        public string Type = "";
        public int Resistance;
        public int Weakness;
        public bool Immune;
    }

    public static class BattleCondition
    {
        public static void Ensure(RollCondition Condition)
        {
            if (Condition == null || HasOperations(Condition))
            {
                return;
            }

            if (Condition.Name == "Frightened")
            {
                Condition.Status = "Attack,AC,Fortitude,Reflex,Will";
                Condition.Clock = "End";
                Condition.Weight = 3f;
            }
            else if (Condition.Name == "Enfeebled")
            {
                Condition.Status = "STR";
                Condition.Weight = 2f;
            }
            else if (Condition.Name == "Slowed")
            {
                Condition.Speed = Condition.Value;
                Condition.Weight = 2.5f;
            }
            else if (Condition.Name == "Off-guard")
            {
                Condition.Flag = "Off-guard";
                Condition.Circumstance = "AC";
                Condition.CircumstanceValue = 2;
                Condition.Clock = "Source";
                Condition.Weight = 2.5f;
            }
            else if (Condition.Name == "Prone" || Condition.Name == "Grabbed")
            {
                Condition.Flag = Condition.Name;
                Condition.Circumstance = "AC";
                Condition.CircumstanceValue = 2;
                Condition.Weight = 2f;
            }
            else if (Condition.Name == "Concealed")
            {
                Condition.Help = true;
                if (Condition.Scope == "Sight")
                {
                    Condition.Weight = 1.5f;
                }
                else
                {
                    Condition.Weight = 2f;
                }
                if (Condition.Scope != "Sight")
                {
                    Condition.Flag = "Concealed";
                    Condition.FlatCheck = 5;
                }
            }
            else if (Condition.Name == "Muzzled" || Condition.Name == "Charmed" || Condition.Name == "Commanded")
            {
                Condition.Flag = Condition.Name;
                if (Condition.Name == "Charmed")
                {
                    Condition.Weight = 3f;
                }
                else
                {
                    Condition.Weight = 2f;
                }
            }
        }

        public static bool HasOperations(RollCondition Condition)
        {
            return !string.IsNullOrEmpty(Condition.Status) || !string.IsNullOrEmpty(Condition.Circumstance) || Condition.CircumstanceValue > 0 || Condition.Actions > 0 || Condition.FlatCheck > 0
                || Condition.CastCheck > 0 || !string.IsNullOrEmpty(Condition.Clock) || !string.IsNullOrEmpty(Condition.Flag) || Condition.Speed > 0 || Condition.LosesReaction || Condition.Help
                || Condition.Weight > 0f;
        }

        public static bool Listed(string List, string Name)
        {
            if (string.IsNullOrEmpty(List) || string.IsNullOrEmpty(Name))
            {
                return false;
            }

            string[] ArrayParts = List.Split(',');
            for (int P = 0; P < ArrayParts.Length; P++)
            {
                if (string.Equals(ArrayParts[P].Trim(), Name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Harms(RollCondition Condition)
        {
            Ensure(Condition);
            if (Condition.Scope == "Sight" || Condition.Help)
            {
                return false;
            }

            return !string.IsNullOrEmpty(Condition.Status) || !string.IsNullOrEmpty(Condition.Circumstance) || !string.IsNullOrEmpty(Condition.Flag) || Condition.Actions > 0 || Condition.Speed > 0
                || Condition.FlatCheck > 0 || Condition.CastCheck > 0 || Condition.LosesReaction;
        }
    }
}
