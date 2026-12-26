using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace C75Vtol;

internal static class VtolTemplateBuilder
{
	public static void Build(GameObject clone)
	{
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Transform transform = clone.transform;
			RemoveHighLiftDevices(clone);
			Turbofan[] componentsInChildren = clone.GetComponentsInChildren<Turbofan>(true);
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] template: turbofans=" + (componentsInChildren?.Length ?? 0)));
			}
			Transform val = null;
			int num = 0;
			List<Transform> list = new List<Transform>();
			if (componentsInChildren != null)
			{
				Turbofan[] array = componentsInChildren;
				foreach (Turbofan val2 in array)
				{
					if ((Object)(object)val2 == (Object)null)
					{
						continue;
					}
					Transform val3 = VtolGear.FindEngineRoot(((Component)val2).transform, transform);
					if (!((Object)(object)val3 == (Object)null) && !list.Contains(val3) && !((Object)val3).name.StartsWith("vtol_", StringComparison.OrdinalIgnoreCase))
					{
						list.Add(val3);
						num++;
						if ((Object)(object)val == (Object)null)
						{
							val = val3;
						}
						VtolGear.ClearJoints(((Component)val3).gameObject);
						Vector3 worldCenter = VtolGear.MeshCenter(val3);
						VtolGear.CreateHingeAnchor(transform, ((Object)val3).name, worldCenter);
						ManualLogSource log2 = C75VtolPlugin.Log;
						if (log2 != null)
						{
							log2.LogInfo((object)("[C75VTOL] template: stock engine hinge " + ((Object)val3).name + " at " + worldCenter.ToString("F2")));
						}
					}
				}
			}
			ManualLogSource log3 = C75VtolPlugin.Log;
			if (log3 != null)
			{
				log3.LogInfo((object)("[C75VTOL] template: stock engines hinged=" + num));
			}
			if ((Object)(object)val == (Object)null)
			{
				ManualLogSource log4 = C75VtolPlugin.Log;
				if (log4 != null)
				{
					log4.LogError((object)"[C75VTOL] template: no stock engine donor found!");
				}
				return;
			}
			int num2 = 0;
			if (MakeTailEngine(clone, val, "L"))
			{
				num2++;
			}
			if (MakeTailEngine(clone, val, "R"))
			{
				num2++;
			}
			ManualLogSource log5 = C75VtolPlugin.Log;
			if (log5 != null)
			{
				log5.LogInfo((object)("[C75VTOL] template: tail engines created=" + num2));
			}
			ConfigureAutoHover(clone);
			ManualLogSource log6 = C75VtolPlugin.Log;
			if (log6 != null)
			{
				log6.LogInfo((object)("[C75VTOL] template: hinge anchors now=" + VtolGear.CountAnchors(transform)));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log7 = C75VtolPlugin.Log;
			if (log7 != null)
			{
				log7.LogError((object)("[C75VTOL] VtolTemplateBuilder.Build failed: " + ex));
			}
		}
	}

	private static bool MakeTailEngine(GameObject clone, Transform donor, string side)
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = clone.transform;
		Transform val = VtolGear.FindElevator(clone, side);
		if ((Object)(object)val == (Object)null)
		{
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogError((object)("[C75VTOL] elevator_" + side + " not found — tail engine skipped"));
			}
			return false;
		}
		MeshFilter val2 = VtolGear.FindElevatorMesh(val);
		Vector3 val3;
		if (!((Object)(object)val2 != (Object)null))
		{
			val3 = val.position;
		}
		else
		{
			Transform transform2 = ((Component)val2).transform;
			Bounds bounds = val2.sharedMesh.bounds;
			val3 = transform2.TransformPoint(bounds.center);
		}
		Vector3 val4 = val3;
		float num = VtolGear.MeshHalfHeight(donor);
		float num2 = 5.17f;
		float num3 = VtolGear.ComputeStockLeadOffset(transform, donor);
		float num4 = VtolGear.MeshForwardEdgeLocal(transform, val2);
		if (!float.IsNaN(num3) && !float.IsNaN(num4))
		{
			float z = transform.InverseTransformPoint(val4).z;
			num2 = num4 + num3 - z;
		}
		num2 -= 1.5f;
		Vector3 val5 = val4 + transform.up * (-1f * (num * 0.75f + 0.25f)) + transform.forward * num2;
		Quaternion val6 = Quaternion.Inverse(transform.rotation) * donor.rotation;
		Transform val7 = VtolGear.FindMountHost(val);
		GameObject val8 = Object.Instantiate<GameObject>(((Component)donor).gameObject, val7, false);
		((Object)val8).name = "vtol_tail_engine_" + side;
		VtolGear.HideLodObjects(val8);
		val8.transform.position = val5;
		val8.transform.rotation = transform.rotation * val6;
		val8.transform.localScale = donor.localScale;
		Vector3 val9 = VtolGear.MeshCenter(val8.transform);
		Transform transform3 = val8.transform;
		transform3.position += val5 - val9;
		VtolGear.ClearJoints(val8);
		Vector3 worldCenter = VtolGear.MeshCenter(val8.transform);
		VtolGear.CreateHingeAnchor(transform, ((Object)val8).name, worldCenter);
		ManualLogSource log2 = C75VtolPlugin.Log;
		if (log2 != null)
		{
			string[] array = new string[16]
			{
				"[C75VTOL] tail engine ",
				side,
				": centre=",
				val5.ToString("F2"),
				", host=",
				((Object)(object)val7 != (Object)null) ? ((Object)val7).name : "null",
				" (elevator=",
				((Object)val).name,
				"), halfH=",
				num.ToString("F2"),
				", fwdShift=",
				num2.ToString("F2"),
				", stockLead=",
				float.IsNaN(num3) ? "n/a" : num3.ToString("F2"),
				", donorRot=",
				null
			};
			Vector3 eulerAngles = val6.eulerAngles;
			array[15] = eulerAngles.ToString("F0");
			log2.LogInfo((object)string.Concat(array));
		}
		return true;
	}

	private static void RemoveHighLiftDevices(GameObject clone)
	{
		try
		{
			HighLiftDevice[] componentsInChildren = clone.GetComponentsInChildren<HighLiftDevice>(true);
			int num = 0;
			if (componentsInChildren != null)
			{
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					if (!((Object)(object)componentsInChildren[i] == (Object)null))
					{
						Object.Destroy((Object)(object)componentsInChildren[i]);
						num++;
					}
				}
			}
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] HighLiftDevice components removed=" + num));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogWarning((object)("[C75VTOL] RemoveHighLiftDevices: " + ex.Message));
			}
		}
	}

	private static void ConfigureAutoHover(GameObject clone)
	{
		try
		{
			ControlsFilter componentInChildren = clone.GetComponentInChildren<ControlsFilter>(true);
			if ((Object)(object)componentInChildren == (Object)null)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)"[C75VTOL] template ControlsFilter not found");
				}
				return;
			}
			FieldInfo fieldInfo = VtolGear.FindField(typeof(ControlsFilter), "minSpeed");
			FieldInfo fieldInfo2 = VtolGear.FindField(typeof(ControlsFilter), "minAlt");
			if (fieldInfo != null)
			{
				fieldInfo.SetValue(componentInChildren, 0f);
			}
			if (fieldInfo2 != null)
			{
				fieldInfo2.SetValue(componentInChildren, 0f);
			}
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)"[C75VTOL] ControlsFilter minSpeed/minAlt -> 0/0 (AutoHover gate opened)");
			}
			FieldInfo fieldInfo3 = VtolGear.FindField(typeof(ControlsFilter), "autoHover");
			object obj = ((fieldInfo3 != null) ? fieldInfo3.GetValue(componentInChildren) : null);
			if (obj == null)
			{
				ManualLogSource log3 = C75VtolPlugin.Log;
				if (log3 != null)
				{
					log3.LogWarning((object)"[C75VTOL] AutoHover sub-object not found");
				}
				return;
			}
			Type type = obj.GetType();
			SetMember(type, obj, "Enabled", true);
			SetMember(type, obj, "setFlightAssistOff", false);
			SetMember(type, obj, "customAxis1Position", 1f);
			SetMember(type, obj, "customAxisSlowDown", 0f);
			SetMember(type, obj, "errorGain", 0.1f);
			SetMember(type, obj, "sensitivity", 0f);
			SetMember(type, obj, "hoverBaseThrottle", 0.2f);
			SetMember(type, obj, "climbSensitivity", 8f);
			SetMember(type, obj, "correctionStrength", 0f);
			SetMember(type, obj, "maxSpeed", 20f);
			SetPid(type, obj, "attitudePIDFactors", 0.3f, 0.001f, 0.2f);
			SetPid(type, obj, "altitudePIDFactors", 0.01f, 0.0001f, 0.01f);
			ManualLogSource log4 = C75VtolPlugin.Log;
			if (log4 != null)
			{
				log4.LogInfo((object)"[C75VTOL] template AutoHover pre-configured");
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log5 = C75VtolPlugin.Log;
			if (log5 != null)
			{
				log5.LogWarning((object)("[C75VTOL] ConfigureAutoHover: " + ex.Message));
			}
		}
	}

	private static void SetMember(Type t, object target, string name, object value)
	{
		FieldInfo field = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null)
		{
			field.SetValue(target, value);
			return;
		}
		PropertyInfo property = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property != null && property.CanWrite)
		{
			property.SetValue(target, value);
		}
	}

	private static void SetPid(Type t, object target, string fieldName, float p, float i, float d)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected Obj, but got Unknown
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		FieldInfo field = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return;
		}
		object value = field.GetValue(target);
		if (value == null)
		{
			field.SetValue(target, (object?)new PIDFactors(p, i, d));
			return;
		}
		FieldInfo fieldInfo = VtolGear.FindField(typeof(PIDFactors), "PID");
		if (fieldInfo != null)
		{
			fieldInfo.SetValue(value, (object)new Vector3(p, i, d));
		}
	}
}
