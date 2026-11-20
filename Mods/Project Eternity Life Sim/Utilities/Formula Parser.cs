using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimFormulaParser : FormulaParser
    {
        private LifeSimMap Map;
        private LifeSimBattleContext BattleContext;

        public LifeSimFormulaParser(LifeSimMap Map, LifeSimBattleContext BattleContext)
        {
            this.Map = Map;
            this.BattleContext = BattleContext;
        }

        protected override string ValueFromVariable(string Input)
        {
            while (Input[Input.Length - 1] == ' ') //Remove the spaces at the end of the buffer.
            {
                Input = Input.Remove(Input.Length - 1, 1);
            }
        
            while (Input[0] == ' ') //Remove the spaces at the start of the buffer.
            {
                Input = Input.Remove(0, 1);
            }
        
        
            string[] ArrayExpression = Input.Split('.');
            string ReturnExpression = null;
        
            if (ArrayExpression.Length >= 3)
            {
                if (ReturnExpression != null)
                {
                    return ReturnExpression;
                }
                else
                {
                    throw new Exception(Input + " is invalid");
                }
            }
            else if (ArrayExpression.Length == 2)
            {
                switch (ArrayExpression[0])
                {
                    case "map":
                    case "game":
                        switch (ArrayExpression[1])
                        {
        
                            default:
                                return Map.DicMapVariables[ArrayExpression[1]].ToString();
                        }
        
        
                    default:
                        if (ArrayExpression[0].Contains("player"))
                        {
                            string[] ArrayPlayerValue = ArrayExpression[0].Split(new[] { "player" }, StringSplitOptions.RemoveEmptyEntries);
                            if (ArrayPlayerValue.Length == 1)
                            {
                            }
                        }
        
                        throw new Exception(Input + " is invalid");
                }
            }
            else if (ArrayExpression.Length == 1)
            {
                switch (ArrayExpression[0])
                {
                }
        
        
                return ArrayExpression[0];
            }
            else
            {
                throw new Exception(Input + " is invalid");
            }
        }
    }
}
