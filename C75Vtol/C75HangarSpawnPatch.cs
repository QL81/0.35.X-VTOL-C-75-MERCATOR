using HarmonyLib;
using UnityEngine;

namespace C75Vtol;

[HarmonyPatch(typeof(Hangar), "CanSpawnAircraft")]
public static class C75HangarSpawnPatch
{
	private static bool Prefix(Hangar __instance, AircraftDefinition definition, ref bool __result)
	{
		if ((Object)(object)definition != (Object)null && (Object)(object)C75VtolPlugin.Def != (Object)null && (Object)(object)definition == (Object)(object)C75VtolPlugin.Def)
		{
			__result = __instance.Available && C75VtolPlugin.HangarIsBig(__instance);
			return false;
		}
		return true;
	}
}
