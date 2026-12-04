using System;
using System.Reflection;
using UnityEngine;

namespace BD2CutsceneViewer
{
    internal sealed class GameCutsceneBridge
    {
        private readonly MethodInfo show;
        private readonly MethodInfo factory;
        private readonly Type viewerType;
        private readonly Type callbackType;
        private readonly Type payloadType;
        private readonly FieldInfo payloadInt;
        private readonly FieldInfo resourceField;
        private readonly FieldInfo category;
        private readonly FieldInfo mode;
        private readonly FieldInfo costumeIdField;
        private readonly object costumeCategory;
        private readonly object movieMode;

        internal GameCutsceneBridge(Module module, MatchedMembers members)
        {
            show = (MethodInfo)module.ResolveMethod(members.Show.MetadataToken.ToInt32());
            viewerType = show.DeclaringType;
            if (!typeof(Component).IsAssignableFrom(viewerType))
                throw new InvalidOperationException("The matched viewer is not a Unity component.");

            var factoryDefinition = (MethodInfo)module.ResolveMethod(members.Factory.MetadataToken.ToInt32());
            factory = factoryDefinition.MakeGenericMethod(viewerType);
            callbackType = typeof(Action<>).MakeGenericType(viewerType);
            payloadType = show.GetParameters()[0].ParameterType;
            payloadInt = module.ResolveField(members.PayloadInt.MetadataToken.ToInt32());
            resourceField = module.ResolveField(members.Resource.MetadataToken.ToInt32());
            category = module.ResolveField(members.Category.MetadataToken.ToInt32());
            mode = module.ResolveField(members.Mode.MetadataToken.ToInt32());
            costumeIdField = module.ResolveField(members.CostumeId.MetadataToken.ToInt32());
            costumeCategory = Enum.Parse(category.FieldType, "Costume");
            movieMode = Enum.Parse(mode.FieldType, "Movie");
        }

        private Component FindActiveViewer()
        {
            foreach (var obj in Resources.FindObjectsOfTypeAll(viewerType))
            {
                if (obj is Component viewer && viewer && viewer.gameObject.activeInHierarchy)
                    return viewer;
            }
            return null;
        }

        internal Component CloseActiveViewerForRecording()
        {
            var viewer = FindActiveViewer();
            if (!viewer) return null;

            var close = viewerType.GetMethod("CloseUI", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            if (close == null) throw new MissingMethodException(viewerType.FullName, "CloseUI()");
            close.Invoke(viewer, null);
            return viewer;
        }

        internal void WithViewer(Action<Component> onReady)
        {
            var viewer = FindActiveViewer();
            if (viewer)
            {
                onReady(viewer);
                return;
            }
            var callback = Delegate.CreateDelegate(callbackType, onReady.Target, onReady.Method);
            factory.Invoke(null, new object[] { callback });
        }

        internal void Show(Component viewer, int costumeId)
        {
            var resource = Activator.CreateInstance(resourceField.FieldType);
            category.SetValue(resource, costumeCategory);
            mode.SetValue(resource, movieMode);
            costumeIdField.SetValue(resource, costumeId);

            var payload = Activator.CreateInstance(payloadType);
            payloadInt.SetValue(payload, 0);
            resourceField.SetValue(payload, resource);
            show.Invoke(viewer, new object[] { payload, false });
        }
    }
}
