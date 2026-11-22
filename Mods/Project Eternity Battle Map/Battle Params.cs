using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Effects;
#if !WINDOWS_UAP
using Roslyn;
#endif

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    /// <summary>
    /// Local parameters used by Effects.
    /// </summary>
    public class BattleParams
    {
        // This class is shared through every RobotEffects used to temporary pass variables to effects.
        // Because it is shared through all effect, its variables will constantly change and must be kept as a member after being activated.
        // There should never be more than one instance of the global context.
        public readonly BattleContext GlobalContext;

        public readonly UnitQuickLoadEffectContext GlobalQuickLoadContext;

        public BattleMap Map;
        public FormulaParser ActiveParser;

        public Dictionary<string, Unit> DicUnitType;
        public Dictionary<string, BaseEffect> DicEffect;
        public Dictionary<string, BaseSkillRequirement> DicRequirement;
        public Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;
        public Dictionary<string, ManualSkillTarget> DicManualSkillTarget;
        public Dictionary<string, Mutator> DicMutator;

        public BattleParams()
        {
            GlobalContext = new BattleContext();

            GlobalQuickLoadContext = new UnitQuickLoadEffectContext();

            DicUnitType = new Dictionary<string, Unit>();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();
            DicMutator = new Dictionary<string, Mutator>();
        }

        public BattleParams(BattleContext GlobalContext)
        {
            this.GlobalContext = GlobalContext;

            GlobalQuickLoadContext = new UnitQuickLoadEffectContext();

            DicUnitType = new Dictionary<string, Unit>();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();
            DicMutator = new Dictionary<string, Mutator>();

#if !WINDOWS_UAP
            if (!Directory.Exists("Units"))
            {
                return;
            }

#endif

            LoadUnits();
            LoadEffects();
            LoadSkillRequirements();
            LoadAutomaticSkillActivation();
            LoadManualSkillActivation();
            LoadMutators();
        }

        public virtual void Reload(BattleParams Clone, string ParamsID)
        {
            foreach (KeyValuePair<string, Unit> ActiveUnit in Clone.DicUnitType)
            {
                DicUnitType.Add(ActiveUnit.Key, ActiveUnit.Value);
            }

            foreach (KeyValuePair<string, BaseEffect> ActiveEffect in Clone.DicEffect)
            {
                DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value.CopyAndReload(ParamsID));
            }

            foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in Clone.DicRequirement)
            {
                DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value.CopyAndReload(ParamsID));
            }

            foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in Clone.DicAutomaticSkillTarget)
            {
                DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value.CopyAndReload(ParamsID));
            }

            foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in Clone.DicManualSkillTarget)
            {
                DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value.CopyAndReload(ParamsID));
            }
        }

        protected virtual void LoadUnits()
        {
#if WINDOWS_UAP
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Units", SearchOption.AllDirectories))
            {
                foreach (KeyValuePair<string, Unit> ActiveEntry in Unit.LoadFromAssembly(ActiveAssembly))
                {
                    DicUnitType.Add(ActiveEntry.Key, ActiveEntry.Value);
                }
            }
#else
            foreach (KeyValuePair<string, Unit> ActiveUnit in Unit.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Units", SearchOption.TopDirectoryOnly)))
            {
                DicUnitType.Add(ActiveUnit.Key, ActiveUnit.Value);
            }

#if !WINDOWS_UAP
            foreach (Assembly ActiveAssembly in RoslynWrapper.GetCompiledAssembliesFromFolder("Units", "*.csx", SearchOption.TopDirectoryOnly))
            {
                foreach (KeyValuePair<string, Unit> ActiveUnit in Unit.LoadFromAssembly(ActiveAssembly))
                {
                    DicUnitType.Add(ActiveUnit.Key, ActiveUnit.Value);
                }
            }
#endif

            foreach (KeyValuePair<string, Unit> ActiveUnit in Unit.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Units/Battle Map", SearchOption.TopDirectoryOnly), this))
            {
                DicUnitType.Add(ActiveUnit.Key, ActiveUnit.Value);
            }

#if !WINDOWS_UAP
            foreach (Assembly ActiveAssembly in RoslynWrapper.GetCompiledAssembliesFromFolder("Units/Battle Map", " *.csx", SearchOption.TopDirectoryOnly))
            {
                foreach (KeyValuePair<string, Unit> ActiveUnit in Unit.LoadFromAssembly(ActiveAssembly, this))
                {
                    DicUnitType.Add(ActiveUnit.Key, ActiveUnit.Value);
                }
            }
#endif
        #endif
        }

        protected virtual void LoadEffects()
        {
#if WINDOWS_UAP
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Effects", SearchOption.AllDirectories))
            {
                foreach (KeyValuePair<string, BaseEffect> ActiveEntry in BaseEffect.LoadFromAssembly(ActiveAssembly, typeof(SkillEffect), new UnitEffectParams(GlobalContext, GlobalQuickLoadContext)))
                {
                    DicEffect.Add(ActiveEntry.Key, ActiveEntry.Value);
                }
            }
#else
            foreach (KeyValuePair<string, BaseEffect> ActiveEffect in
                BaseEffect.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.TopDirectoryOnly), typeof(SkillEffect), new UnitEffectParams(GlobalContext, GlobalQuickLoadContext)))
            {
                DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }
            foreach (KeyValuePair<string, BaseEffect> ActiveEffect in
                BaseEffect.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects/Battle Map", SearchOption.TopDirectoryOnly), typeof(SkillEffect), new UnitEffectParams(GlobalContext, GlobalQuickLoadContext)))
            {
                DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

#if !WINDOWS_UAP
            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssembly(ActiveAssembly, typeof(SkillEffect), new UnitEffectParams(GlobalContext, GlobalQuickLoadContext)))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
#endif

#if !WINDOWS_UAP
            ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Battle Map", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssembly(ActiveAssembly, typeof(SkillEffect), new UnitEffectParams(GlobalContext, GlobalQuickLoadContext)))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
#endif
        #endif
        }

        protected virtual void LoadSkillRequirements()
        {
#if WINDOWS_UAP
            DicRequirement.Add(BaseSkillRequirement.OnCreatedRequirementName, new OnCreatedRequirement());
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Effects", SearchOption.AllDirectories))
            {
                foreach (KeyValuePair<string, BaseSkillRequirement> ActiveEntry in BaseSkillRequirement.LoadFromAssembly(ActiveAssembly, typeof(UnitSkillRequirement), GlobalContext))
                {
                    DicRequirement.Add(ActiveEntry.Key, ActiveEntry.Value);
                }
            }
#else
            DicRequirement.Add(BaseSkillRequirement.OnCreatedRequirementName, new OnCreatedRequirement());

            Dictionary<string, BaseSkillRequirement> DicRequirementCore =
                BaseSkillRequirement.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.TopDirectoryOnly), typeof(UnitSkillRequirement), GlobalContext);
            foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCore)
            {
                DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
            }
            Dictionary<string, BaseSkillRequirement> DicRequirementBattleMap =
                BaseSkillRequirement.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects/Battle Map", SearchOption.TopDirectoryOnly), typeof(UnitSkillRequirement), GlobalContext);
            foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementBattleMap)
            {
                DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
            }

#if !WINDOWS_UAP
            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                Dictionary<string, BaseSkillRequirement> DicRequirementCoreAssembly = BaseSkillRequirement.LoadFromAssembly(ActiveAssembly, typeof(UnitSkillRequirement), GlobalContext);
                foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCoreAssembly)
                {
                    DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }
#endif

#if !WINDOWS_UAP
            ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Battle Map", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                Dictionary<string, BaseSkillRequirement> DicRequirementBattleMapAssembly = BaseSkillRequirement.LoadFromAssembly(ActiveAssembly, typeof(UnitSkillRequirement), GlobalContext);
                foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementBattleMapAssembly)
                {
                    DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }
#endif
        #endif
        }

        protected virtual void LoadAutomaticSkillActivation()
        {
#if WINDOWS_UAP
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Effects", SearchOption.AllDirectories))
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveEntry in AutomaticSkillTargetType.LoadFromAssembly(ActiveAssembly, typeof(AutomaticSkillTargetType), GlobalContext))
                {
                    DicAutomaticSkillTarget.Add(ActiveEntry.Key, ActiveEntry.Value);
                }
            }
            foreach (KeyValuePair<string, AutomaticSkillTargetType> DefaultTarget in AutomaticSkillTargetType.LoadAllTargetTypes())
            {
                if (!DicAutomaticSkillTarget.ContainsKey(DefaultTarget.Key))
                {
                    DicAutomaticSkillTarget.Add(DefaultTarget.Key, DefaultTarget.Value);
                }
            }
#else
            foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in
                AutomaticSkillTargetType.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.TopDirectoryOnly), typeof(AutomaticSkillTargetType)))
            {
                DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
            }

#if !WINDOWS_UAP
            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in AutomaticSkillTargetType.LoadFromAssembly(ActiveAssembly, typeof(AutomaticSkillTargetType)))
                {
                    DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
                }
            }
#endif

            foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in
                AutomaticSkillTargetType.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects/Battle Map", SearchOption.TopDirectoryOnly), typeof(AutomaticSkillTargetType), GlobalContext))
            {
                DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
            }
#if !WINDOWS_UAP
            ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Battle Map", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in AutomaticSkillTargetType.LoadFromAssembly(ActiveAssembly, typeof(AutomaticSkillTargetType), GlobalContext))
                {
                    DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
                }
            }
#endif
        #endif
        }

        protected virtual void LoadManualSkillActivation()
        {
#if WINDOWS_UAP
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Effects", SearchOption.AllDirectories))
            {
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveEntry in ManualSkillTarget.LoadFromAssembly(ActiveAssembly))
                {
                    DicManualSkillTarget.Add(ActiveEntry.Key, ActiveEntry.Value);
                }
            }
#else
            foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in
                ManualSkillTarget.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects", SearchOption.TopDirectoryOnly)))
            {
                DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
            }
            foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in
                ManualSkillTarget.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Effects/Battle Map", SearchOption.TopDirectoryOnly)))
            {
                DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
            }

#if !WINDOWS_UAP
            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in ManualSkillTarget.LoadFromAssembly(ActiveAssembly))
                {
                    DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
                }
            }
#endif

#if !WINDOWS_UAP
            ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Battle Map", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in ManualSkillTarget.LoadFromAssembly(ActiveAssembly, this))
                {
                    DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
                }
            }
#endif
        #endif
        }

        protected virtual void LoadMutators()
        {
            /*foreach (KeyValuePair<string, Mutator> ActiveMuator in Mutator.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Mutators", SearchOption.TopDirectoryOnly)))
            {
                DicMutator.Add(ActiveMuator.Key, ActiveMuator.Value);
            }

            foreach (KeyValuePair<string, Mutator> ActiveMuator in Mutator.LoadFromAssemblyFiles(ReflectionHelper.GetPluginAssemblyFiles("Mutators/Battle Map", SearchOption.TopDirectoryOnly)))
            {
                DicMutator.Add(ActiveMuator.Key, ActiveMuator.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Mutators", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, Mutator> ActiveMuator in Mutator.LoadFromAssembly(ActiveAssembly))
                {
                    DicMutator.Add(ActiveMuator.Key, ActiveMuator.Value);
                }
            }

            ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Mutators/Battle Map", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, Mutator> ActiveMuator in Mutator.LoadFromAssembly(ActiveAssembly, this))
                {
                    DicMutator.Add(ActiveMuator.Key, ActiveMuator.Value);
                }
            }*/
        }
    }
}
