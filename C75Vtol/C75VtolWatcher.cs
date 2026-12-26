using System;
using BepInEx.Logging;
using UnityEngine;

namespace C75Vtol;

public sealed class C75VtolWatcher : MonoBehaviour
{
	private float nextScan;

	private void Update()
	{
		if (Time.unscaledTime < nextScan)
		{
			return;
		}
		nextScan = Time.unscaledTime + 0.5f;
		try
		{
			AircraftDefinition def = C75VtolPlugin.Def;
			if ((Object)(object)def == (Object)null)
			{
				return;
			}
			Aircraft[] array = Resources.FindObjectsOfTypeAll<Aircraft>();
			foreach (Aircraft val in array)
			{
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.definition != (Object)(object)def) && ((Component)val).gameObject.activeInHierarchy)
				{
					EnsureAttached(val);
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogError((object)("[C75VTOL] watcher scan failed: " + ex.Message));
			}
		}
	}

	internal static void EnsureAttached(Aircraft ac)
	{
		if (!((Object)(object)ac == (Object)null) && !((Object)(object)((Component)ac).GetComponent<C75VtolController>() != (Object)null))
		{
			((Component)ac).gameObject.AddComponent<C75VtolController>();
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] controller attached to spawned " + ((UnitDefinition)ac.definition).jsonKey + " (" + ((Object)ac).name + ")"));
			}
		}
	}
}
