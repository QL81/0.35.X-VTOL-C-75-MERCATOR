using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using Mirage;
using UnityEngine;

namespace C75Vtol;

public static class EncyclopediaC75Patch
{
	public static void Postfix(Encyclopedia __instance)
	{
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Expected Obj, but got Unknown
		try
		{
			if ((Object)(object)__instance == (Object)null)
			{
				return;
			}
			if ((Object)(object)C75VtolPlugin.Def != (Object)null)
			{
				RegisterInEncyclopedia(__instance);
				return;
			}
			AircraftDefinition val = null;
			if (__instance.aircraft != null)
			{
				val = __instance.aircraft.FirstOrDefault((AircraftDefinition x) => (Object)(object)x != (Object)null && ((UnitDefinition)x).jsonKey == "CargoJet1");
			}
			if ((Object)(object)val == (Object)null && Encyclopedia.Lookup != null && Encyclopedia.Lookup.TryGetValue("CargoJet1", out var value))
			{
				val = (AircraftDefinition)(object)((value is AircraftDefinition) ? value : null);
			}
			if ((Object)(object)val == (Object)null || (Object)(object)((UnitDefinition)val).unitPrefab == (Object)null)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogError((object)"[C75VTOL] stock C-75 Mercator (CargoJet1) donor not found.");
				}
				return;
			}
			if (Resources.FindObjectsOfTypeAll<NetworkIdentity>().Any((NetworkIdentity identity) => (Object)(object)identity != (Object)null && identity.PrefabHash == 1870042611))
			{
				ManualLogSource log2 = C75VtolPlugin.Log;
				if (log2 != null)
				{
					log2.LogError((object)("[C75VTOL] reserved prefab hash " + 1870042611 + " already in use."));
				}
				return;
			}
			ManualLogSource log3 = C75VtolPlugin.Log;
			if (log3 != null)
			{
				log3.LogInfo((object)("[C75VTOL] cloning stock donor: key='" + ((UnitDefinition)val).jsonKey + "', name='" + ((UnitDefinition)val).unitName + "'"));
			}
			GameObject val2 = new GameObject("C75VTOL Templates");
			val2.SetActive(false);
			Object.DontDestroyOnLoad((Object)(object)val2);
			C75VtolPlugin.Templates = val2;
			AircraftDefinition val3 = Object.Instantiate<AircraftDefinition>(val);
			((Object)val3).name = "C75_VTOL";
			((UnitDefinition)val3).jsonKey = "C75_VTOL";
			((UnitDefinition)val3).unitName = "C-75 Mercator VTOL";
			((UnitDefinition)val3).description = "C-75 Mercator with a VTOL conversion: all four main engines swivel 90 degrees up, and an extra tilting engine is mounted over each tail elevator. Hold 7 (or keypad 7) to swivel the engines up; hold 8 (or keypad 8) to swivel them back to level. Up/Down arrows keep their stock reverse-thrust function. Long-press Flight Assist for auto-hover hold.";
			((UnitDefinition)val3).ShowInEncyclopedia = true;
			((UnitDefinition)val3).dontAutomaticallyAddToEncyclopedia = false;
			if ((Object)(object)val.aircraftParameters != (Object)null)
			{
				AircraftParameters val4 = Object.Instantiate<AircraftParameters>(val.aircraftParameters);
				((Object)val4).name = "C75_VTOL_Parameters";
				val4.aircraftName = ((UnitDefinition)val3).unitName;
				val4.rankRequired = 0;
				val3.aircraftParameters = val4;
			}
			GameObject val5 = Object.Instantiate<GameObject>(((UnitDefinition)val).unitPrefab, val2.transform, false);
			((Object)val5).name = "C75_VTOL_Prefab";
			val5.SetActive(true);
			((UnitDefinition)val3).unitPrefab = val5;
			NetworkIdentity componentInChildren = val5.GetComponentInChildren<NetworkIdentity>(true);
			if ((Object)(object)componentInChildren == (Object)null)
			{
				Object.Destroy((Object)(object)val2);
				ManualLogSource log4 = C75VtolPlugin.Log;
				if (log4 != null)
				{
					log4.LogError((object)"[C75VTOL] donor clone has no NetworkIdentity.");
				}
				return;
			}
			int prefabHash = componentInChildren.PrefabHash;
			componentInChildren.PrefabHash = 1870042611;
			ManualLogSource log5 = C75VtolPlugin.Log;
			if (log5 != null)
			{
				log5.LogInfo((object)("[C75VTOL] prefab hash: " + prefabHash + " -> " + 1870042611));
			}
			Unit component = val5.GetComponent<Unit>();
			if ((Object)(object)component == (Object)null)
			{
				Object.Destroy((Object)(object)val2);
				ManualLogSource log6 = C75VtolPlugin.Log;
				if (log6 != null)
				{
					log6.LogError((object)"[C75VTOL] donor clone has no Unit component.");
				}
			}
			else
			{
				component.definition = (UnitDefinition)(object)val3;
				VtolTemplateBuilder.Build(val5);
				C75VtolPlugin.Def = val3;
				RegisterInEncyclopedia(__instance);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log7 = C75VtolPlugin.Log;
			if (log7 != null)
			{
				log7.LogError((object)("[C75VTOL] Encyclopedia registration failed: " + ex));
			}
		}
	}

	private static void RegisterInEncyclopedia(Encyclopedia encyclopedia)
	{
		try
		{
			AircraftDefinition def = C75VtolPlugin.Def;
			if ((Object)(object)def == (Object)null || (Object)(object)encyclopedia == (Object)null)
			{
				return;
			}
			if (encyclopedia.aircraft != null && !encyclopedia.aircraft.Contains(def))
			{
				encyclopedia.aircraft.Add(def);
			}
			if (Encyclopedia.Lookup != null && !Encyclopedia.Lookup.ContainsKey(((UnitDefinition)def).jsonKey))
			{
				Encyclopedia.Lookup[((UnitDefinition)def).jsonKey] = (UnitDefinition)(object)def;
			}
			if (encyclopedia.IndexLookup != null && !encyclopedia.IndexLookup.Contains((INetworkDefinition)(object)def))
			{
				((INetworkDefinition)def).LookupIndex = encyclopedia.IndexLookup.Count;
				encyclopedia.IndexLookup.Add((INetworkDefinition)(object)def);
			}
			try
			{
				((UnitDefinition)def).CacheMass();
			}
			catch (Exception ex)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] CacheMass failed; fallback mass used: " + ex.Message));
				}
				((UnitDefinition)def).mass = 15400f;
			}
			typeof(Encyclopedia).GetField("aircraftAndVehiclesCache", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(encyclopedia, null);
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)("[C75VTOL] runtime registration complete: '" + ((UnitDefinition)def).jsonKey + "' (" + ((UnitDefinition)def).unitName + ")"));
			}
		}
		catch (Exception ex2)
		{
			ManualLogSource log3 = C75VtolPlugin.Log;
			if (log3 != null)
			{
				log3.LogError((object)("[C75VTOL] RegisterInEncyclopedia failed: " + ex2));
			}
		}
	}
}
