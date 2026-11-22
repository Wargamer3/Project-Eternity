using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;
#if !WINDOWS_UAP
using Roslyn;
#endif

namespace ProjectEternity.Core.Skill
{
    public abstract class ManualSkillTarget
    {
        public static readonly Dictionary<string, ManualSkillTarget> DicDefaultTarget;//When you just need a placeholder outside of a game.

        public readonly string TargetType;
        public readonly bool MustBeUsedAlone;

        static ManualSkillTarget()
        {
            DicDefaultTarget = new Dictionary<string, ManualSkillTarget>();
        }


        protected ManualSkillTarget(string TargetType, bool MustBeUsedAlone)
        {
            this.TargetType = TargetType;
            this.MustBeUsedAlone = MustBeUsedAlone;
        }

        public abstract ManualSkillTarget Copy();

        public abstract void ActivateSkillFromMenu(ManualSkill ActiveSkill);

        public abstract bool CanActivateOnTarget(ManualSkill ActiveSkill);

        // The target writes its forecast data through its game's parameters.
        public virtual bool PreviewForAI(ManualSkill ActiveSkill)
        {
            return false;
        }

        public void AddAndExecuteEffect(ManualSkill ActiveSkill, EffectHolder Effects, string LifetimeTurnValue)
        {
            for (int E = ActiveSkill.ListEffect.Count - 1; E >= 0; --E)
            {
                string LifeType = "";

                //Assign lifetype
                if (ActiveSkill.ListEffect[E].Lifetime[0].LifetimeType == SkillEffect.LifetimeTypeTurns)
                {
                    LifeType = LifetimeTurnValue;
                }

                Effects.AddAndExecuteEffect(ActiveSkill.ListEffect[E], ActiveSkill.Name, LifeType);
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(TargetType);

            DoSave(BW);
        }

        protected virtual void DoSave(BinaryWriter BW)
        {
        }

        protected virtual void Load(BinaryReader BR)
        {
        }

        public static ManualSkillTarget LoadCopy(BinaryReader BR, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            string TargetType = BR.ReadString();

            ManualSkillTarget NewManualSkillTarget = DicManualSkillTarget[TargetType].Copy();

            NewManualSkillTarget.Load(BR);

            return NewManualSkillTarget;
        }

        public virtual ManualSkillTarget CopyAndReload(string ParamsID)
        {
            ManualSkillTarget NewCopy = Copy();
            NewCopy.DoReload(ParamsID);

            return NewCopy;
        }

        protected virtual void DoReload(string ParamsID)
        {
        }

        public static Dictionary<string, ManualSkillTarget> LoadAllTargetTypes()
        {
            HashSet<Assembly> SeenAssemblies = new HashSet<Assembly>();
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget = LoadFromAssemblyFilesFromBaseType(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.AllDirectories), SeenAssemblies, typeof(ManualSkillTarget));

            ReflectionHelper.ForEachUnseenAssembly(SeenAssemblies, delegate (Assembly ActiveAssembly)
            {
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveTarget in LoadFromAssemblyFilesFromBaseType(ActiveAssembly, typeof(ManualSkillTarget)))
                {
                    DicManualSkillTarget.Add(ActiveTarget.Key, ActiveTarget.Value);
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

                foreach (KeyValuePair<string, ManualSkillTarget> ActiveTarget in LoadFromAssemblyFilesFromBaseType(ActiveAssembly, typeof(ManualSkillTarget)))
                {
                    DicManualSkillTarget.Add(ActiveTarget.Key, ActiveTarget.Value);
                }
            }

#endif

            return DicManualSkillTarget;
        }

        public static Dictionary<string, ManualSkillTarget> LoadFromAssembly(Assembly ActiveAssembly, params object[] Args)
        {
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();

            List<ManualSkillTarget> ListActivation = ReflectionHelper.GetObjectsFromBaseTypes<ManualSkillTarget>(typeof(ManualSkillTarget), ActiveAssembly.GetTypes(), Args);

            foreach (ManualSkillTarget Instance in ListActivation)
            {
                DicManualSkillTarget.Add(Instance.TargetType, Instance);
            }

            return DicManualSkillTarget;
        }

        public abstract void CopyMembers(ManualSkillTarget Copy);

        public static Dictionary<string, ManualSkillTarget> LoadFromAssemblyFiles(string[] ArrayFilePath, params object[] Args)
        {
            return LoadFromAssemblyFiles(ArrayFilePath, new HashSet<Assembly>(), Args);
        }

        public static Dictionary<string, ManualSkillTarget> LoadFromAssemblyFiles(string[] ArrayFilePath, HashSet<Assembly> SeenAssemblies, params object[] Args)
        {
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (!ReflectionHelper.TrackPluginAssembly(SeenAssemblies, ActiveAssembly))
                {
                    continue;
                }
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveTarget in LoadFromAssembly(ActiveAssembly, Args))
                {
                    DicManualSkillTarget.Add(ActiveTarget.Key, ActiveTarget.Value);
                }
            }

            return DicManualSkillTarget;
        }

        public static Dictionary<string, ManualSkillTarget> LoadFromAssemblyFilesFromBaseType(Assembly ActiveAssembly, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();
            List<ManualSkillTarget> ListTarget = ReflectionHelper.GetObjectsFromBaseTypes<ManualSkillTarget>(TypeOfRequirement, ActiveAssembly.GetTypes(), Args);

            foreach (ManualSkillTarget Instance in ListTarget)
            {
                DicManualSkillTarget.Add(Instance.TargetType, Instance);
            }

            return DicManualSkillTarget;
        }

        public static Dictionary<string, ManualSkillTarget> LoadFromAssemblyFilesFromBaseType(string[] ArrayFilePath, Type TypeOfRequirement, params object[] Args)
        {
            return LoadFromAssemblyFilesFromBaseType(ArrayFilePath, new HashSet<Assembly>(), TypeOfRequirement, Args);
        }

        public static Dictionary<string, ManualSkillTarget> LoadFromAssemblyFilesFromBaseType(string[] ArrayFilePath, HashSet<Assembly> SeenAssemblies, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, ManualSkillTarget> DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (!ReflectionHelper.TrackPluginAssembly(SeenAssemblies, ActiveAssembly))
                {
                    continue;
                }
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveTarget in LoadFromAssemblyFilesFromBaseType(ActiveAssembly, TypeOfRequirement, Args))
                {
                    DicManualSkillTarget.Add(ActiveTarget.Key, ActiveTarget.Value);
                }
            }

            return DicManualSkillTarget;
        }

        public override string ToString()
        {
            return TargetType;
        }
    }
}
