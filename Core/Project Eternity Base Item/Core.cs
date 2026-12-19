using System;
using System.IO;
using System.Reflection;
#if !WINDOWS_UAP
using System.Runtime.Loader;
#endif
using System.Collections.Generic;

namespace ProjectEternity.Core
{
    public static class Operators
    {
        public enum LogicOperators : byte { Equal, NotEqual, Greater, GreaterOrEqual, Lower, LowerOrEqual };

        public enum SignOperators : byte { Equal, PlusEqual, MinusEqual, DividedEqual, MultiplicatedEqual, ModuloEqual };

        public enum NumberTypes : byte { Absolute = 0, Relative = 1 };

        public static bool CompareValue(LogicOperators Operator, int Value1, int Value2)
        {
            switch (Operator)
            {
                case LogicOperators.Equal:
                    if (Value1 == Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }


                case LogicOperators.Greater:
                    if (Value1 > Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }


                case LogicOperators.GreaterOrEqual:
                    if (Value1 >= Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }


                case LogicOperators.Lower:
                    if (Value1 < Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }


                case LogicOperators.LowerOrEqual:
                    if (Value1 <= Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }


                case LogicOperators.NotEqual:
                    if (Value1 != Value2)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
            }


            return false;
        }
    }

    public static class RandomHelper
    {
        [ThreadStatic]
        private static Random ThreadRandom;

        public static Random SetThreadRandom(Random TrialRandom)
        {
            Random PreviousRandom = ThreadRandom;
            ThreadRandom = TrialRandom;
            return PreviousRandom;
        }

        private static Random GetRandom()
        {
            if (ThreadRandom == null)
            {
                ThreadRandom = new Random();
            }

            return ThreadRandom;
        }

        /// <summary>
        /// Return a number equal or greater than 0 and lower but not equeal than MaxValue
        /// </summary>
        /// <param name="MaxValue"></param>
        /// <returns></returns>
        public static int Next(int MaxValue)
        {
            return GetRandom().Next(MaxValue);
        }

        public static double NextDouble()
        {
            return GetRandom().NextDouble();
        }

        /// <summary>
        /// Check if you pass a random check.
        /// </summary>
        /// <param name="ChanceToActivate">% of chance to activate</param>
        /// <returns>Returns true if the activation check passed</returns>
        public static bool RandomActivationCheck(int ChanceToActivate)
        {
            if (ChanceToActivate <= 0)
            {
                return false;
            }
            else if (ChanceToActivate >= 100)
            {
                return true;
            }
            else
            {
                float Precision = Next(100) + 1;

                if (Precision <= ChanceToActivate)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public abstract class Holder<T>
    {
        public abstract KeyValuePair<string, List<T>> GetNameAndContent(params object[] args);
    }

    public static class ReflectionHelper
    {
        private static readonly object ResolverGate;
        private static bool ResolverReady;
        private static Dictionary<string, string> PluginAssemblyPaths;
        private static readonly List<Assembly> ListCorePluginAssemblies;

        static ReflectionHelper()
        {
            ResolverGate = new object();
            ListCorePluginAssemblies = new List<Assembly>();
        }


        /// <summary>
        /// Loads a plugin DLL through the platform's shared application assembly context.
        /// </summary>
        /// <param name="AssemblyPath"></param>
        /// <returns></returns>
        public static Assembly LoadPluginAssembly(string AssemblyPath)
        {
#if WINDOWS_UAP
            return Assembly.Load(new AssemblyName(Path.GetFileNameWithoutExtension(AssemblyPath)));
#else
            EnsurePluginResolver();
            string FullPath = Path.GetFullPath(AssemblyPath);
            try
            {
                // LoadFile uses a separate context, so a plugin and the game end up with two copies of the same type.
                return AssemblyLoadContext.Default.LoadFromAssemblyPath(FullPath);
            }
            catch (BadImageFormatException)
            {
                return null;
            }
            catch (Exception LoadError)
            {
                bool AlreadyLoaded = LoadError is FileLoadException || (LoadError is InvalidOperationException && LoadError.Message.IndexOf("already loaded", StringComparison.OrdinalIgnoreCase) >= 0);

                if (!AlreadyLoaded)
                {
                    throw;
                }

                string AssemblyFileName = Path.GetFileNameWithoutExtension(FullPath);
                Assembly[] ArrayLoadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int A = 0; A < ArrayLoadedAssemblies.Length; A++)
                {
                    if (ArrayLoadedAssemblies[A].GetName().Name == AssemblyFileName)
                    {
                        return ArrayLoadedAssemblies[A];
                    }
                }

                throw;
            }
#endif
        }

#if !WINDOWS_UAP
        private static void EnsurePluginResolver()
        {
            if (ResolverReady)
            {
                return;
            }

            lock (ResolverGate)
            {
                if (ResolverReady)
                {
                    return;
                }

                AssemblyLoadContext.Default.Resolving += ResolvePluginDependency;
                ResolverReady = true;
            }
        }

        private static Assembly ResolvePluginDependency(AssemblyLoadContext Context, AssemblyName Name)
        {
            if (Name.Name == null)
            {
                return null;
            }

            string AssemblyPath = FindPluginAssembly(Name.Name);
            if (AssemblyPath == null)
            {
                return null;
            }

            try
            {
                return Context.LoadFromAssemblyPath(AssemblyPath);
            }
            catch (FileLoadException)
            {
                return FindLoadedAssembly(Name.Name);
            }
            catch (BadImageFormatException)
            {
                return null;
            }
        }

        private static Assembly FindLoadedAssembly(string AssemblyName)
        {
            Assembly[] ArrayLoadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int A = 0; A < ArrayLoadedAssemblies.Length; A++)
            {
                if (ArrayLoadedAssemblies[A].GetName().Name == AssemblyName)
                {
                    return ArrayLoadedAssemblies[A];
                }
            }

            return null;
        }

        private static string FindPluginAssembly(string AssemblyName)
        {
            Dictionary<string, string> DicPaths = PluginAssemblyPaths;
            if (DicPaths == null)
            {
                DicPaths = IndexPluginAssemblies();
            }

            string AssemblyPath;
            if (!DicPaths.TryGetValue(AssemblyName, out AssemblyPath))
            {
                return null;
            }

            return AssemblyPath;
        }

        private static Dictionary<string, string> IndexPluginAssemblies()
        {
            lock (ResolverGate)
            {
                if (PluginAssemblyPaths != null)
                {
                    return PluginAssemblyPaths;
                }

                Dictionary<string, string> DicPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string BaseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                string[] ArrayFiles = Directory.GetFiles(BaseDir, "*.dll", SearchOption.AllDirectories);
                for (int F = 0; F < ArrayFiles.Length; F++)
                {
                    string Name = Path.GetFileNameWithoutExtension(ArrayFiles[F]);
                    string Existing;
                    if (!DicPaths.TryGetValue(Name, out Existing))
                    {
                        DicPaths[Name] = ArrayFiles[F];
                        continue;
                    }

                    bool ExistingAtRoot = string.Equals(Path.GetDirectoryName(Existing), BaseDir, StringComparison.OrdinalIgnoreCase);
                    bool CandidateAtRoot = string.Equals(Path.GetDirectoryName(ArrayFiles[F]), BaseDir, StringComparison.OrdinalIgnoreCase);
                    if (ExistingAtRoot && !CandidateAtRoot)
                    {
                        DicPaths[Name] = ArrayFiles[F];
                    }
                    else if (CandidateAtRoot == ExistingAtRoot && ArrayFiles[F].Length < Existing.Length)
                    {
                        DicPaths[Name] = ArrayFiles[F];
                    }
                }

                PluginAssemblyPaths = DicPaths;
                return DicPaths;
            }
        }

#endif
        public static void RegisterCorePluginAssembly(Assembly PluginAssembly)
        {
            if (!ListCorePluginAssemblies.Contains(PluginAssembly))
            {
                ListCorePluginAssemblies.Add(PluginAssembly);
            }
        }

        public static string[] GetPluginAssemblyFiles(string FolderPath, SearchOption SearchOption)
        {
#if WINDOWS_UAP
            string AssemblyDirectory = Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, FolderPath);
            if (!Directory.Exists(AssemblyDirectory))
            {
                return Array.Empty<string>();
            }
            return Directory.GetFiles(AssemblyDirectory, "*.dll", SearchOption);
#else
            if (!Directory.Exists(FolderPath))
            {
                return Array.Empty<string>();
            }
            return Directory.GetFiles(FolderPath, "*.dll", SearchOption);
#endif
        }

        public static List<Assembly> GetPluginAssemblies(string FolderPath, SearchOption SearchOption)
        {
            List<Assembly> ListPluginAssemblies = new List<Assembly>();
            HashSet<Assembly> SeenAssemblies = new HashSet<Assembly>();
            foreach (string AssemblyPath in GetPluginAssemblyFiles(FolderPath, SearchOption))
            {
                Assembly PluginAssembly = LoadPluginAssembly(AssemblyPath);
                if (TrackPluginAssembly(SeenAssemblies, PluginAssembly))
                {
                    ListPluginAssemblies.Add(PluginAssembly);
                }
            }
#if WINDOWS_UAP
            foreach (Assembly CorePluginAssembly in ListCorePluginAssemblies)
            {
                if (TrackPluginAssembly(SeenAssemblies, CorePluginAssembly))
                {
                    ListPluginAssemblies.Add(CorePluginAssembly);
                }
            }
#endif
            return ListPluginAssemblies;
        }

        public static bool TrackPluginAssembly(HashSet<Assembly> SeenAssemblies, Assembly ActiveAssembly)
        {
            if (ActiveAssembly == null)
            {
                return false;
            }

            return SeenAssemblies.Add(ActiveAssembly);
        }

        public static void ForEachUnseenAssembly(HashSet<Assembly> SeenAssemblies, Action<Assembly> VisitAssembly)
        {
#if WINDOWS_UAP
            foreach (Assembly CorePluginAssembly in ListCorePluginAssemblies)
            {
                if (SeenAssemblies.Add(CorePluginAssembly))
                {
                    VisitAssembly(CorePluginAssembly);
                }
            }
#else
            Assembly[] ArrayLoadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int A = 0; A < ArrayLoadedAssemblies.Length; A++)
            {
                Assembly ActiveAssembly = ArrayLoadedAssemblies[A];
                if (ActiveAssembly == null || ActiveAssembly.IsDynamic)
                {
                    continue;
                }

                // Mod and External assemblies are already loaded because the game references them.
                // Their types take constructor arguments and are created by their own factories.
                // This pass only picks up plugins compiled into Core, such as Change Attack Speed.
                string Location;
                try
                {
                    Location = ActiveAssembly.Location;
                }
                catch (NotSupportedException)
                {
                    continue;
                }

                if (Location.IndexOf("\\Core\\", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (!SeenAssemblies.Add(ActiveAssembly))
                {
                    continue;
                }

                try
                {
                    VisitAssembly(ActiveAssembly);
                }
                catch (ReflectionTypeLoadException)
                {
                }
                catch (Exception)
                {
                    if (Location.IndexOf("\\Project Eternity\\bin\\", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        throw;
                    }
                }
            }
#endif
        }

        private static bool HasConstructorForArgs(Type ActiveType, object[] Args)
        {
            foreach (ConstructorInfo ActiveConstructor in ActiveType.GetConstructors())
            {
                ParameterInfo[] ArrayParameter = ActiveConstructor.GetParameters();
                bool AcceptsArgs = ArrayParameter.Length == Args.Length;
                for (int P = 0; P < ArrayParameter.Length && AcceptsArgs; P++)
                {
                    if (Args[P] == null)
                    {
                        AcceptsArgs = !ArrayParameter[P].ParameterType.IsValueType;
                    }
                    else
                    {
                        AcceptsArgs = ArrayParameter[P].ParameterType.IsInstanceOfType(Args[P]);
                    }
                }

                if (AcceptsArgs)
                {
                    return true;
                }
            }

            return false;
        }

        public static List<T> GetObjectsFromBaseTypes<T>(Type TypeOfT, Type[] ArrayTypes, params object[] Args)
        {
            List<T> ListObject = new List<T>();
            foreach (Type ActiveType in ArrayTypes)
            {
                if (ActiveType.IsAbstract || !ActiveType.IsVisible)
                {
                    continue;
                }


                Type ObjectType = ActiveType.BaseType;
                bool InstanceIsBaseObject = false;
                while (ObjectType != null && !InstanceIsBaseObject)
                {
                    if (ObjectType == TypeOfT)
                    {
                        InstanceIsBaseObject = true;
                    }


                    ObjectType = ObjectType.BaseType;
                }


                if (InstanceIsBaseObject)
                {
                    if (HasConstructorForArgs(ActiveType, Args))
                    {
                        ListObject.Add((T)Activator.CreateInstance(ActiveType, Args));
                    }
                }
            }

            return ListObject;
        }
        public static List<T> GetObjectsFromBaseInterface<T>(Type TypeOfT, Type[] ArrayTypes, params object[] Args)
        {
            List<T> ListObject = new List<T>();
            foreach (Type ActiveType in ArrayTypes)
            {
                if (ActiveType.IsAbstract)
                {
                    continue;
                }


                foreach (Type ActiveInterface in ActiveType.GetInterfaces())
                {
                    Type ObjectType = ActiveInterface;
                    bool InstanceIsBaseObject = false;
                    while (ObjectType != null && !InstanceIsBaseObject)
                    {
                        if (ObjectType == TypeOfT)
                        {
                            InstanceIsBaseObject = true;
                        }


                        ObjectType = ObjectType.BaseType;
                    }


                    if (InstanceIsBaseObject)
                    {
                        if (HasConstructorForArgs(ActiveType, Args))
                        {
                            ListObject.Add((T)Activator.CreateInstance(ActiveType, Args));
                        }
                    }
                }
            }

            return ListObject;
        }

        public static List<T> GetObjectsFromTypes<T>(Type TypeOfT, Type[] ArrayTypes, params object[] Args)
        {
            List<T> ListObject = new List<T>();
            foreach (Type ActiveType in ArrayTypes)
            {
                if (ActiveType.IsAbstract)
                {
                    continue;
                }

                Type ObjectType = ActiveType.BaseType;

                if (ObjectType == TypeOfT)
                {
                    if (HasConstructorForArgs(ActiveType, Args))
                    {
                        ListObject.Add((T)Activator.CreateInstance(ActiveType, Args));
                    }
                }
            }
            return ListObject;
        }

        public static List<T> GetNestedTypes<T>(Type HolderType, params object[] Args)
        {
            return GetObjectsFromBaseTypes<T>(typeof(T), HolderType.GetNestedTypes(), Args);
        }

        public static Dictionary<string, List<T>> GetContentByName<T>(string[] ArrayFilePath, params object[] Args)
        {
            return GetContentByName<T>(typeof(Holder<T>), ArrayFilePath, Args);
        }

        public static Dictionary<string, List<T>> GetContentByName<T>(Type TypeOfHolder, string[] ArrayFilePath, params object[] Args)
        {
            Dictionary<string, List<T>> DicGetContentByName = new Dictionary<string, List<T>>();
            HashSet<Assembly> SeenAssemblies = new HashSet<Assembly>();
            List<Assembly> ListContentAssemblies = new List<Assembly>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                ListContentAssemblies.Add(LoadPluginAssembly(ArrayFilePath[F]));
            }
#if WINDOWS_UAP
            ListContentAssemblies.AddRange(ListCorePluginAssemblies);
#endif

            foreach (Assembly ActiveAssembly in ListContentAssemblies)
            {
                if (!TrackPluginAssembly(SeenAssemblies, ActiveAssembly))
                {
                    continue;
                }

                List<Holder<T>> ListHolder = GetObjectsFromBaseTypes<Holder<T>>(TypeOfHolder, ActiveAssembly.GetTypes());

                foreach (Holder<T> NewHolder in ListHolder)
                {
                    KeyValuePair<string, List<T>> ContentByName = NewHolder.GetNameAndContent(Args);

                    if (!DicGetContentByName.ContainsKey(ContentByName.Key))
                    {
                        DicGetContentByName.Add(ContentByName.Key, ContentByName.Value);
                    }
                    else
                    {
                        DicGetContentByName[ContentByName.Key].AddRange(ContentByName.Value);
                    }
                }
            }

            return DicGetContentByName;
        }
    }
}
