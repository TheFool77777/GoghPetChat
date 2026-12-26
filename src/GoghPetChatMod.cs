using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppProject.HomeScene.RoomMultiScene;
using Il2CppProject.HomeScene.RoomMultiScene.MultiRoomSubAvatarNameplateObject;
using Il2CppProject.HomeScene.RoomMultiScene.MyMissionPlateObject;
using Il2CppProject.HomeScene.RoomMultiScene.MyMissionUIObject.MyMissionButtonObject;
using Il2CppProject.HomeScene.RoomMultiScene.MyMissionUIObject.MyMissionInputFieldObject;
using Il2CppProject.HomeScene.RoomMultiScene.MyMissionUIObject.Variables;
using Il2CppProject.HomeScene.RoomMultiScene.Variables;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionAvatarFrameObject;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionEmoteBalloonObject;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionEmoteButtonObject;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionSettingsButtonObject;
using Il2CppProject.HomeScene.RoomScene.SubAvatarObject;
using Il2CppTanitakaTech.StateVariable;
using Il2CppTanitakaTech.StateVariable.VariableCollection;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(GoghPetChat.GoghPetChatMod), "GoghPetChat", "1.0.1", "yakou")]
[assembly: MelonGame("gogh Japan", "gogh")]

namespace GoghPetChat
{
    public sealed class GoghPetChatMod : MelonMod
    {
        internal static MelonLogger.Instance Log;

        // Room-level MyMission state & network sync (kept alive while DesktopCompanion is open)
        internal static IVariableSetter<CurrentMyMission> CurrentMyMissionSetter;
        internal static IVariableSetter<InputtingMyMission> InputtingMyMissionSetter;
        internal static IMyRoomMultiUserProfileSynchronizer ProfileSynchronizer;
        internal static MyRoomMultiUserProfileSynchronizer ConcreteProfileSynchronizer;
        internal static MyMissionPlateObjectView LocalMissionPlateView;
        internal static string CachedLocalMission = "";
        internal static string CachedLocalNickname = "";

        // Roommate fallback cache from MultiRoomSubAvatarNameplateObject
        internal sealed class CachedRoommateInfo
        {
            public string Name = "";
            public string Mission = "";
            public bool IsFocus;
            public MultiRoomSubAvatarNameplateObjectView View;
        }
        internal static readonly Dictionary<ulong, CachedRoommateInfo> RoommateCache = new();

        // Active DesktopCompanion scene state
        internal static DesktopCompanionAvatarFrameObjectView ActiveFrameView;
        internal static DesktopCompanionEmoteBalloonObjectView ActiveEmoteBalloonView;
        internal static DesktopCompanionEmoteConfig ActiveEmoteConfig;
        internal static DesktopCompanionSubAvatarRenderer ActiveSubAvatarRenderer;
        internal static DesktopCompanionSettingsButtonObjectView ActiveSettingsButtonView;
        internal static DesktopCompanionEmoteButtonObjectView ActiveEmoteButtonView;
        internal static TMP_FontAsset CachedGameFont;
        internal static Sprite CachedFocusFlameSprite;
        internal static Color CachedFocusFlameColor = Color.white;

        internal static CompanionHeadPlates HeadPlates;
        internal static CompanionMissionEditor MissionEditor;
        internal static CompanionMenuPlacement MenuPlacement;
        internal static CompanionStripRescue StripRescue;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            int applied = 0;
            int total = 0;

            void Apply(Type targetType, string methodName, Type[] paramTypes, string prefixName, string postfixName)
            {
                total++;
                try
                {
                    MethodInfo target = paramTypes != null
                        ? AccessTools.Method(targetType, methodName, paramTypes)
                        : AccessTools.Method(targetType, methodName);
                    if (target == null)
                    {
                        Log.Warning($"Target method not found: {targetType.Name}.{methodName}");
                        return;
                    }
                    HarmonyMethod prefix = prefixName != null ? new HarmonyMethod(typeof(Patches), prefixName) : null;
                    HarmonyMethod postfix = postfixName != null ? new HarmonyMethod(typeof(Patches), postfixName) : null;
                    HarmonyInstance.Patch(target, prefix: prefix, postfix: postfix);
                    applied++;
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to patch {targetType.Name}.{methodName}: {ex.Message}");
                }
            }

            // Room MyMission hooks (strictly heap-class methods with zero struct parameters)
            Apply(typeof(MyMissionInputFieldObjectPresenter), nameof(MyMissionInputFieldObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.MyMissionInputPresenter_StartLifeCycle_Postfix));
            Apply(typeof(MyMissionButtonObjectPresenter), nameof(MyMissionButtonObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.MyMissionButtonPresenter_StartLifeCycle_Postfix));
            Apply(typeof(MyMissionPlateObjectPresenter), nameof(MyMissionPlateObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.MyMissionPlatePresenter_StartLifeCycle_Postfix));
            Apply(typeof(MyMissionPlateObjectView), nameof(MyMissionPlateObjectView.UpdateMyMissionText),
                new[] { typeof(string) }, null, nameof(Patches.MyMissionPlateView_UpdateText_Postfix));

            // Roommate nameplate hooks (fallback cache + font/flame sprite capture)
            Apply(typeof(MultiRoomSubAvatarNameplateObjectPresenter), nameof(MultiRoomSubAvatarNameplateObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.RoommateNameplatePresenter_StartLifeCycle_Postfix));
            Apply(typeof(MultiRoomSubAvatarNameplateObjectView), nameof(MultiRoomSubAvatarNameplateObjectView.SetDisplayName),
                new[] { typeof(string) }, null, nameof(Patches.RoommateNameplateView_SetName_Postfix));
            Apply(typeof(MultiRoomSubAvatarNameplateObjectView), nameof(MultiRoomSubAvatarNameplateObjectView.UpdateMyMissionText),
                new[] { typeof(string) }, null, nameof(Patches.RoommateNameplateView_UpdateMission_Postfix));
            Apply(typeof(MultiRoomSubAvatarNameplateObjectView), nameof(MultiRoomSubAvatarNameplateObjectView.UpdateFocusIconVisible),
                new[] { typeof(bool) }, null, nameof(Patches.RoommateNameplateView_UpdateFocus_Postfix));

            // DesktopCompanion hooks (all zero-arg Presenter.StartLifeCycle / OnDestroy / Sync)
            Apply(typeof(DesktopCompanionAvatarFrameObjectPresenter), nameof(DesktopCompanionAvatarFrameObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.CompanionFramePresenter_StartLifeCycle_Postfix));
            Apply(typeof(DesktopCompanionAvatarFrameObjectView), nameof(DesktopCompanionAvatarFrameObjectView.OnDestroy),
                Type.EmptyTypes, nameof(Patches.CompanionFrameView_OnDestroy_Prefix), null);
            Apply(typeof(DesktopCompanionEmoteBalloonObjectPresenter), nameof(DesktopCompanionEmoteBalloonObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.CompanionEmoteBalloonPresenter_StartLifeCycle_Postfix));
            Apply(typeof(DesktopCompanionSubAvatarRenderer), nameof(DesktopCompanionSubAvatarRenderer.Sync),
                Type.EmptyTypes, null, nameof(Patches.CompanionSubAvatarRenderer_Sync_Postfix));
            Apply(typeof(DesktopCompanionSettingsButtonObjectPresenter), nameof(DesktopCompanionSettingsButtonObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.CompanionSettingsButtonPresenter_StartLifeCycle_Postfix));
            Apply(typeof(DesktopCompanionEmoteButtonObjectPresenter), nameof(DesktopCompanionEmoteButtonObjectPresenter.StartLifeCycle),
                Type.EmptyTypes, null, nameof(Patches.CompanionEmoteButtonPresenter_StartLifeCycle_Postfix));

            Log.Msg($"GoghPetChat v1.0.1 by yakou loaded ({applied}/{total} patches applied).");
        }

        public override void OnLateUpdate()
        {
            if (ActiveFrameView == null)
                return;

            try
            {
                if (!ActiveFrameView.isActiveAndEnabled)
                    return;

                EnsureCompanionComponents();
                // First, so bubbles follow the corrected roommate positions in the same frame
                StripRescue?.Tick();
                // Order matters: editor places itself over the head, plates avoid it, menu flips above both
                MissionEditor?.Tick();
                HeadPlates?.Tick();
                MenuPlacement?.Tick(HeadPlates != null ? HeadPlates.SelfTopScreenY : float.NaN);
            }
            catch (Exception ex)
            {
                Log.Warning($"OnLateUpdate error: {ex.Message}");
            }
        }

        internal static void EnsureCompanionComponents()
        {
            if (ActiveFrameView == null || ActiveFrameView._canvas == null)
                return;

            EnsureGameFont();

            if (HeadPlates == null)
                HeadPlates = new CompanionHeadPlates(ActiveFrameView);

            if (MissionEditor == null)
                MissionEditor = new CompanionMissionEditor(ActiveFrameView);

            if (MenuPlacement == null)
                MenuPlacement = new CompanionMenuPlacement(ActiveFrameView);

            if (StripRescue == null)
                StripRescue = new CompanionStripRescue(ActiveFrameView);

            MissionEditor.EnsureToolbarButton();
        }

        internal static void CleanupCompanionSession()
        {
            try { MenuPlacement?.Dispose(); } catch { }
            try { MissionEditor?.Dispose(); } catch { }
            try { HeadPlates?.Dispose(); } catch { }
            MenuPlacement = null;
            StripRescue = null;
            MissionEditor = null;
            HeadPlates = null;
            ActiveFrameView = null;
            ActiveEmoteBalloonView = null;
            ActiveEmoteConfig = null;
            ActiveSubAvatarRenderer = null;
            ActiveSettingsButtonView = null;
            ActiveEmoteButtonView = null;
        }

        // Adds a rect to the frame's _surroundingUIs (the rects the companion treats as part of itself, e.g. for hover)
        internal static void RegisterSurroundingUI(DesktopCompanionAvatarFrameObjectView frameView, RectTransform rect)
        {
            if (frameView == null || rect == null)
                return;
            try
            {
                var existing = frameView._surroundingUIs;
                int oldLen = existing != null ? existing.Length : 0;
                for (int i = 0; i < oldLen; i++)
                {
                    if (existing[i] != null && existing[i].Pointer == rect.Pointer)
                        return;
                }
                var expanded = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<RectTransform>(oldLen + 1);
                for (int i = 0; i < oldLen; i++)
                    expanded[i] = existing[i];
                expanded[oldLen] = rect;
                frameView._surroundingUIs = expanded;
            }
            catch { }
        }

        internal static void TryCaptureFocusFlameSprite(CanvasGroup focusGroup)
        {
            if (CachedFocusFlameSprite != null || focusGroup == null)
                return;

            try
            {
                var imgs = focusGroup.GetComponentsInChildren<Image>(true);
                if (imgs == null) return;
                for (int i = 0; i < imgs.Length; i++)
                {
                    var img = imgs[i];
                    if (img != null && img.sprite != null)
                    {
                        CachedFocusFlameSprite = img.sprite;
                        CachedFocusFlameColor = img.color;
                        return;
                    }
                }
            }
            catch { }
        }

        internal static TMP_FontAsset EnsureGameFont()
        {
            if (CachedGameFont != null)
                return CachedGameFont;

            try
            {
                if (LocalMissionPlateView != null && LocalMissionPlateView._myMissionText != null && LocalMissionPlateView._myMissionText.font != null)
                {
                    CachedGameFont = LocalMissionPlateView._myMissionText.font;
                    return CachedGameFont;
                }
            }
            catch { }

            try
            {
                foreach (var kv in RoommateCache)
                {
                    var v = kv.Value?.View;
                    if (v != null && v._nameText != null && v._nameText.font != null)
                    {
                        CachedGameFont = v._nameText.font;
                        return CachedGameFont;
                    }
                }
            }
            catch { }

            try
            {
                if (ActiveFrameView != null)
                {
                    var anyTmp = ActiveFrameView.GetComponentInChildren<TMP_Text>(true);
                    if (anyTmp != null && anyTmp.font != null)
                    {
                        CachedGameFont = anyTmp.font;
                        return CachedGameFont;
                    }
                }
            }
            catch { }

            try
            {
                var fonts = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<TMP_FontAsset>());
                if (fonts != null)
                {
                    TMP_FontAsset fallback = null;
                    for (int i = 0; i < fonts.Length; i++)
                    {
                        var f = fonts[i]?.TryCast<TMP_FontAsset>();
                        if (f == null) continue;
                        if (fallback == null) fallback = f;
                        string n = f.name ?? "";
                        if (n.IndexOf("Noto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("JP", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("TC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("CJK", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("MPLUS", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            CachedGameFont = f;
                            return CachedGameFont;
                        }
                    }
                    if (fallback != null)
                    {
                        CachedGameFont = fallback;
                        return CachedGameFont;
                    }
                }
            }
            catch { }

            return CachedGameFont;
        }

        internal static void GetLocalProfile(out string nickname, out string mission, out bool isFocus)
        {
            nickname = CachedLocalNickname;
            mission = CachedLocalMission;
            isFocus = false;

            try
            {
                var reader = ActiveEmoteConfig?.Emote?.RoomMultiUserProfileElementReader;
                if (reader != null)
                {
                    var myId = RoomMultiUserId.MyId;
                    if (myId != null && reader.TryReadElement(myId, out RoomMultiUserProfile myProfile) == ElementReadResult.Success && myProfile != null)
                    {
                        if (!string.IsNullOrEmpty(myProfile.UserName))
                            nickname = myProfile.UserName;
                        if (myProfile.MyMission != null)
                            mission = myProfile.MyMission;
                        isFocus = myProfile.IsFocusMode;
                    }
                }
            }
            catch { }

            try
            {
                var sync = ConcreteProfileSynchronizer;
                if (sync != null)
                {
                    if (string.IsNullOrEmpty(nickname) && sync.CustomAvatarNameVariableReader != null)
                    {
                        var nameVar = sync.CustomAvatarNameVariableReader.Read();
                        if (nameVar != null && !string.IsNullOrEmpty(nameVar.AvatarName))
                            nickname = nameVar.AvatarName;
                    }
                    if (sync.CurrentMyMissionReader != null)
                    {
                        var cur = sync.CurrentMyMissionReader.Read();
                        if (cur != null && cur.MyMission != null)
                            mission = cur.MyMission;
                    }
                    if (!isFocus && sync.CurrentIsFocusModeReader != null)
                    {
                        var foc = sync.CurrentIsFocusModeReader.Read();
                        if (foc != null)
                            isFocus = foc.Value;
                    }
                }
            }
            catch { }

            try
            {
                if (LocalMissionPlateView != null && LocalMissionPlateView._currentMyMission != null)
                {
                    if (string.IsNullOrEmpty(mission) && !string.IsNullOrEmpty(LocalMissionPlateView._currentMyMission))
                        mission = LocalMissionPlateView._currentMyMission;
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(nickname))
                CachedLocalNickname = nickname;
            if (mission != null)
                CachedLocalMission = mission;
            if (string.IsNullOrEmpty(nickname))
                nickname = "Me";
        }

        internal static bool TryGetRoommateProfile(DesktopCompanionSubAvatarKey key, out string nickname, out string mission, out bool isFocus)
        {
            nickname = "";
            mission = "";
            isFocus = false;

            bool isParticipant = ActiveEmoteConfig != null && key.SourceIndex == ActiveEmoteConfig.ParticipantSourceIndex;

            if (isParticipant)
            {
                try
                {
                    var reader = ActiveEmoteConfig.Emote?.RoomMultiUserProfileElementReader;
                    if (reader != null)
                    {
                        var uid = new RoomMultiUserId(key.SubAvatarId.ToString());
                        if (reader.TryReadElement(uid, out RoomMultiUserProfile profile) == ElementReadResult.Success && profile != null)
                        {
                            nickname = profile.UserName ?? "";
                            mission = profile.MyMission ?? "";
                            isFocus = profile.IsFocusMode;
                            if (!string.IsNullOrEmpty(nickname) || !string.IsNullOrEmpty(mission))
                                return true;
                        }
                    }
                }
                catch { }
            }

            if (RoommateCache.TryGetValue(key.SubAvatarId, out var cached) && cached != null)
            {
                if (cached.View != null)
                {
                    try
                    {
                        if (cached.View._nameText != null && !string.IsNullOrEmpty(cached.View._nameText.text))
                            cached.Name = cached.View._nameText.text;
                        if (cached.View._currentMyMission != null)
                            cached.Mission = cached.View._currentMyMission;
                    }
                    catch { }
                }

                nickname = cached.Name ?? "";
                mission = cached.Mission ?? "";
                isFocus = cached.IsFocus;
                if (!string.IsNullOrEmpty(nickname) || !string.IsNullOrEmpty(mission))
                    return true;
            }

            try
            {
                var sources = ActiveSubAvatarRenderer?._sources;
                if (sources != null && key.SourceIndex >= 0)
                {
                    var getter = GetSubAvatarSourceAt(sources, key.SourceIndex);
                    if (getter != null)
                    {
                        string avName = getter.GetAvatarName(key.SubAvatarId);
                        if (!string.IsNullOrEmpty(avName))
                        {
                            nickname = avName;
                            return true;
                        }
                    }
                }
            }
            catch { }

            return isParticipant;
        }

        private static ISubAvatarInfoGetter GetSubAvatarSourceAt(
            Il2CppSystem.Collections.Generic.IReadOnlyList<ISubAvatarInfoGetter> sources, int index)
        {
            var list = sources.TryCast<Il2CppSystem.Collections.Generic.List<ISubAvatarInfoGetter>>();
            if (list != null)
                return index < list.Count ? list[index] : null;

            var arr = sources.TryCast<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<ISubAvatarInfoGetter>>();
            if (arr != null)
                return index < arr.Length ? arr[index] : null;

            return null;
        }

        internal static void CommitLocalMyMission(string rawText)
        {
            string text = (rawText ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            CachedLocalMission = text;

            try
            {
                InputtingMyMissionSetter?.Set(new InputtingMyMission(text));
            }
            catch (Exception ex)
            {
                Log.Warning($"InputtingMyMissionSetter failed: {ex.Message}");
            }

            try
            {
                CurrentMyMissionSetter?.Set(new CurrentMyMission(text));
            }
            catch (Exception ex)
            {
                Log.Warning($"CurrentMyMissionSetter failed: {ex.Message}");
            }

            try
            {
                ProfileSynchronizer?.RequestMyRoomUserProfileSynchronization();
            }
            catch (Exception ex)
            {
                Log.Warning($"ProfileSynchronizer sync failed: {ex.Message}");
            }

            try
            {
                if (LocalMissionPlateView != null)
                    LocalMissionPlateView.UpdateMyMissionText(text);
            }
            catch { }
        }

        internal static class Patches
        {
            internal static void MyMissionInputPresenter_StartLifeCycle_Postfix(MyMissionInputFieldObjectPresenter __instance)
            {
                if (__instance == null) return;
                if (__instance.CurrentMyMissionSetter != null)
                    CurrentMyMissionSetter = __instance.CurrentMyMissionSetter;
                if (__instance.InputtingMyMissionVariableSetter != null)
                    InputtingMyMissionSetter = __instance.InputtingMyMissionVariableSetter;
                if (__instance.MyRoomMultiUserProfileSynchronizer != null)
                {
                    ProfileSynchronizer = __instance.MyRoomMultiUserProfileSynchronizer;
                    var concrete = ProfileSynchronizer.TryCast<MyRoomMultiUserProfileSynchronizer>();
                    if (concrete != null) ConcreteProfileSynchronizer = concrete;
                }
            }

            internal static void MyMissionButtonPresenter_StartLifeCycle_Postfix(MyMissionButtonObjectPresenter __instance)
            {
                if (__instance == null) return;
                if (__instance.CurrentMyMissionSetter != null)
                    CurrentMyMissionSetter = __instance.CurrentMyMissionSetter;
                if (__instance.MyRoomMultiUserProfileSynchronizer != null)
                {
                    ProfileSynchronizer = __instance.MyRoomMultiUserProfileSynchronizer;
                    var concrete = ProfileSynchronizer.TryCast<MyRoomMultiUserProfileSynchronizer>();
                    if (concrete != null) ConcreteProfileSynchronizer = concrete;
                }
                // Note: the room MyMission button's _guessSprite/_confirmSprite are whole round buttons (dark disc + glyph),
                // so they look tiny and boxed inside the companion toolbar; the editor draws its own white glyphs instead.
            }

            internal static void MyMissionPlatePresenter_StartLifeCycle_Postfix(MyMissionPlateObjectPresenter __instance)
            {
                if (__instance == null || __instance.View == null) return;
                var view = __instance.View;
                LocalMissionPlateView = view;
                if (view._currentMyMission != null)
                    CachedLocalMission = view._currentMyMission;
                if (view._myMissionText != null && view._myMissionText.font != null)
                    CachedGameFont = view._myMissionText.font;
                TryCaptureFocusFlameSprite(view._focusIconCanvasGroup);
            }

            internal static void MyMissionPlateView_UpdateText_Postfix(MyMissionPlateObjectView __instance, string myMission)
            {
                if (__instance != null)
                    LocalMissionPlateView = __instance;
                CachedLocalMission = myMission ?? "";
            }

            internal static void RoommateNameplatePresenter_StartLifeCycle_Postfix(MultiRoomSubAvatarNameplateObjectPresenter __instance)
            {
                if (__instance == null) return;
                ulong id = __instance.SubAvatarId.Id;
                if (!RoommateCache.TryGetValue(id, out var info))
                {
                    info = new CachedRoommateInfo();
                    RoommateCache[id] = info;
                }
                if (!string.IsNullOrEmpty(__instance.Name))
                    info.Name = __instance.Name;
                if (__instance.View != null)
                {
                    info.View = __instance.View;
                    if (__instance.View._nameText != null && __instance.View._nameText.font != null && CachedGameFont == null)
                        CachedGameFont = __instance.View._nameText.font;
                    TryCaptureFocusFlameSprite(__instance.View._focusIconCanvasGroup);
                }
            }

            internal static void RoommateNameplateView_SetName_Postfix(MultiRoomSubAvatarNameplateObjectView __instance, string name)
            {
                if (__instance == null) return;
                foreach (var kv in RoommateCache)
                {
                    if (kv.Value.View != null && kv.Value.View.Pointer == __instance.Pointer)
                    {
                        kv.Value.Name = name ?? "";
                        break;
                    }
                }
            }

            internal static void RoommateNameplateView_UpdateMission_Postfix(MultiRoomSubAvatarNameplateObjectView __instance, string myMission)
            {
                if (__instance == null) return;
                foreach (var kv in RoommateCache)
                {
                    if (kv.Value.View != null && kv.Value.View.Pointer == __instance.Pointer)
                    {
                        kv.Value.Mission = myMission ?? "";
                        break;
                    }
                }
            }

            internal static void RoommateNameplateView_UpdateFocus_Postfix(MultiRoomSubAvatarNameplateObjectView __instance, bool isVisible)
            {
                if (__instance == null) return;
                foreach (var kv in RoommateCache)
                {
                    if (kv.Value.View != null && kv.Value.View.Pointer == __instance.Pointer)
                    {
                        kv.Value.IsFocus = isVisible;
                        break;
                    }
                }
            }

            internal static void CompanionFramePresenter_StartLifeCycle_Postfix(DesktopCompanionAvatarFrameObjectPresenter __instance)
            {
                if (__instance == null || __instance.View == null) return;
                CleanupCompanionSession();
                ActiveFrameView = __instance.View;
            }

            internal static void CompanionFrameView_OnDestroy_Prefix(DesktopCompanionAvatarFrameObjectView __instance)
            {
                if (ActiveFrameView != null && __instance != null && ActiveFrameView.Pointer == __instance.Pointer)
                    CleanupCompanionSession();
            }

            internal static void CompanionEmoteBalloonPresenter_StartLifeCycle_Postfix(DesktopCompanionEmoteBalloonObjectPresenter __instance)
            {
                if (__instance == null) return;
                ActiveEmoteConfig = __instance.EmoteConfig;
                ActiveEmoteBalloonView = __instance.View;
            }

            internal static void CompanionSubAvatarRenderer_Sync_Postfix(DesktopCompanionSubAvatarRenderer __instance)
            {
                if (__instance != null)
                    ActiveSubAvatarRenderer = __instance;
            }

            internal static void CompanionSettingsButtonPresenter_StartLifeCycle_Postfix(DesktopCompanionSettingsButtonObjectPresenter __instance)
            {
                if (__instance != null && __instance.View != null)
                    ActiveSettingsButtonView = __instance.View;
            }

            internal static void CompanionEmoteButtonPresenter_StartLifeCycle_Postfix(DesktopCompanionEmoteButtonObjectPresenter __instance)
            {
                if (__instance != null && __instance.View != null)
                    ActiveEmoteButtonView = __instance.View;
            }
        }
    }
}
