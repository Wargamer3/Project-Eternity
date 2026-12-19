using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Unlockable
    {
        public UnlcokableItemType ItemToUnlock;
        public List<UnlockRequirementEvaluator> ListUnlockRequirement;

        public Unlockable()
        {
            ListUnlockRequirement = new List<UnlockRequirementEvaluator>();
        }

        public Unlockable(BinaryReader BR)
        {
            string UnlockableType = BR.ReadString();
            ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[UnlockableType].LoadCopy(BR);

            byte ListUnlockRequirementCount = BR.ReadByte();
            ListUnlockRequirement = new List<UnlockRequirementEvaluator>();
            for (int R = 0; R < ListUnlockRequirementCount; ++R)
            {
                string RequirementName = BR.ReadString();

                UnlockRequirementEvaluator NewActionUnlockRequirement = LifeSimCharacterParams.DicRequirementByName[RequirementName].LoadCopy(BR);

                ListUnlockRequirement.Add(NewActionUnlockRequirement);
            }
        }

        public void Write(BinaryWriter BW)
        {
            ItemToUnlock.Write(BW);
            BW.Write((byte)ListUnlockRequirement.Count);

            foreach (UnlockRequirementEvaluator ActiveRequirement in ListUnlockRequirement)
            {
                ActiveRequirement.Write(BW);
            }
        }

        public void CheckUnlocks()
        {
            bool CanUnlock = true;

            foreach (UnlockRequirementEvaluator ActiveEvaluator in ListUnlockRequirement)
            {
                if (!ActiveEvaluator.CanBeUnlocked())
                {
                    CanUnlock = false;
                }
            }

            if (CanUnlock)
            {
                ItemToUnlock.Unlock();
            }
        }

        public void Init(LifeSimCharacterParams Params, List<StatsToAsign> ListStatBoost, Dictionary<string, ProficiencyLink> DicProficiency)
        {
            ItemToUnlock.Init(Params, ListStatBoost, DicProficiency);
            foreach (UnlockRequirementEvaluator ActiveRequirement in ListUnlockRequirement)
            {
                ActiveRequirement.Init(Params);
            }
        }

        public override string ToString()
        {
            return ItemToUnlock.UnlcokableTypeName;
        }
    }

    public abstract class UnlcokableItemType
    {
        public string UnlcokableTypeName;
        public LifeSimCharacterParams Params;
        protected List<StatsToAsign> ListSourceStatBoost;
        protected Dictionary<string, ProficiencyLink> DicSourceProficiency;

        protected UnlcokableItemType(string UnlcokableTypeName)
        {
            this.UnlcokableTypeName = UnlcokableTypeName;
        }

        public abstract void Unlock();

        public abstract UnlcokableItemType Copy();

        public abstract UnlcokableItemType LoadCopy(BinaryReader BR);

        public abstract void DoWrite(BinaryWriter BW);

        public void Write(BinaryWriter BW)
        {
            BW.Write(UnlcokableTypeName);

            DoWrite(BW);
        }

        internal void Init(LifeSimCharacterParams Params, List<StatsToAsign> ListStatBoost, Dictionary<string, ProficiencyLink> DicProficiency)
        {
            this.Params = Params;
            ListSourceStatBoost = ListStatBoost;
            DicSourceProficiency = DicProficiency;
        }

        public override string ToString()
        {
            return UnlcokableTypeName;
        }

        public static Dictionary<string, UnlcokableItemType> LoadFromAssembly(Assembly ActiveAssembly, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, UnlcokableItemType> DicEffect = new Dictionary<string, UnlcokableItemType>();

            List<UnlcokableItemType> ListSkillEffect = ReflectionHelper.GetObjectsFromBaseTypes<UnlcokableItemType>(TypeOfRequirement, ActiveAssembly.GetTypes(), Args);

            foreach (UnlcokableItemType Instance in ListSkillEffect)
            {
                DicEffect.Add(Instance.UnlcokableTypeName, Instance);
            }

            return DicEffect;
        }

        public static Dictionary<string, UnlcokableItemType> LoadFromAssemblyFiles(string[] ArrayFilePath, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, UnlcokableItemType> DicEffect = new Dictionary<string, UnlcokableItemType>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (ActiveAssembly == null)
                {
                    continue;
                }
                foreach (KeyValuePair<string, UnlcokableItemType> ActiveEffect in LoadFromAssembly(ActiveAssembly, TypeOfRequirement, Args))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }

            return DicEffect;
        }
    }
}
