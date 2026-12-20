#if !WINDOWS_UAP
using Roslyn;
#endif
using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;

namespace ProjectEternity.Core.Item
{
    public abstract class AutomaticSkillTargetType
    {
        public static readonly Dictionary<string, AutomaticSkillTargetType> DicDefaultTarget;//When you just need a placeholder outside of a game.

        public readonly string TargetType;

        static AutomaticSkillTargetType()
        {
            DicDefaultTarget = new Dictionary<string, AutomaticSkillTargetType>();
        }


        public AutomaticSkillTargetType(string TargetType)
        {
            this.TargetType = TargetType;
        }

        public static AutomaticSkillTargetType LoadCopy(BinaryReader BR, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            string TargetType = BR.ReadString();
            AutomaticSkillTargetType NewTarget = DicAutomaticSkillTarget[TargetType].Copy();
            NewTarget.Load(BR);

            return NewTarget;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(TargetType);
            DoSave(BW);
        }

        protected abstract void Load(BinaryReader BR);

        protected abstract void DoSave(BinaryWriter BW);

        public abstract bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect);

        //Applies the effects to the receivers this target chooses.
        public abstract void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName);
        public abstract AutomaticSkillTargetType Copy();

        public abstract void CopyMembers(AutomaticSkillTargetType Copy);

        public override string ToString()
        {
            return TargetType;
        }

        public virtual AutomaticSkillTargetType CopyAndReload(string ParamsID)
        {
            AutomaticSkillTargetType NewCopy = Copy();
            NewCopy.DoReload(ParamsID);

            return NewCopy;
        }

        protected virtual void DoReload(string ParamsID)
        {
        }

        public static Dictionary<string, AutomaticSkillTargetType> LoadAllTargetTypes()
        {
            HashSet<Assembly> SeenAssemblies = new HashSet<Assembly>();
            Dictionary<string, AutomaticSkillTargetType> DicTargetType = LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.AllDirectories), SeenAssemblies, typeof(AutomaticSkillTargetType));

            ReflectionHelper.ForEachUnseenAssembly(SeenAssemblies, delegate (Assembly ActiveAssembly)
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveRequirement in LoadFromAssembly(ActiveAssembly, typeof(AutomaticSkillTargetType)))
                {
                    DicTargetType.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            });

#if !WINDOWS_UAP
            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects", "*.csx", SearchOption.AllDirectories);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                if (!ReflectionHelper.TrackPluginAssembly(SeenAssemblies, ActiveAssembly))
                {
                    continue;
                }

                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveRequirement in LoadFromAssembly(ActiveAssembly, typeof(AutomaticSkillTargetType)))
                {
                    DicTargetType.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }

#endif
            return DicTargetType;
        }

        public static Dictionary<string, AutomaticSkillTargetType> LoadFromAssembly(Assembly ActiveAssembly, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, AutomaticSkillTargetType> DicTargetType = new Dictionary<string, AutomaticSkillTargetType>();

            List<AutomaticSkillTargetType> ListSkillEffect = ReflectionHelper.GetObjectsFromBaseTypes<AutomaticSkillTargetType>(TypeOfRequirement, ActiveAssembly.GetTypes(), Args);

            foreach (AutomaticSkillTargetType Instance in ListSkillEffect)
            {
                DicTargetType.Add(Instance.TargetType, Instance);
            }

            return DicTargetType;
        }

        public static Dictionary<string, AutomaticSkillTargetType> LoadFromAssemblyFiles(string[] ArrayFilePath, Type TypeOfRequirement, params object[] Args)
        {
            return LoadFromAssemblyFiles(ArrayFilePath, new HashSet<Assembly>(), TypeOfRequirement, Args);
        }

        public static Dictionary<string, AutomaticSkillTargetType> LoadFromAssemblyFiles(string[] ArrayFilePath, HashSet<Assembly> SeenAssemblies, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, AutomaticSkillTargetType> DicTargetType = new Dictionary<string, AutomaticSkillTargetType>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (!ReflectionHelper.TrackPluginAssembly(SeenAssemblies, ActiveAssembly))
                {
                    continue;
                }
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveRequirement in LoadFromAssembly(ActiveAssembly, TypeOfRequirement, Args))
                {
                    DicTargetType.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }

            return DicTargetType;
        }
    }

    public class EffectActivationExecuteOnly : AutomaticSkillTargetType
    {
        public static string Name = "Execute Only";

        public EffectActivationExecuteOnly()
            : base(Name)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return ActiveSkillEffect.CanActivate();
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                ActiveEffect.Copy().ExecuteEffect();
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new EffectActivationExecuteOnly();
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
