using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace C75Vtol;

internal static class VtolGear
{
	public const float TailOffsetFactor = 0.75f;

	public const float TailLiftMeters = 0.25f;

	public const float TailForwardFallback = 5.17f;

	public const float TailBackOffMeters = 1.5f;

	public const float TailBelowSign = -1f;

	public const float HingeSpring = 20000000f;

	public const float HingeDamp = 900000f;

	public const float HingeBreakStrength = 1E+12f;

	public const string HingeRootName = "vtol_hinges";

	public const string HingeAnchorPrefix = "vtol_hinge_";

	private static FieldInfo turbofanPartField;

	private static FieldInfo attachInfoField;

	public static float MeshForwardEdgeLocal(Transform root, MeshFilter mf)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)root == (Object)null || (Object)(object)mf == (Object)null || (Object)(object)mf.sharedMesh == (Object)null)
		{
			return float.NaN;
		}
		Bounds bounds = mf.sharedMesh.bounds;
		float num = float.NegativeInfinity;
		for (int i = 0; i < 8; i++)
		{
			Vector3 val = bounds.center + new Vector3(((i & 1) == 0) ? (0f - bounds.extents.x) : bounds.extents.x, ((i & 2) == 0) ? (0f - bounds.extents.y) : bounds.extents.y, ((i & 4) == 0) ? (0f - bounds.extents.z) : bounds.extents.z);
			float z = root.InverseTransformPoint(((Component)mf).transform.TransformPoint(val)).z;
			if (z > num)
			{
				num = z;
			}
		}
		return num;
	}

	public static float ComputeStockLeadOffset(Transform root, Transform donor)
	{
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)root == (Object)null || (Object)(object)donor == (Object)null || (Object)(object)donor.parent == (Object)null)
		{
			return float.NaN;
		}
		MeshFilter val = ((Component)donor.parent).GetComponent<MeshFilter>();
		if ((Object)(object)val == (Object)null)
		{
			MeshFilter[] componentsInChildren = ((Component)donor.parent).GetComponentsInChildren<MeshFilter>(true);
			foreach (MeshFilter val2 in componentsInChildren)
			{
				if (!((Object)(object)val2 == (Object)null) && !((Object)(object)val2.sharedMesh == (Object)null) && ((Object)val2).name.IndexOf("_LOD", StringComparison.OrdinalIgnoreCase) < 0)
				{
					val = val2;
					break;
				}
			}
		}
		if ((Object)(object)val == (Object)null || (Object)(object)val.sharedMesh == (Object)null)
		{
			return float.NaN;
		}
		float num = MeshForwardEdgeLocal(root, val);
		if (float.IsNaN(num))
		{
			return float.NaN;
		}
		return root.InverseTransformPoint(MeshCenter(donor)).z - num;
	}

	public static void HideLodObjects(GameObject clone)
	{
		if ((Object)(object)clone == (Object)null)
		{
			return;
		}
		int num = 0;
		Transform[] componentsInChildren = clone.GetComponentsInChildren<Transform>(true);
		foreach (Transform val in componentsInChildren)
		{
			if ((Object)(object)val == (Object)null || ((Object)val).name.IndexOf("_LOD", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			MeshRenderer[] componentsInChildren2 = ((Component)val).GetComponentsInChildren<MeshRenderer>(true);
			foreach (MeshRenderer val2 in componentsInChildren2)
			{
				if ((Object)(object)val2 != (Object)null)
				{
					((Renderer)val2).enabled = false;
				}
			}
			Renderer[] components = ((Component)val).GetComponents<Renderer>();
			foreach (Renderer val3 in components)
			{
				if ((Object)(object)val3 != (Object)null)
				{
					val3.enabled = false;
				}
			}
			((Component)val).gameObject.SetActive(false);
			num++;
		}
		ManualLogSource log = C75VtolPlugin.Log;
		if (log != null)
		{
			log.LogInfo((object)("[C75VTOL] tail engine LOD objects hidden=" + num));
		}
	}

	public static Transform FindEngineRoot(Transform tf, Transform root)
	{
		Transform val = tf;
		for (int i = 0; i < 6; i++)
		{
			if (!((Object)(object)val != (Object)null))
			{
				break;
			}
			if (!((Object)(object)val != (Object)(object)root))
			{
				break;
			}
			if (((Object)val).name.StartsWith("engine", StringComparison.OrdinalIgnoreCase))
			{
				return val;
			}
			if (((Object)val).name.StartsWith("vtol_", StringComparison.OrdinalIgnoreCase))
			{
				return val;
			}
			val = val.parent;
		}
		if (!((Object)(object)tf != (Object)null) || !((Object)(object)tf.parent != (Object)(object)root))
		{
			return null;
		}
		return tf.parent;
	}

	public static Vector3 MeshCenter(Transform t)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		MeshFilter val = ((Component)t).GetComponent<MeshFilter>();
		if ((Object)(object)val == (Object)null)
		{
			val = ((Component)t).GetComponentInChildren<MeshFilter>(true);
		}
		if ((Object)(object)val == (Object)null || (Object)(object)val.sharedMesh == (Object)null)
		{
			return t.position;
		}
		Transform transform = ((Component)val).transform;
		Bounds bounds = val.sharedMesh.bounds;
		return transform.TransformPoint(bounds.center);
	}

	public static float MeshHalfHeight(Transform t)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		MeshFilter val = ((Component)t).GetComponent<MeshFilter>();
		if ((Object)(object)val == (Object)null)
		{
			val = ((Component)t).GetComponentInChildren<MeshFilter>(true);
		}
		if ((Object)(object)val == (Object)null || (Object)(object)val.sharedMesh == (Object)null)
		{
			return 1f;
		}
		Bounds bounds = val.sharedMesh.bounds;
		return bounds.extents.y * Mathf.Abs(((Component)val).transform.lossyScale.y);
	}

	public static Transform FindElevator(GameObject owner, string side)
	{
		ControlSurface[] componentsInChildren = owner.GetComponentsInChildren<ControlSurface>(true);
		if (componentsInChildren != null)
		{
			Transform val = null;
			ControlSurface[] array = componentsInChildren;
			foreach (ControlSurface val2 in array)
			{
				if ((Object)(object)val2 == (Object)null)
				{
					continue;
				}
				string name = ((Object)((Component)val2).gameObject).name;
				if (name.StartsWith("elevator", StringComparison.OrdinalIgnoreCase) && name.EndsWith(side, StringComparison.OrdinalIgnoreCase))
				{
					if (name.Length <= 10)
					{
						return ((Component)val2).transform;
					}
					if ((Object)(object)val == (Object)null)
					{
						val = ((Component)val2).transform;
					}
				}
			}
			if ((Object)(object)val != (Object)null)
			{
				return val;
			}
		}
		Transform[] componentsInChildren2 = owner.GetComponentsInChildren<Transform>(true);
		foreach (Transform val3 in componentsInChildren2)
		{
			if ((Object)(object)val3 != (Object)null && string.Equals(((Object)val3).name, "elevator_" + side, StringComparison.OrdinalIgnoreCase))
			{
				return val3;
			}
		}
		return null;
	}

	public static MeshFilter FindElevatorMesh(Transform elevator)
	{
		MeshFilter val = null;
		MeshFilter[] componentsInChildren = ((Component)elevator).GetComponentsInChildren<MeshFilter>(true);
		foreach (MeshFilter val2 in componentsInChildren)
		{
			if (!((Object)(object)val2 == (Object)null) && !((Object)(object)val2.sharedMesh == (Object)null))
			{
				if (((Object)val2).name.IndexOf("visible", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return val2;
				}
				if ((Object)(object)val == (Object)null)
				{
					val = val2;
				}
			}
		}
		return val;
	}

	public static Transform FindMountHost(Transform elevator)
	{
		if ((Object)(object)elevator == (Object)null)
		{
			return null;
		}
		Transform parent = elevator.parent;
		for (int i = 0; i < 6; i++)
		{
			if (!((Object)(object)parent != (Object)null))
			{
				break;
			}
			if ((Object)(object)((Component)parent).GetComponent<AeroPart>() != (Object)null && (Object)(object)((Component)parent).GetComponent<ControlSurface>() == (Object)null)
			{
				return parent;
			}
			parent = parent.parent;
		}
		if (!((Object)(object)elevator.parent != (Object)null))
		{
			return elevator;
		}
		return elevator.parent;
	}

	public static Transform FindOrCreateHingeRoot(Transform root)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		Transform val = root.Find("vtol_hinges");
		if ((Object)(object)val != (Object)null)
		{
			return val;
		}
		GameObject val2 = new GameObject("vtol_hinges");
		val2.transform.SetParent(root, false);
		val2.transform.localPosition = Vector3.zero;
		val2.transform.localRotation = Quaternion.identity;
		val2.transform.localScale = Vector3.one;
		return val2.transform;
	}

	public static Transform CreateHingeAnchor(Transform root, string engineName, Vector3 worldCenter)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		Transform val = FindOrCreateHingeRoot(root);
		GameObject val2 = new GameObject("vtol_hinge_axis_" + engineName);
		val2.transform.SetParent(val, false);
		val2.transform.position = worldCenter;
		val2.transform.rotation = root.rotation * Quaternion.Euler(0f, -90f, 0f);
		val2.transform.localScale = Vector3.one;
		GameObject val3 = new GameObject("vtol_hinge_" + engineName);
		val3.transform.SetParent(val2.transform, false);
		val3.transform.localPosition = Vector3.zero;
		val3.transform.localRotation = Quaternion.identity;
		val3.transform.localScale = Vector3.one;
		return val3.transform;
	}

	public static Transform FindHingeAnchor(Transform root, string engineName)
	{
		Transform val = root.Find("vtol_hinges");
		if ((Object)(object)val == (Object)null)
		{
			return null;
		}
		Transform val2 = val.Find("vtol_hinge_axis_" + engineName);
		if ((Object)(object)val2 == (Object)null)
		{
			return null;
		}
		return val2.Find("vtol_hinge_" + engineName);
	}

	public static int CountAnchors(Transform root)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected Obj, but got Unknown
		Transform val = (((Object)(object)root != (Object)null) ? root.Find("vtol_hinges") : null);
		if ((Object)(object)val == (Object)null)
		{
			return 0;
		}
		int num = 0;
		foreach (Transform item in val)
		{
			Transform val2 = item;
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			foreach (Transform item2 in val2)
			{
				Transform val3 = item2;
				if ((Object)(object)val3 != (Object)null && ((Object)val3).name.StartsWith("vtol_hinge_", StringComparison.OrdinalIgnoreCase))
				{
					num++;
				}
			}
		}
		return num;
	}

	public static List<AeroPart> GetEngineParts(Aircraft ac)
	{
		List<AeroPart> list = new List<AeroPart>();
		if ((Object)(object)ac == (Object)null)
		{
			return list;
		}
		try
		{
			if (turbofanPartField == null)
			{
				turbofanPartField = FindField(typeof(Turbofan), "part");
			}
			List<IEngine> engineStates = ac.engineStates;
			if (engineStates != null)
			{
				for (int i = 0; i < engineStates.Count; i++)
				{
					IEngine val = engineStates[i];
					Turbofan val2 = (Turbofan)(object)((val is Turbofan) ? val : null);
					if (!((Object)(object)val2 == (Object)null))
					{
						object? obj;
						if (!(turbofanPartField != null))
						{
							obj = null;
						}
						else
						{
							object? value = turbofanPartField.GetValue(val2);
							obj = ((value is AeroPart) ? value : null);
						}
						AeroPart val3 = (AeroPart)obj;
						if ((Object)(object)val3 != (Object)null && !list.Contains(val3))
						{
							list.Add(val3);
						}
					}
				}
			}
			if (list.Count == 0 && ((Unit)ac).partLookup != null)
			{
				for (int j = 0; j < ((Unit)ac).partLookup.Count; j++)
				{
					UnitPart val4 = ((Unit)ac).partLookup[j];
					AeroPart val5 = (AeroPart)(object)((val4 is AeroPart) ? val4 : null);
					if ((Object)(object)val5 == (Object)null)
					{
						continue;
					}
					Turbofan[] componentsInChildren = ((Component)val5).GetComponentsInChildren<Turbofan>(true);
					foreach (Turbofan val6 in componentsInChildren)
					{
						if (!((Object)(object)val6 == (Object)null))
						{
							object? obj2;
							if (!(turbofanPartField != null))
							{
								obj2 = null;
							}
							else
							{
								object? value2 = turbofanPartField.GetValue(val6);
								obj2 = ((value2 is UnitPart) ? value2 : null);
							}
							if (obj2 == val5 && !list.Contains(val5))
							{
								list.Add(val5);
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[C75VTOL] GetEngineParts: " + ex.Message));
			}
		}
		return list;
	}

	public static UnitPart GetTurbofanPart(Turbofan tf)
	{
		if ((Object)(object)tf == (Object)null)
		{
			return null;
		}
		try
		{
			if (turbofanPartField == null)
			{
				turbofanPartField = FindField(typeof(Turbofan), "part");
			}
			object? result;
			if (!(turbofanPartField != null))
			{
				result = null;
			}
			else
			{
				object? value = turbofanPartField.GetValue(tf);
				result = ((value is UnitPart) ? value : null);
			}
			return (UnitPart)result;
		}
		catch
		{
			return null;
		}
	}

	public static AeroPart GetParentPart(UnitPart part)
	{
		try
		{
			if (attachInfoField == null)
			{
				attachInfoField = FindField(typeof(UnitPart), "attachInfo");
			}
			if (attachInfoField == null || (Object)(object)part == (Object)null)
			{
				return null;
			}
			object value = attachInfoField.GetValue(part);
			if (value == null)
			{
				return null;
			}
			FieldInfo field = value.GetType().GetField("ParentPart", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			object? result;
			if (!(field != null))
			{
				result = null;
			}
			else
			{
				object? value2 = field.GetValue(value);
				result = ((value2 is AeroPart) ? value2 : null);
			}
			return (AeroPart)result;
		}
		catch
		{
			return null;
		}
	}

	public static void RefreshAttachInfo(UnitPart part, Transform anchor)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (attachInfoField == null)
			{
				attachInfoField = FindField(typeof(UnitPart), "attachInfo");
			}
			if (attachInfoField == null || (Object)(object)part == (Object)null || (Object)(object)anchor == (Object)null)
			{
				return;
			}
			object value = attachInfoField.GetValue(part);
			if (value != null)
			{
				Type type = value.GetType();
				FieldInfo field = type.GetField("LocalPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				FieldInfo field2 = type.GetField("LocalRotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null)
				{
					field.SetValue(value, anchor.InverseTransformPoint(((Component)part).transform.position));
				}
				if (field2 != null)
				{
					field2.SetValue(value, Quaternion.Inverse(anchor.rotation) * ((Component)part).transform.rotation);
				}
				attachInfoField.SetValue(part, value);
			}
		}
		catch
		{
		}
	}

	public static void ClearJoints(GameObject go)
	{
		AeroPart[] componentsInChildren = go.GetComponentsInChildren<AeroPart>(true);
		foreach (AeroPart val in componentsInChildren)
		{
			try
			{
				FieldInfo fieldInfo = FindField(((object)val).GetType(), "joints");
				if (!(fieldInfo == null))
				{
					Type elementType = fieldInfo.FieldType.GetElementType();
					if (elementType != null)
					{
						fieldInfo.SetValue(val, Array.CreateInstance(elementType, 0));
					}
				}
			}
			catch (Exception ex)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] ClearJoints: " + ex.Message));
				}
			}
		}
	}

	internal static FieldInfo FindField(Type t, string name)
	{
		while (t != null)
		{
			FieldInfo field = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field;
			}
			t = t.BaseType;
		}
		return null;
	}
}
