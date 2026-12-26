using System;
using System.Reflection;
using Native;

namespace Presentation.V3
{
    /// <summary>
    /// Standalone-safe zero-GC cached delegate bridge for optional local SpikeNativeBridge side-controller
    /// and bot-training hooks. Guarantees 100% clean standalone compilation on origin/visual-rebuild-v3
    /// while binding automatically at runtime when local SpikeNativeBridge extensions are present.
    /// </summary>
    public static class V3NativeSideControllerCompat
    {
        public const int ModePlayer = 1;
        public const int ModeBotRule = 2;
        public const int ModeBotTrain = 3;

        private static bool sInitialized;
        private static Func<int> sGetLeftCtrl;
        private static Func<int> sGetRightCtrl;
        private static Func<bool> sGetIsCustomMode;
        private static Func<int> sGetActiveHumanEntityId;
        private static Func<bool> sHasActiveHuman;
        private static Func<int, int, bool> sTrySetSideControllers;
        private static Func<string, bool> sTrySetVectorText;
        private static Func<string> sGetVectorText;
        private static Func<byte[], bool> sTryLoadAiModel;
        private static Func<bool> sGetHasLoadedModel;
        private static Func<string> sGetAiModelStatus;
        private static EventInfo sSideControllersChangedEvent;

        private static void EnsureBound()
        {
            if (sInitialized) return;
            sInitialized = true;

            Type t = typeof(SpikeNativeBridge);
            const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static;

            sGetLeftCtrl = BindPropGetter<int>(t, "LeftSideController", Flags);
            sGetRightCtrl = BindPropGetter<int>(t, "RightSideController", Flags);
            sGetIsCustomMode = BindPropGetter<bool>(t, "IsCustomSideControllerMode", Flags);
            sGetActiveHumanEntityId = BindPropGetter<int>(t, "ActiveHumanEntityId", Flags);
            sGetHasLoadedModel = BindPropGetter<bool>(t, "HasLoadedCustomAiModel", Flags);

            sHasActiveHuman = BindMethod<Func<bool>>(t, "HasActiveHumanController", Flags);
            sTrySetSideControllers = BindMethod<Func<int, int, bool>>(t, "TrySetSideControllers", Flags);
            sTrySetVectorText = BindMethod<Func<string, bool>>(t, "TrySetBotTrainingVectorText", Flags);
            sGetVectorText = BindMethod<Func<string>>(t, "GetBotTrainingVectorText", Flags);
            sTryLoadAiModel = BindMethod<Func<byte[], bool>>(t, "TryLoadAiModelFromMemory", Flags);
            sGetAiModelStatus = BindMethod<Func<string>>(t, "GetAiModelStatus", Flags);

            sSideControllersChangedEvent = t.GetEvent("OnSideControllersChanged", Flags);
        }

        private static Func<T> BindPropGetter<T>(Type type, string propName, BindingFlags flags)
        {
            PropertyInfo pi = type.GetProperty(propName, flags);
            if (pi == null || pi.GetGetMethod() == null || pi.PropertyType != typeof(T)) return null;
            return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), pi.GetGetMethod(), false);
        }

        private static TDel BindMethod<TDel>(Type type, string methodName, BindingFlags flags) where TDel : Delegate
        {
            MethodInfo mi = type.GetMethod(methodName, flags);
            if (mi == null) return null;
            return (TDel)Delegate.CreateDelegate(typeof(TDel), mi, false);
        }

        public static int LeftSideController
        {
            get { EnsureBound(); return sGetLeftCtrl != null ? sGetLeftCtrl() : ModePlayer; }
        }

        public static int RightSideController
        {
            get { EnsureBound(); return sGetRightCtrl != null ? sGetRightCtrl() : ModeBotRule; }
        }

        public static bool IsCustomSideControllerMode
        {
            get { EnsureBound(); return sGetIsCustomMode != null && sGetIsCustomMode(); }
        }

        public static int ActiveHumanEntityId
        {
            get { EnsureBound(); return sGetActiveHumanEntityId != null ? sGetActiveHumanEntityId() : 0; }
        }

        public static bool HasActiveHumanController()
        {
            EnsureBound();
            return sHasActiveHuman != null ? sHasActiveHuman() : true;
        }

        public static bool TrySetSideControllers(int leftController, int rightController)
        {
            EnsureBound();
            return sTrySetSideControllers != null && sTrySetSideControllers(leftController, rightController);
        }

        public static bool TrySetBotTrainingVectorText(string vectorText)
        {
            EnsureBound();
            return sTrySetVectorText != null && sTrySetVectorText(vectorText);
        }

        public static string GetBotTrainingVectorText()
        {
            EnsureBound();
            return sGetVectorText != null ? sGetVectorText() : string.Empty;
        }

        public static bool TryLoadAiModelFromMemory(byte[] data)
        {
            EnsureBound();
            return sTryLoadAiModel != null && sTryLoadAiModel(data);
        }

        public static bool HasLoadedCustomAiModel
        {
            get { EnsureBound(); return sGetHasLoadedModel != null && sGetHasLoadedModel(); }
        }

        public static string GetAiModelStatus()
        {
            EnsureBound();
            return sGetAiModelStatus != null ? sGetAiModelStatus() : "RULE AI";
        }

        public static void SubscribeSideControllersChanged(Action<int, int> handler)
        {
            if (handler == null) return;
            EnsureBound();
            sSideControllersChangedEvent?.AddEventHandler(null, handler);
        }

        public static void UnsubscribeSideControllersChanged(Action<int, int> handler)
        {
            if (handler == null) return;
            EnsureBound();
            sSideControllersChangedEvent?.RemoveEventHandler(null, handler);
        }
    }
}
