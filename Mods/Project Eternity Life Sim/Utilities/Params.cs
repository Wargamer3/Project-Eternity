using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Collections.Concurrent;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.BattleMapScreen;
using Roslyn;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimBattleContext
    {
        public PlayerCharacter Self;
        public PlayerCharacter Opponent;
    }

    public class EffectActivationContext
    {
        public CharacterCapability ActivatedAction;
        public PlayerCharacter User;
        public PlayerCharacter Target;

        public EffectActivationContext()
        {
        }

        public EffectActivationContext(EffectActivationContext Clone)
        {
            ActivatedAction = Clone.ActivatedAction;
            User = Clone.User;
            Target = Clone.User;
        }
    }

    public class LifeSimCharacterParams
    {
        public readonly PlayerCharacter Owner;

        public readonly LifeSimBattleContext BattleContext;
        public readonly EffectActivationContext ActivationContext;

        public PlayerOverseer User;
        public LifeSimMap ActiveMap => CurrentMapInfo.MapMapContainer.ActiveMap;
        public NavMapGameManager RootMapContainer;
        public MapInfo CurrentMapInfo;
        public PhysicsManager Physics
        {
            get
            {
                if (RootMapContainer != null)
                {
                    return RootMapContainer.Physics;
                }

                if (CurrentMapInfo == null)
                {
                    return null;
                }

                if (CurrentMapInfo.Physics != null)
                {
                    return CurrentMapInfo.Physics;
                }

                LifeSimMap Grid;
                if (CurrentMapInfo.MapMapContainer == null)
                {
                    Grid = null;
                }
                else
                {
                    Grid = CurrentMapInfo.MapMapContainer.ActiveMap;
                }
                if (Grid == null)
                {
                    return null;
                }
                else
                {
                    return Grid.Physics;
                }
            }
        }

        public static readonly ConcurrentDictionary<string, LifeSimCharacterParams> DicParams;

        public static readonly Dictionary<string, AIBehavior> DicBehaviorPrototypeByName;
        public static readonly Dictionary<string, BaseEffect> DicEffect;
        public static readonly Dictionary<string, BaseSkillRequirement> DicRequirement;
        public static readonly Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;
        public static readonly Dictionary<string, ManualSkillTarget> DicManualSkillTarget;
        public static readonly Dictionary<string, Mutator> DicMutator;
        public static readonly Dictionary<string, ActionEffect> DicActionEffect;
        public static readonly Dictionary<string, UnlcokableItemType> DicUnlockableItemTypeByName;
        public static readonly Dictionary<string, UnlockRequirementEvaluator> DicRequirementByName;

        static LifeSimCharacterParams()
        {
            DicParams = new ConcurrentDictionary<string, LifeSimCharacterParams>();
            DicBehaviorPrototypeByName = new Dictionary<string, AIBehavior>();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicManualSkillTarget = new Dictionary<string, ManualSkillTarget>();
            DicMutator = new Dictionary<string, Mutator>();
            DicActionEffect = new Dictionary<string, ActionEffect>();
            DicUnlockableItemTypeByName = new Dictionary<string, UnlcokableItemType>();
            DicRequirementByName = new Dictionary<string, UnlockRequirementEvaluator>();
        }


        public LifeSimCharacterParams(PlayerCharacter Owner, NavMapGameManager RootMapContainer, MapInfo CurrentMapInfo)
        {
            this.Owner = Owner;
            this.RootMapContainer = RootMapContainer;
            this.CurrentMapInfo = CurrentMapInfo;

            BattleContext = new LifeSimBattleContext();
            ActivationContext = new EffectActivationContext();
        }

        public LifeSimCharacterParams(LifeSimCharacterParams Clone)
        {
            this.Owner = Clone.Owner;
            this.RootMapContainer = Clone.RootMapContainer;
            this.CurrentMapInfo = Clone.CurrentMapInfo;

            BattleContext = Clone.BattleContext;
            ActivationContext = new EffectActivationContext(Clone.ActivationContext);
        }

        public static void Init()
        {
            if (DicEffect.Count == 0)
            {
                LifeSimLoadScreen.Report("Loading behaviors");
                LoadBehavior();
                LifeSimLoadScreen.Report("Loading effects");
                LoadEffects();
                LifeSimLoadScreen.Report("Loading requirements");
                LoadSkillRequirements();
                LifeSimLoadScreen.Report("Loading skill targets");
                LoadAutomaticSkillActivation();
                LifeSimLoadScreen.Report("Loading manual targets");
                LoadManualSkillActivation();
                LifeSimLoadScreen.Report("Loading mutators");
                LoadMutators();
                LifeSimLoadScreen.Report("Loading actions");
                LoadActionEffect();
                LifeSimLoadScreen.Report("Loading traits");
                LoadTraitEffect();
                LifeSimLoadScreen.Report("Loading items");
                LoadUnlcokableItemTypes();
                LifeSimLoadScreen.Report("Loading unlocks");
                LoadUnlockRequirementEvaluators();
            }
        }

        protected static void LoadBehavior()
        {
            foreach (KeyValuePair<string, AIBehavior> ActiveEffect in AIBehavior.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimBehavior)))
            {
                DicBehaviorPrototypeByName.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AIBehavior> ActiveEffect in AIBehavior.LoadFromAssembly(ActiveAssembly, typeof(LifeSimBehavior)))
                {
                    DicBehaviorPrototypeByName.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadEffects()
        {
            foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimEffect)))
            {
                DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, BaseEffect> ActiveEffect in BaseEffect.LoadFromAssembly(ActiveAssembly, typeof(LifeSimEffect)))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadSkillRequirements()
        {
            Dictionary<string, BaseSkillRequirement> DicRequirementCore = BaseSkillRequirement.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(LifeSimRequirement));
            foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCore)
            {
                DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                Dictionary<string, BaseSkillRequirement> DicRequirementCoreAssembly = BaseSkillRequirement.LoadFromAssembly(ActiveAssembly, typeof(LifeSimRequirement));
                foreach (KeyValuePair<string, BaseSkillRequirement> ActiveRequirement in DicRequirementCoreAssembly)
                {
                    DicRequirement.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }
        }

        protected static void LoadAutomaticSkillActivation()
        {
            foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in AutomaticSkillTargetType.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"),
                typeof(LifeSimAutomaticTargetType)))
            {
                DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, AutomaticSkillTargetType> ActiveAutomaticSkill in AutomaticSkillTargetType.LoadFromAssembly(ActiveAssembly, typeof(LifeSimAutomaticTargetType)))
                {
                    DicAutomaticSkillTarget.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
                }
            }
        }

        protected static void LoadManualSkillActivation()
        {
            foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in ManualSkillTarget.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll")))
            {
                DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ManualSkillTarget> ActiveManualSkill in ManualSkillTarget.LoadFromAssembly(ActiveAssembly))
                {
                    DicManualSkillTarget.Add(ActiveManualSkill.Key, ActiveManualSkill.Value);
                }
            }
        }

        protected static void LoadMutators()
        {
            /*foreach (KeyValuePair<string, Mutator> ActiveAutomaticSkill in Mutator.LoadFromAssemblyFiles(Directory.GetFiles("Mutators/Life Sim", "*.dll"), this))
            {
                DicMutator.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Mutators/Life Sim", " *.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, Mutator> ActiveAutomaticSkill in Mutator.LoadFromAssembly(ActiveAssembly, this))
                {
                    DicMutator.Add(ActiveAutomaticSkill.Key, ActiveAutomaticSkill.Value);
                }
            }*/
        }

        protected static void LoadActionEffect()
        {
            foreach (KeyValuePair<string, ActionEffect> ActiveEffect in ActionEffect.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(ActionEffect)))
            {
                DicActionEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, ActionEffect> ActiveEffect in ActionEffect.LoadFromAssembly(ActiveAssembly, typeof(ActionEffect)))
                {
                    DicActionEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadTraitEffect()
        {
            foreach (KeyValuePair<string, TraitEffect> ActiveEffect in TraitEffect.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(TraitEffect)))
            {
                TraitEffect.Register(ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, TraitEffect> ActiveEffect in TraitEffect.LoadFromAssembly(ActiveAssembly, typeof(TraitEffect)))
                {
                    TraitEffect.Register(ActiveEffect.Value);
                }
            }
        }

        protected static void LoadUnlcokableItemTypes()
        {
            foreach (KeyValuePair<string, UnlcokableItemType> ActiveEffect in UnlcokableItemType.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"), typeof(UnlcokableItemType)))
            {
                DicUnlockableItemTypeByName.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, UnlcokableItemType> ActiveEffect in UnlcokableItemType.LoadFromAssembly(ActiveAssembly, typeof(UnlcokableItemType)))
                {
                    DicUnlockableItemTypeByName.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }

        protected static void LoadUnlockRequirementEvaluators()
        {
            foreach (KeyValuePair<string, UnlockRequirementEvaluator> ActiveEffect in UnlockRequirementEvaluator.LoadFromAssemblyFiles(Directory.GetFiles("Effects/Life Sim", "*.dll"),
                typeof(UnlockRequirementEvaluator)))
            {
                DicRequirementByName.Add(ActiveEffect.Key, ActiveEffect.Value);
            }

            List<Assembly> ListAssembly = RoslynWrapper.GetCompiledAssembliesFromFolder("Effects/Life Sim", "*.csx", SearchOption.TopDirectoryOnly);
            foreach (Assembly ActiveAssembly in ListAssembly)
            {
                foreach (KeyValuePair<string, UnlockRequirementEvaluator> ActiveEffect in UnlockRequirementEvaluator.LoadFromAssembly(ActiveAssembly, typeof(LifeSimEffect)))
                {
                    DicRequirementByName.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }
        }
    }
}
