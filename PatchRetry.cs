using System;
using System.Text.RegularExpressions;
using TMPro;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using BepInEx.Logging;

namespace OreSys
{
    public class RetryPatch
    {
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MatchManager), "Update")]
    public static void RetryOnT(MatchManager __instance)
    {
        NullCheck();  
        if(Keyboard.current != null &&
            Plugin.RetryKeybind.Value != Key.None &&
            UnityEngine.InputSystem.Keyboard.current[Plugin.RetryKeybind.Value].wasPressedThisFrame)
        {
            TryRetry();
        }
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(UI_InGame), "ShowLapTime")]
    public static void LogLapTime(UI_InGame __instance, float __0)
    {
        Plugin.Log.LogInfo($"{__0.ToString()}");
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MatchManager), "GetScoreAtkScore")]
    public static void AutoRetryScore(MatchManager __instance)
    {
        NullCheck();
        Match match = Regex.Match(scoregui.text, @"[\d,]+");
        string scorenum = match.Value.Replace(",", "");
        if(int.TryParse(scorenum, out int number))
        {
            Plugin.LogInfo(number);
            if(Plugin.AutoRetryThreshold.Value != 0 && number <= Plugin.AutoRetryThreshold.Value)
            {
                TryRetry();
            }
        }

    }   
    public static void TryRetry()
    {
        NullCheck();
        var inputActive = player ? player.GetComponent<LocalHumanInput>().IsEnable : false;
        var isOnline = network ? network.GetComponent<NetworkManager>().IsInSteamLobby : false;
        var isPaused = pausemenu ? pausemenu.activeSelf : false;
        var isinDesigner = MachineDesignerPatch.isindesigner;
        if(inputActive && !isOnline && !isinDesigner)
        {
            string message = GetRandomEncouragementMessage();
            Plugin.Log.LogInfo(string.IsNullOrEmpty(message) ? "Retrying Match..." : $"{message} Retrying Match...");
            resumebutton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            matchmanager.RetryMatch();
        }
        else 
        {
            if(isOnline)
            {
                Plugin.Log.LogInfo("Chill out, Artist. (Retry unavailable: is online)");
            }
            else if(!inputActive)
            {
                Plugin.Log.LogInfo("Chill out, Artist. (Retry unavailable: architecture input inactive)");
            }
            else if(isinDesigner)
            {
                Plugin.Log.LogInfo("Retry unavailable: is not in match");
            }                
            else
            {
                Plugin.Log.LogError("Retry unavailable: unknown reason");
            }
        }
    }
    private static void NullCheck()
    {
        if(!network)
        {
            network = GameObject.Find("GameSystem/Network");
        }
        if(!matchmanager)
        {
            matchmanager = GameObject.Find("GameSystem/Match").GetComponent<MatchManager>();
        }
        if(!player)
        {
            player = GameObject.Find("Players").transform.Find("MyPlayer").gameObject;
        }
        if(!statusmanager)
        {
            statusmanager = player ? player.GetComponent<StatusManager>() : null;
        }
        if(!resumebutton)
        {
            pausemenu = GameObject.Find("Canvas_System").transform.Find("Pause").gameObject;
            resumebutton = pausemenu.transform.Find("Container/inner/PauseButton").gameObject;
        }
        if(!scoregui)
        {
            scoregui = UnityEngine.GameObject.Find("Canvas_InGame").transform.Find("RightSide/PlayerRanks/container/InGame_RankColumn/Value_TotalScore").GetComponent<TextMeshProUGUI>();
        }
        return;
    }
    private static GameObject player;
    private static MatchManager matchmanager;
    private static StatusManager statusmanager;
    private static GameObject network;
    private static GameObject pausemenu;
    private static GameObject resumebutton;
    private static TextMeshProUGUI scoregui;
    internal static readonly string[] DefaultEncouragementMessages = new string[]
        {
            "Every retry is a step closer to the ideal.",
            "Believe in yourself, Artist.",
            "Each mistake carves your ideal course.",
            "One more time.",
            "Remember to breathe, Artist.",
            "Remember to take breaks, Artist."
        };
    private static readonly System.Random random = new System.Random();
    public static string GetRandomEncouragementMessage()
        {
            string[] encouragementMessages = Plugin.RetryEncouragementMessages.Value.Split(
                '|',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (encouragementMessages.Length == 0)
            {
                return string.Empty;
            }

            int index = random.Next(encouragementMessages.Length);
            return encouragementMessages[index];
        }
    }


}
