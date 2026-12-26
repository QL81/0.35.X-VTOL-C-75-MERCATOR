using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace C75Vtol;

[BepInPlugin("c75vtol.pure", "C-75 Mercator VTOL", "0.15.0")]
[BepInProcess("NuclearOption.exe")]
public sealed class C75VtolPlugin : BaseUnityPlugin
{
	public const string PluginGuid = "c75vtol.pure";

	public const string PluginName = "C-75 Mercator VTOL";

	public const string PluginVersion = "0.15.0";

	public const string AircraftKey = "C75_VTOL";

	public const string AircraftDisplayName = "C-75 Mercator VTOL";

	public const int PrefabHash = 1870042611;

	internal static ManualLogSource Log;

	internal static AircraftDefinition Def;

	internal static GameObject Templates;

	private static readonly FieldInfo HangarAvailableAircraftField = typeof(Hangar).GetField("availableAircraft", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	internal static bool HangarListSupportsBigAircraft(List<AircraftDefinition> list)
	{
		if (list == null)
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			AircraftDefinition val = list[i];
			if ((Object)(object)val != (Object)null && string.Equals(((UnitDefinition)val).jsonKey, "CargoJet1", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool HangarIsBig(Hangar hangar)
	{
		if ((Object)(object)hangar == (Object)null || HangarAvailableAircraftField == null)
		{
			return false;
		}
		try
		{
			if (!(HangarAvailableAircraftField.GetValue(hangar) is AircraftDefinition[] array))
			{
				return false;
			}
			foreach (AircraftDefinition val in array)
			{
				if ((Object)(object)val != (Object)null && string.Equals(((UnitDefinition)val).jsonKey, "CargoJet1", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = Log;
			if (log != null)
			{
				log.LogWarning((object)("[C75VTOL] HangarIsBig: " + ex.Message));
			}
		}
		return false;
	}

	private void Awake()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected Obj, but got Unknown
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected Obj, but got Unknown
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected Obj, but got Unknown
		Log = ((BaseUnityPlugin)this).Logger;
		try
		{
			Harmony val = new Harmony("c75vtol.pure");
			val.PatchAll();
			MethodInfo method = typeof(Encyclopedia).GetMethod("AfterLoad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			if (method != null)
			{
				val.Patch((MethodBase)method, (HarmonyMethod)null, new HarmonyMethod(typeof(EncyclopediaC75Patch), "Postfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				Log.LogInfo((object)"[C75VTOL] patched Encyclopedia.AfterLoad");
			}
			else
			{
				Log.LogError((object)"[C75VTOL] Encyclopedia.AfterLoad not found — clone cannot register");
			}
			GameObject val2 = new GameObject("C75VTOL_Watcher");
			Object.DontDestroyOnLoad((Object)val2);
			val2.AddComponent<C75VtolWatcher>();
			Log.LogInfo((object)"C-75 Mercator VTOL v0.15.0 loaded (pure DLL, clone-of-C-75).");
		}
		catch (Exception ex)
		{
			Log.LogError((object)("[C75VTOL] plugin init failed: " + ex));
		}
	}
}
