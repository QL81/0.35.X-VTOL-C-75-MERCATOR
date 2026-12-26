using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace C75Vtol;

[HarmonyPatch(typeof(Hangar), "GetAvailableAircraft")]
public static class C75HangarListPatch
{
	public static void Postfix(ref AircraftDefinition[] __result)
	{
		AircraftDefinition def = C75VtolPlugin.Def;
		if ((Object)(object)def == (Object)null)
		{
			return;
		}
		List<AircraftDefinition> list = new List<AircraftDefinition>(__result ?? Array.Empty<AircraftDefinition>());
		if (C75VtolPlugin.HangarListSupportsBigAircraft(list))
		{
			if (!list.Contains(def))
			{
				list.Add(def);
			}
			__result = list.ToArray();
		}
	}
}
