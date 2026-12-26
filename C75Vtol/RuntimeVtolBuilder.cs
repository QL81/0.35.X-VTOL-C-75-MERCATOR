using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace C75Vtol;

internal static class RuntimeVtolBuilder
{
	public static bool EnsureHinges(Aircraft aircraft)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)aircraft == (Object)null)
			{
				return false;
			}
			Transform transform = ((Component)aircraft).transform;
			List<AeroPart> engineParts = VtolGear.GetEngineParts(aircraft);
			int num = 0;
			foreach (AeroPart item in engineParts)
			{
				if (!((Object)(object)item == (Object)null))
				{
					string name = ((Object)((Component)item).gameObject).name;
					if (!((Object)(object)VtolGear.FindHingeAnchor(transform, name) != (Object)null))
					{
						Vector3 worldCenter = VtolGear.MeshCenter(((Component)item).transform);
						VtolGear.CreateHingeAnchor(transform, name, worldCenter);
						num++;
					}
				}
			}
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] runtime hinge build: engines=" + engineParts.Count + ", new anchors=" + num + ", anchors now=" + VtolGear.CountAnchors(transform)));
			}
			return num > 0;
		}
		catch (Exception ex)
		{
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogError((object)("[C75VTOL] RuntimeVtolBuilder.EnsureHinges failed: " + ex));
			}
			return false;
		}
	}
}
