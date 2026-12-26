using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

namespace C75Vtol;

[HarmonyPatch(typeof(Player), "OwnsAirframe")]
public static class C75OwnershipPatch
{
	private static bool Prefix(AircraftDefinition aircraftDef, ref bool __result)
	{
		if ((Object)(object)aircraftDef != (Object)null && (Object)(object)C75VtolPlugin.Def != (Object)null && (Object)(object)aircraftDef == (Object)(object)C75VtolPlugin.Def)
		{
			__result = true;
			return false;
		}
		return true;
	}
}
