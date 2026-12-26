using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace C75Vtol;

[HarmonyPatch]
internal static class AircraftC75StartClientPatch
{
	private static bool loggedHit;

	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		MethodInfo methodInfo = AccessTools.Method(typeof(Aircraft), "OnStartClient", (Type[])null, (Type[])null);
		if (C75VtolPlugin.Log != null)
		{
			C75VtolPlugin.Log.LogInfo((object)("[C75VTOL] OnStartClient target: " + ((methodInfo != null) ? "found" : "NULL")));
		}
		return methodInfo;
	}

	[HarmonyPostfix]
	private static void Postfix(Aircraft __instance)
	{
		try
		{
			if ((Object)(object)__instance == (Object)null || (Object)(object)__instance.definition == (Object)null || !string.Equals(((UnitDefinition)__instance.definition).jsonKey, "C75_VTOL", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			if (!loggedHit)
			{
				loggedHit = true;
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("[C75VTOL] OnStartClient postfix fired for " + ((UnitDefinition)__instance.definition).jsonKey));
				}
			}
			C75VtolWatcher.EnsureAttached(__instance);
		}
		catch (Exception ex)
		{
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogError((object)("[C75VTOL] attach failed: " + ex));
			}
		}
	}
}
