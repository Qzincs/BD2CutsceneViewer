using System;
using System.Reflection;

namespace BD2CutsceneViewer
{
    internal class GameCompatibility
    {
        internal const string IncompatibleVersionMessage =
            "Incompatible game version. Check for a plugin update on GitHub.\n" +
            "https://github.com/Qzincs/BD2CutsceneViewer/releases";

        internal static MethodInfo ShowMethod { get; private set; }

        private static bool HasWritableField(Type owner, string name, Type expectedType)
        {
            FieldInfo field = owner.GetField(name, BindingFlags.Public | BindingFlags.Instance);

            return field != null && !field.IsInitOnly && field.FieldType == expectedType;
        }

        private static bool HasEnumValue(Type type, string name, long expectedValue)
        {
            return type != null
                && type.IsEnum
                && Enum.IsDefined(type, name)
                && Convert.ToInt64(Enum.Parse(type, name)) == expectedValue;
        }

        private static bool HasViewerFactory(Type factoryType, Type viewerType)
        {
            if (factoryType == null || viewerType == null)
                return false;

            foreach (MethodInfo method in factoryType.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (method.Name != "ὭὤὠὫὧὭὬὠὡὪὣ" || !method.IsGenericMethodDefinition
                    || method.ReturnType != typeof(void))
                    continue;

                Type[] genericArgs = method.GetGenericArguments();
                ParameterInfo[] parameters = method.GetParameters();
                if (genericArgs.Length != 1 || parameters.Length != 1)
                    continue;

                Type expectedCallback = typeof(Action<>).MakeGenericType(genericArgs[0]);
                if (parameters[0].ParameterType != expectedCallback)
                    continue;

                try
                {
                    method.MakeGenericMethod(viewerType);
                    return true;
                }
                catch (ArgumentException)
                {
                    // This overload's generic constraints exclude the viewer type.
                    continue;
                }
            }
            return false;
        }

        internal static bool Check()
        {
            Assembly gameAssembly = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == "Assembly-CSharp")
                {
                    gameAssembly = assembly;
                    break;
                }
            }
            if (gameAssembly == null)
                return false;

            Type viewerType = gameAssembly.GetType("CutsceneViewerUI", false);
            Type payloadType = gameAssembly.GetType("ὩὢὡὦὠὪὤὯὢὩὭ", false);
            Type resourceType = gameAssembly.GetType("ὫὢὪὬὩὩὦὨὤὢὨ", false);
            if (viewerType == null || payloadType == null || resourceType == null)
                return false;

            Type factoryType = gameAssembly.GetType("ὡὮὯὫὯὪὦὠὯὭὢ", false);
            if (!HasViewerFactory(factoryType, viewerType))
                return false;

            Type categoryType = gameAssembly.GetType("ὯὦὢὭὢὠὢὢὨὡὦ", false);
            Type modeType = gameAssembly.GetType("ὨὩὤὮὮὩὢὢὩὣὫ", false);

            if (!HasWritableField(payloadType, "ὮὧὨὨὬὮὫὪὨὥὭ", typeof(int))
                || !HasWritableField(payloadType, "ὩὧὦὥὡὨὥὪὦὮὫ", resourceType))
                return false;

            if (!HasWritableField(resourceType, "ὯὬὣὯὥὯὢὮὥὨὭ", categoryType)
                || !HasWritableField(resourceType, "ὪὮὨὥὨὥὦὦὮὣὧ", modeType)
                || !HasWritableField(resourceType, "ὮὢὩὦὬὦὫὤὠὩὢ", typeof(int)))
                return false;

            if (!HasEnumValue(categoryType, "Costume", 11)
                || !HasEnumValue(modeType, "Movie", 1))
                return false;

            ConstructorInfo payloadConstructor = payloadType.GetConstructor(Type.EmptyTypes);
            ConstructorInfo resourceConstructor = resourceType.GetConstructor(Type.EmptyTypes);
            if (payloadConstructor == null || resourceConstructor == null)
                return false;

            ShowMethod = viewerType.GetMethod("Show",
                BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: new[] { payloadType, typeof(bool) },
                modifiers: null);

            return ShowMethod != null;
        }
    }
}
