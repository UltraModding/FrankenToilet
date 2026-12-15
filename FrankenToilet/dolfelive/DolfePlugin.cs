using System;
using FrankenToilet.Core;
using HarmonyLib;
using HarmonyLib.PatchExtensions;
using TMPro;
using ULTRAKILL.Portal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ReSharper disable UnnecessaryWhitespace

namespace FrankenToilet.dolfelive;

[EntryPoint]
// ReSharper disable once ClassNeverInstantiated.Global
public class DolfePlugin
{
    public static DolfeCountdown? countdown = null!;
    public static int? sRankTime = 9999;
    public static GameObject sinGO = null!;
    
    public static Sin sin = null!;
    
    // public static GameObject? shaderApplier = null;
    // public static Material? overlayMaterial = null;
    public static GameObject containerInstance = null!;
    public static GameObject textPrefab = null!;
    public static GameObject realSin = null!;
    
    public static AssetBundle bundle
    {
        get { return BundleLoader.bundle; }
    }
    
    public static Sin? sinInstance = null;
    
    [EntryPoint]
    public static void Awake()
    {
        LogHelper.LogDebug(message: "DolfePlugin Awake");
        #if DEBUG
        // Application.runInBackground = true;
        #endif
        
        if (bundle == null)
        {
            LogHelper.LogError(message: "BundleLoader.bundle is null");
            
            return;
        }
        
        void PrepareSin()
        {
            sinGO                      = bundle.LoadAsset<GameObject>(name: "Assets/Sin/Sin.prefab");
            sinGO.transform.localScale = Vector3.one * 5f;
            sin                        = sinGO.AddComponent<Sin>();
            sin.image                  = sinGO.GetComponentInChildren<Canvas>().GetComponentInChildren<Image>();
            sin.frames =
            [
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0001.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0002.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0003.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0004.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0005.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0006.png"),
                bundle.LoadAsset<Sprite>(name: "Assets/Sin/Frames/sin_frame_0007.png"),
            ];
            sin.trailPrefab    = bundle.LoadAsset<GameObject>(name: "Assets/Sin/TrailBall.prefab");
            sin.zenRelease     = bundle.LoadAsset<AudioClip>(name: "Assets/Sin/ZenRelease.wav");
            sin.actionsNBanger = bundle.LoadAsset<AudioClip>(name: "Assets/Sin/ACTION_&_CONSEQUENCE_-_Grace_OST.mp3");
            
            // overlayMaterial = bundle.LoadAsset<Material>("Assets/Sin/SinAngy/SurfaceBroken.mat");
        }
        
        PrepareSin();
        
        textPrefab = bundle.LoadAsset<GameObject>(name: "Assets/Text (TMP).prefab");
        textPrefab.GetComponent<TextMeshProUGUI>().fontSize = 24;
        
        var container = bundle.LoadAsset<GameObject>(name: "Assets/CountdownContainer.prefab");
        
        var timeRunningOut = BundleLoader.bundle.LoadAsset<AudioClip>(name: "Assets/timer_runout.wav");
        
        SceneManager.sceneLoaded += (_, _) =>
        {
            PatchClass.graceTime            = 10f;
            PatchClass.respawnSecondsOffset = 0f;
            
            var sm = StatsManager.Instance;
            if (sm == null)
            {
                LogHelper.LogError(message: "StatsManager.Instance is null, skipping scene");
                
                return;
            }
            
            if (SceneHelper.CurrentScene == "Main Menu") return;
            
            var canvas = GameObject.Find(name: "/Canvas")?.GetComponent<Canvas>();
            if (canvas != null)
            {
                containerInstance = GameObject.Instantiate(
                    original: container,
                    parent: canvas.transform,
                    worldPositionStays: false
                );
                
                var rt = containerInstance.GetComponent<RectTransform>();
                
                rt.anchorMin        = new Vector2(x: 0.5f, y: 1f);
                rt.anchorMax        = new Vector2(x: 0.5f, y: 1f);
                rt.pivot            = new Vector2(x: 0.5f, y: 0.5f);
                rt.anchoredPosition = new Vector2(x: 0, y: -40);
                
                var textRt = textPrefab.GetComponent<RectTransform>();
                textRt.anchorMin = new Vector2(x: 0.5f, y: 0.5f);
                textRt.anchorMax = new Vector2(x: 0.5f, y: 0.5f);
                textRt.pivot     = new Vector2(x: 0.5f, y: 0.5f);
                
                countdown                = containerInstance.AddComponent<DolfeCountdown>();
                countdown.textPrefab     = textPrefab.GetComponent<TextMeshProUGUI>();
                countdown.container      = containerInstance.transform;
                countdown.timeRunOutClip = timeRunningOut;
            }
            else
                LogHelper.LogError(message: "Canvas is missing");
            
            sRankTime               = sm.timeRanks[3];
            countdown?.countingDown = sm.timer;
        };
    }
    
    public static void SpawnSin()
    {
        if (sinGO == null)
        {
            LogHelper.LogError(message: "sinGO is null, cannot spawn Sin");
            
            return;
        }
        
        realSin = GameObject.Instantiate(original: sinGO);
        realSin.transform.position = (NewMovement.instance?.transform.position ?? Vector3.zero) +
                                     new Vector3(x: 0, y: 350f, z: 0);
        sinInstance           = realSin.GetComponent<Sin>();
        sinInstance.countdown = countdown;
        
        // isn't working on all objects, so canceled
        // shaderApplier = new GameObject("ShaderApplier");
        // ApplyShader applyShader = shaderApplier.AddComponent<ApplyShader>();
        // applyShader.overlayMaterial = overlayMaterial; 
    }
}

[PatchOnEntry]
public static class PatchClass
{
    public static float graceTime = 10f;
    public static float maxGraceTime = 60f;
    private const float lessTime = 0f; // 0f; //115f 
    public static float respawnSecondsOffset = 0f;
    
    #if DEBUG
    // [Patch(typeof(Bootstrap), "Start", AT.REDIRECT, "SceneHelper.LoadScene", occurrence: 3)]
    public static void SceneRedirect(string sceneName, bool noblocker = false)
    {
        SceneHelper.LoadScene("Level 6-2", noblocker);
    }
    
    // [Patch(typeof(Bootstrap), "Start", AT.REDIRECT, "ILogger::set_filterLogType", occurrence: 0)]
    public static void StopBlockingLogz(ILogger logger, LogType logType)
    {
        LogHelper.LogDebug($"Prevented log suppression: {logType}");
    }
    #endif
    
    [Patch(type: typeof(StatsManager), methodName: "Update", at: AT.POSTFIX)]
    public static void SecondsInc(float ___seconds)
    {
        if (SceneHelper.CurrentScene != "uk_construct" && SceneHelper.CurrentScene != "Endless")
            return;
        
        if (DolfePlugin.countdown != null && !DolfePlugin.countdown._sinSpawned)
        {
            var secondsSinceNotDying = ___seconds - respawnSecondsOffset;
            DolfePlugin.countdown.timeLeft =
                ((DolfePlugin.sRankTime ?? 9999f) - lessTime - secondsSinceNotDying) + graceTime;
        }
    }
    
    [Patch(type: typeof(StatsManager), methodName: "StartTimer", at: AT.POSTFIX)]
    public static void StartTimerPatch(ref bool ___timer, float ___seconds)
    {
        if (SceneHelper.CurrentScene != "uk_construct" && SceneHelper.CurrentScene != "Endless")
        {
            DolfePlugin.countdown?.StartTimer();
            DolfePlugin.countdown?.countingDown = ___timer;
            
            // float secondsSinceNotDying = ___seconds - respawnSecondsOffset;
            // LogHelper.LogDebug($"SRankTime: {DolfePlugin.sRankTime}, lessTime: {lessTime}, secondsSinceNotDying: {secondsSinceNotDying}, graceTime: {graceTime}");
        }
    }
    
    [Patch(type: typeof(StatsManager), methodName: "StopTimer", at: AT.POSTFIX)]
    public static void StopTimerPatch(ref bool ___timer)
    {
        if (SceneHelper.CurrentScene != "uk_construct" && SceneHelper.CurrentScene != "Endless")
            DolfePlugin.countdown?.StopTimer();
    }
    
    [Patch(type: typeof(StatsManager), methodName: "Restart", at: AT.POSTFIX)]
    public static void SetRespawnOffset(float ___seconds)
    {
        respawnSecondsOffset = ___seconds;
    }
    
    [Patch(type: typeof(NewMovement), methodName: "Respawn", at: AT.POSTFIX)]
    public static void RespawnPatch()
    {
        DolfePlugin.countdown?.StopTimer();
        GameObject.Destroy(obj: DolfePlugin.countdown);
        GameObject.Destroy(obj: DolfePlugin.containerInstance);
        
        var canvas    = GameObject.Find(name: "/Canvas")?.GetComponent<Canvas>();
        var container = DolfePlugin.bundle.LoadAsset<GameObject>(name: "Assets/CountdownContainer.prefab");
        DolfePlugin.containerInstance = GameObject.Instantiate(
            original: container,
            parent: canvas?.transform,
            worldPositionStays: false
        );
        
        DolfePlugin.countdown            = null;
        DolfePlugin.countdown            = DolfePlugin.containerInstance.AddComponent<DolfeCountdown>();
        DolfePlugin.countdown.textPrefab = DolfePlugin.textPrefab.GetComponent<TextMeshProUGUI>();
        DolfePlugin.countdown.container  = DolfePlugin.containerInstance.transform;
        DolfePlugin.countdown.timeRunOutClip =
            BundleLoader.bundle.LoadAsset<AudioClip>(name: "Assets/timer_runout.wav");
        DolfePlugin.countdown.countingDown = true;
        
        if (DolfePlugin.sinInstance != null)
        {
            if (DolfePlugin.sinInstance.disabledMusic) MusicManager.Instance.StartMusic();
            
            GameObject.Destroy(obj: DolfePlugin.realSin);
            DolfePlugin.realSin     = null!;
            DolfePlugin.sinInstance = null;
        }
        
        if (graceTime < maxGraceTime)
            graceTime = MathF.Min(x: graceTime + 20f, y: maxGraceTime);
    }
    
    [HarmonyPatch(declaringType: typeof(NewMovement), methodName: nameof(NewMovement.OnTravel))]
    private static void Postfix(NewMovement __instance, PortalTravelDetails details)
    {
        var startPos = details.intersection;
        var endPos   = __instance.transform.position;
        // Debug.Log($"Player teleported: {startPos}, {endPos}");
        DolfePlugin.sinInstance?.OnTeleport(StartPos: startPos, EndPos: endPos);
    }
}