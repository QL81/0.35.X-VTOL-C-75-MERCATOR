using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using Rewired;
using UnityEngine;

namespace C75Vtol;

public sealed class C75VtolController : MonoBehaviour
{
	private sealed class TiltRig
	{
		public AeroPart part;

		public AeroPart connected;

		public Transform anchor;

		public string label;

		public float sideSign;

		public bool isTail;
	}

	private const float TiltMaxDeg = 100f;

	private const float TiltRateDeg = 40f;

	private const float AutoTiltRateDeg = 70f;

	private const float AutoHoverTiltDeg = 90f;

	private const float TiltVectorMaxDeg = 12f;

	private const float TiltVectorPitchDeg = 10f;

	private const float TiltVectorYawDeg = 10f;

	private const float ThrustToWeightRatio = 1.18f;

	private const float DiffPitchGain = 0.45f;

	private const float DiffRollGain = 0.45f;

	private const float DiffYawGain = 0.45f;

	private const float KpAttitude = 2.4f;

	private const float KdAttitude = 3.2f;

	private const float ControlAccel = 1.1f;

	private const float YawAccel = 0.6f;

	private const float YawDamp = 2.5f;

	private const float AssistStartDeg = 12f;

	private const float AssistFullDeg = 60f;

	private readonly List<TiltRig> rigs = new List<TiltRig>();

	private Aircraft aircraft;

	private ControlInputs inputs;

	private bool built;

	private float tiltAngle;

	private bool leverErrorLogged;

	private bool tiltErrorLogged;

	private bool loggedMissingPivots;

	private float nextRuntimeBuildTime;

	private bool thrustScaled;

	private readonly List<Turbofan> diffFans = new List<Turbofan>();

	private readonly List<float> diffBase = new List<float>();

	private readonly List<float> diffSide = new List<float>();

	private readonly List<bool> diffTail = new List<bool>();

	private bool diffReady;

	private bool diffLogged;

	private float[] tiltOffsets;

	private bool autoTiltLogged;

	private bool collisionImmunityDone;

	private bool detachHooked;

	private float autoHoldFactor = 1f;

	private object flyByWireObj;

	private FieldInfo flyByWireEnabledField;

	private bool flyByWireResolved;

	private bool fbwLoggedState;

	private bool fbwLoggedOnce;

	private const float AutoHoverVertVelGain = 1.6f;

	private const float AutoHoverVertMaxFrac = 0.25f;

	private const float AutoHoverLatGain = 0.9f;

	private const float AutoHoverMaxLatAccel = 2.2f;

	private const float AutoHoverGainBoost = 1.35f;

	private const float KpYawHold = 1.5f;

	private const float KiAttitude = 0.5f;

	private const float AttIntMax = 0.25f;

	private const float AutoHoverStickDeadband = 0.04f;

	private const float AttLogInterval = 1f;

	private bool autoHoverPrev;

	private float holdHeadingDeg;

	private float pitchInt;

	private float rollInt;

	private float nextAttLogTime;

	private UnitPart[] airframeParts;

	private bool airframePartsCached;

	private float hoverAssistLevel;

	private float hoverCmdPitch;

	private float hoverCmdRoll;

	private float hoverCmdYaw;

	private static float HeadingDeg(Transform tr)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		Vector3 forward = tr.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude < 0.0001f)
		{
			return 0f;
		}
		return Mathf.Atan2(forward.x, forward.z) * 57.29578f;
	}

	private void Start()
	{
		TryInit();
	}

	private void TryInit()
	{
		if (built)
		{
			return;
		}
		try
		{
			if ((Object)(object)aircraft == (Object)null)
			{
				aircraft = ((Component)this).GetComponent<Aircraft>();
			}
			if ((Object)(object)aircraft == (Object)null || (Object)(object)((Component)aircraft).transform == (Object)null)
			{
				return;
			}
			if (inputs == null)
			{
				inputs = aircraft.GetInputs();
			}
			ScanRigs();
			if (rigs.Count == 0)
			{
				if (Time.unscaledTime < nextRuntimeBuildTime)
				{
					return;
				}
				nextRuntimeBuildTime = Time.unscaledTime + 1f;
				if (!loggedMissingPivots)
				{
					loggedMissingPivots = true;
					DumpHierarchy(aircraft);
				}
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] no usable engine hinges on " + ((Object)aircraft).name + " — building hinge anchors at runtime"));
				}
				RuntimeVtolBuilder.EnsureHinges(aircraft);
				ScanRigs();
			}
			if (rigs.Count == 0)
			{
				return;
			}
			built = true;
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)("[C75VTOL] controller ready on " + ((Object)aircraft).name + ": " + rigs.Count + " tilt hinges (" + string.Join(", ", rigs.Select((TiltRig r) => r.label)) + ")"));
			}
			ApplyThrustScale();
			ApplyEngineCollisionImmunity();
			HookDetachLogging();
			ResolveFlyByWire();
			CacheAirframeParts();
		}
		catch (Exception ex)
		{
			ManualLogSource log3 = C75VtolPlugin.Log;
			if (log3 != null)
			{
				log3.LogError((object)("[C75VTOL] TryInit: " + ex));
			}
		}
	}

	private void CacheAirframeParts()
	{
		try
		{
			List<UnitPart> partLookup = ((Unit)aircraft).partLookup;
			airframeParts = ((partLookup != null && partLookup.Count > 0) ? partLookup.ToArray() : null);
			airframePartsCached = true;
			int num = 0;
			if (airframeParts != null)
			{
				for (int i = 0; i < airframeParts.Length; i++)
				{
					UnitPart val = airframeParts[i];
					if ((Object)(object)val != (Object)null && (Object)(object)val.rb != (Object)null)
					{
						num++;
					}
				}
			}
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] v0.15 airframe rbs cached: " + num + " / " + ((airframeParts != null) ? airframeParts.Length : 0) + " parts have an rb"));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogWarning((object)("[C75VTOL] CacheAirframeParts: " + ex.Message));
			}
		}
	}

	private void AddAirframeTorque(Vector3 localAccel)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Vector3 val = ((Component)aircraft).transform.TransformDirection(localAccel);
			Rigidbody rb = ((Unit)aircraft).rb;
			bool flag = false;
			UnitPart[] array = airframeParts;
			if (array != null)
			{
				HashSet<Rigidbody> hashSet = new HashSet<Rigidbody>();
				foreach (UnitPart val2 in array)
				{
					if ((Object)(object)val2 == (Object)null)
					{
						continue;
					}
					Rigidbody rb2 = val2.rb;
					if ((Object)(object)rb2 == (Object)null)
					{
						continue;
					}
					bool flag2 = false;
					try
					{
						flag2 = val2.IsDetached();
					}
					catch
					{
					}
					if (!flag2)
					{
						if ((Object)(object)rb2 == (Object)(object)rb)
						{
							flag = true;
						}
						if (hashSet.Add(rb2))
						{
							rb2.AddTorque(val, (ForceMode)5);
						}
					}
				}
			}
			if ((Object)(object)rb != (Object)null && !flag)
			{
				rb.AddTorque(val, (ForceMode)5);
			}
		}
		catch (Exception ex)
		{
			if (!airframePartsCached)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] AddAirframeTorque: " + ex.Message));
				}
			}
		}
	}

	private void AddAirframeForce(Vector3 worldAccel)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Rigidbody rb = ((Unit)aircraft).rb;
			bool flag = false;
			UnitPart[] array = airframeParts;
			if (array != null)
			{
				HashSet<Rigidbody> hashSet = new HashSet<Rigidbody>();
				foreach (UnitPart val in array)
				{
					if ((Object)(object)val == (Object)null)
					{
						continue;
					}
					Rigidbody rb2 = val.rb;
					if ((Object)(object)rb2 == (Object)null)
					{
						continue;
					}
					bool flag2 = false;
					try
					{
						flag2 = val.IsDetached();
					}
					catch
					{
					}
					if (!flag2)
					{
						if ((Object)(object)rb2 == (Object)(object)rb)
						{
							flag = true;
						}
						if (hashSet.Add(rb2))
						{
							rb2.AddForce(worldAccel, (ForceMode)5);
						}
					}
				}
			}
			if ((Object)(object)rb != (Object)null && !flag)
			{
				rb.AddForce(worldAccel, (ForceMode)5);
			}
		}
		catch
		{
		}
	}

	private void ApplyEngineCollisionImmunity()
	{
		if (collisionImmunityDone)
		{
			return;
		}
		try
		{
			List<UnitPart> partLookup = ((Unit)aircraft).partLookup;
			if (partLookup == null || partLookup.Count == 0)
			{
				return;
			}
			int num = 0;
			for (int i = 0; i < rigs.Count; i++)
			{
				TiltRig tiltRig = rigs[i];
				if (tiltRig == null || (Object)(object)tiltRig.part == (Object)null)
				{
					continue;
				}
				Collider[] componentsInChildren = ((Component)tiltRig.part).GetComponentsInChildren<Collider>(true);
				if (componentsInChildren == null || componentsInChildren.Length == 0)
				{
					continue;
				}
				for (int j = 0; j < partLookup.Count; j++)
				{
					UnitPart val = partLookup[j];
					if ((Object)(object)val == (Object)null || (object)val == tiltRig.part)
					{
						continue;
					}
					Collider[] componentsInChildren2 = ((Component)val).GetComponentsInChildren<Collider>(true);
					if (componentsInChildren2 == null)
					{
						continue;
					}
					for (int k = 0; k < componentsInChildren.Length; k++)
					{
						if ((Object)(object)componentsInChildren[k] == (Object)null)
						{
							continue;
						}
						for (int l = 0; l < componentsInChildren2.Length; l++)
						{
							if (!((Object)(object)componentsInChildren2[l] == (Object)null))
							{
								Physics.IgnoreCollision(componentsInChildren[k], componentsInChildren2[l], true);
								num++;
							}
						}
					}
				}
			}
			collisionImmunityDone = true;
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] engine collision immunity: " + num + " collider pairs ignored"));
			}
		}
		catch (Exception ex)
		{
			collisionImmunityDone = true;
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogWarning((object)("[C75VTOL] ApplyEngineCollisionImmunity: " + ex.Message));
			}
		}
	}

	private void HookDetachLogging()
	{
		if (detachHooked)
		{
			return;
		}
		detachHooked = true;
		try
		{
			for (int i = 0; i < rigs.Count; i++)
			{
				TiltRig tiltRig = rigs[i];
				if (tiltRig == null || (Object)(object)tiltRig.part == (Object)null)
				{
					continue;
				}
				string nm = tiltRig.label;
				((UnitPart)tiltRig.part).OnDetach += (UnitPart p) =>
				{
					ManualLogSource log2 = C75VtolPlugin.Log;
					if (log2 != null)
					{
						log2.LogWarning((object)("[C75VTOL] engine DETACHED: " + nm));
					}
				};
				((UnitPart)tiltRig.part).onJointBroken += (UnitPart p) =>
				{
					ManualLogSource log2 = C75VtolPlugin.Log;
					if (log2 != null)
					{
						log2.LogWarning((object)("[C75VTOL] engine JOINT BROKEN: " + nm));
					}
				};
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[C75VTOL] HookDetachLogging: " + ex.Message));
			}
		}
	}

	private void ResolveFlyByWire()
	{
		if (flyByWireResolved)
		{
			return;
		}
		try
		{
			ControlsFilter controlsFilter = aircraft.GetControlsFilter();
			if ((Object)(object)controlsFilter == (Object)null)
			{
				return;
			}
			FieldInfo fieldInfo = VtolGear.FindField(typeof(ControlsFilter), "flyByWire");
			if (fieldInfo == null)
			{
				return;
			}
			flyByWireObj = fieldInfo.GetValue(controlsFilter);
			if (flyByWireObj != null)
			{
				flyByWireEnabledField = flyByWireObj.GetType().GetField("Enabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (!(flyByWireEnabledField == null))
				{
					flyByWireResolved = true;
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[C75VTOL] ResolveFlyByWire: " + ex.Message));
			}
		}
	}

	private void UpdateFlyByWireGate()
	{
		if (flyByWireEnabledField == null || flyByWireObj == null)
		{
			return;
		}
		try
		{
			bool flag = false;
			try
			{
				flag = aircraft.IsAutoHoverEnabled();
			}
			catch
			{
			}
			bool flag2 = !flag && tiltAngle < 6f && ((Unit)aircraft).speed >= 25f;
			if ((bool)flyByWireEnabledField.GetValue(flyByWireObj) == flag2)
			{
				return;
			}
			flyByWireEnabledField.SetValue(flyByWireObj, flag2);
			if (!fbwLoggedOnce || fbwLoggedState != flag2)
			{
				fbwLoggedOnce = true;
				fbwLoggedState = flag2;
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("[C75VTOL] fly-by-wire gate -> " + (flag2 ? "ENABLED (forward flight)" : "DISABLED (hover / tilted)")));
				}
			}
		}
		catch
		{
		}
	}

	private void ScanRigs()
	{
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		rigs.Clear();
		Transform transform = ((Component)aircraft).transform;
		List<AeroPart> engineParts = VtolGear.GetEngineParts(aircraft);
		for (int i = 0; i < engineParts.Count; i++)
		{
			AeroPart val = engineParts[i];
			if ((Object)(object)val == (Object)null)
			{
				continue;
			}
			string name = ((Object)((Component)val).gameObject).name;
			Transform val2 = VtolGear.FindHingeAnchor(transform, name);
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			AeroPart parentPart = VtolGear.GetParentPart((UnitPart)(object)val);
			if ((Object)(object)parentPart == (Object)null)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] engine " + name + " has no attachInfo.ParentPart — hinge skipped"));
				}
				continue;
			}
			float x = ((Component)aircraft).transform.InverseTransformPoint(((Component)val).transform.position).x;
			rigs.Add(new TiltRig
			{
				part = val,
				connected = parentPart,
				anchor = val2,
				label = name,
				sideSign = ((x < 0f) ? 1f : (-1f)),
				isTail = name.StartsWith("vtol_tail_engine", StringComparison.OrdinalIgnoreCase)
			});
		}
	}

	private void ApplyThrustScale()
	{
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		if (thrustScaled || (Object)(object)aircraft == (Object)null)
		{
			return;
		}
		try
		{
			float num = 0f;
			if (((Unit)aircraft).partLookup != null)
			{
				for (int i = 0; i < ((Unit)aircraft).partLookup.Count; i++)
				{
					UnitPart val = ((Unit)aircraft).partLookup[i];
					if ((Object)(object)val != (Object)null)
					{
						num += val.mass;
					}
				}
			}
			if (num <= 1f && (Object)(object)((Unit)aircraft).rb != (Object)null)
			{
				num = ((Unit)aircraft).rb.mass;
			}
			if (num <= 1f)
			{
				return;
			}
			float num2 = num * Mathf.Abs(Physics.gravity.y);
			float num3 = 1.18f * num2;
			Transform transform = ((Component)aircraft).transform;
			Vector3 val2;
			try
			{
				val2 = ((Unit)aircraft).GetCenterOfMass();
			}
			catch
			{
				val2 = (((Object)(object)((Unit)aircraft).rb != (Object)null) ? ((Unit)aircraft).rb.worldCenterOfMass : transform.position);
			}
			if (val2 == Vector3.zero && (Object)(object)((Unit)aircraft).rb != (Object)null)
			{
				val2 = ((Unit)aircraft).rb.worldCenterOfMass;
			}
			float z = transform.InverseTransformPoint(val2).z;
			List<Turbofan> list = new List<Turbofan>();
			List<float> list2 = new List<float>();
			List<float> list3 = new List<float>();
			List<bool> list4 = new List<bool>();
			float num4 = 0f;
			List<IEngine> engineStates = aircraft.engineStates;
			if (engineStates != null)
			{
				for (int j = 0; j < engineStates.Count; j++)
				{
					IEngine val3 = engineStates[j];
					Turbofan val4 = (Turbofan)(object)((val3 is Turbofan) ? val3 : null);
					if (!((Object)(object)val4 == (Object)null))
					{
						UnitPart turbofanPart = VtolGear.GetTurbofanPart(val4);
						Transform val5 = (((Object)(object)turbofanPart != (Object)null) ? ((Component)turbofanPart).transform : ((Component)val4).transform);
						Vector3 val6 = transform.InverseTransformPoint(val5.position);
						float z2 = val6.z;
						bool flag = (Object)(object)turbofanPart != (Object)null && ((Object)((Component)turbofanPart).gameObject).name.StartsWith("vtol_tail_engine", StringComparison.OrdinalIgnoreCase);
						if (!flag && z2 < z - 8f)
						{
							flag = true;
						}
						list.Add(val4);
						list2.Add(z2);
						list3.Add(val6.x);
						list4.Add(flag);
						num4 += val4.GetMaxThrust();
					}
				}
			}
			if (list.Count == 0 || num4 <= 0.01f)
			{
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("[C75VTOL] thrust scale: no turbofans found yet (engineStates=" + (engineStates?.Count ?? 0) + ")"));
				}
				return;
			}
			int num5 = 0;
			int num6 = 0;
			float num7 = 0f;
			float num8 = 0f;
			for (int k = 0; k < list.Count; k++)
			{
				if (list4[k])
				{
					num6++;
					num8 += list2[k];
				}
				else
				{
					num5++;
					num7 += list2[k];
				}
			}
			float num9 = ((num5 > 0) ? (num7 / (float)num5) : 0f);
			float num10 = ((num6 > 0) ? (num8 / (float)num6) : 0f);
			float num11 = num3 * ((float)num5 / (float)list.Count);
			float num12 = num3 * ((float)num6 / (float)list.Count);
			if (num5 > 0 && num6 > 0)
			{
				float num13 = num9 - z;
				float num14 = num10 - z;
				if (num13 > 0.05f && num14 < -0.05f)
				{
					float num15 = num13 - num14;
					num11 = num3 * (0f - num14) / num15;
					num12 = num3 * num13 / num15;
				}
			}
			float num16 = ((num5 > 0) ? (num11 / (float)num5) : 0f);
			float num17 = ((num6 > 0) ? (num12 / (float)num6) : 0f);
			for (int l = 0; l < list.Count; l++)
			{
				float num18 = (list4[l] ? num17 : num16);
				float num19 = list[l].GetMaxThrust() - list[l].staticThrust;
				list[l].staticThrust = Mathf.Max(1000f, num18 - num19);
			}
			thrustScaled = true;
			diffFans.Clear();
			diffBase.Clear();
			diffSide.Clear();
			diffTail.Clear();
			for (int m = 0; m < list.Count; m++)
			{
				diffFans.Add(list[m]);
				diffBase.Add(list[m].staticThrust);
				diffSide.Add((list3[m] < 0f) ? 1f : (-1f));
				diffTail.Add(list4[m]);
			}
			diffReady = diffFans.Count > 0;
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)("[C75VTOL] thrust balance: mass=" + num.ToString("F0") + " kg, weight=" + num2.ToString("F0") + " N, total(" + 1.18f.ToString("F2") + " T/W)=" + num3.ToString("F0") + " N, zRef(CoM)=" + z.ToString("F2") + ", zWing=" + num9.ToString("F2") + ", zTail=" + num10.ToString("F2") + ", wingShare=" + ((num3 > 0f) ? (num11 / num3 * 100f).ToString("F0") : "0") + "%, tailShare=" + ((num3 > 0f) ? (num12 / num3 * 100f).ToString("F0") : "0") + "%, perWingEngine=" + num16.ToString("F0") + " N x" + num5 + ", perTailEngine=" + num17.ToString("F0") + " N x" + num6));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log3 = C75VtolPlugin.Log;
			if (log3 != null)
			{
				log3.LogWarning((object)("[C75VTOL] ApplyThrustScale failed: " + ex.Message));
			}
		}
	}

	private void ApplyDifferentialThrust()
	{
		if (!diffReady || diffFans.Count == 0 || inputs == null)
		{
			return;
		}
		try
		{
			float num = tiltAngle * (MathF.PI / 180f);
			float num2 = Mathf.Sin(num);
			float num3 = Mathf.Cos(num);
			float num4 = Mathf.Clamp(inputs.pitch + hoverCmdPitch * hoverAssistLevel, -1f, 1f);
			float num5 = Mathf.Clamp(inputs.roll + hoverCmdRoll * hoverAssistLevel, -1f, 1f);
			float num6 = Mathf.Clamp(inputs.yaw + hoverCmdYaw * hoverAssistLevel, -1f, 1f);
			int count = diffFans.Count;
			float[] array = new float[count];
			float num7 = 0f;
			float num8 = 0f;
			for (int i = 0; i < count; i++)
			{
				float num9 = 1f;
				num9 += 0.45f * num4 * num2 * (diffTail[i] ? 1f : (-1f));
				num9 += 0.45f * num5 * num2 * diffSide[i];
				num9 += 0.45f * num6 * num3 * diffSide[i];
				num9 = Mathf.Clamp(num9, 0.05f, 1.85f);
				array[i] = diffBase[i] * num9;
				num7 += array[i];
				num8 += diffBase[i];
			}
			float num10 = ((num7 > 0.0001f) ? (num8 / num7) : 1f);
			float num11 = autoHoldFactor;
			for (int j = 0; j < count; j++)
			{
				if ((Object)(object)diffFans[j] != (Object)null)
				{
					diffFans[j].staticThrust = array[j] * num10 * num11;
				}
			}
			if (diffLogged)
			{
				return;
			}
			diffLogged = true;
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] differential thrust ready: " + count + " engines, gains pitch=" + 0.45f + " roll=" + 0.45f + " yaw=" + 0.45f + ", base=" + string.Join(", ", diffBase.Select((float b) => b.ToString("F0"))) + ", tail=" + string.Join(",", diffTail.Select((bool t) => (!t) ? "0" : "1")) + ", side=" + string.Join(",", diffSide.Select((float s) => (!(s > 0f)) ? "R" : "L"))));
			}
		}
		catch (Exception ex)
		{
			if (!diffLogged)
			{
				diffLogged = true;
				ManualLogSource log2 = C75VtolPlugin.Log;
				if (log2 != null)
				{
					log2.LogWarning((object)("[C75VTOL] ApplyDifferentialThrust failed: " + ex.Message));
				}
			}
		}
	}

	private static void DumpHierarchy(Aircraft ac)
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			int num = 0;
			Transform[] componentsInChildren = ((Component)ac).GetComponentsInChildren<Transform>(true);
			foreach (Transform val in componentsInChildren)
			{
				if (!((Object)(object)val == (Object)null))
				{
					if (num >= 160)
					{
						stringBuilder.Append(", ...");
						break;
					}
					if (num > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(((Object)val).name);
					num++;
				}
			}
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("[C75VTOL] root hierarchy of " + ((Object)ac).name + " (" + num + " transforms): " + stringBuilder));
			}
			List<AeroPart> engineParts = VtolGear.GetEngineParts(ac);
			StringBuilder stringBuilder2 = new StringBuilder();
			foreach (AeroPart item in engineParts)
			{
				if (!((Object)(object)item == (Object)null))
				{
					AeroPart parentPart = VtolGear.GetParentPart((UnitPart)(object)item);
					if (stringBuilder2.Length > 0)
					{
						stringBuilder2.Append("; ");
					}
					stringBuilder2.Append(((Object)((Component)item).gameObject).name).Append(" parent=").Append(((Object)(object)parentPart != (Object)null) ? ((Object)((Component)parentPart).gameObject).name : "<null>")
						.Append(" anchor=")
						.Append(((Object)(object)VtolGear.FindHingeAnchor(((Component)ac).transform, ((Object)((Component)item).gameObject).name) != (Object)null) ? "yes" : "no")
						.Append(" simple=")
						.Append(item.HasSimplePhysics());
				}
			}
			ManualLogSource log2 = C75VtolPlugin.Log;
			if (log2 != null)
			{
				log2.LogWarning((object)("[C75VTOL] engines (" + engineParts.Count + "): " + stringBuilder2));
			}
			AircraftDefinition def = C75VtolPlugin.Def;
			if ((Object)(object)def != (Object)null && (Object)(object)((UnitDefinition)def).unitPrefab != (Object)null)
			{
				ManualLogSource log3 = C75VtolPlugin.Log;
				if (log3 != null)
				{
					log3.LogWarning((object)("[C75VTOL] template '" + ((Object)((UnitDefinition)def).unitPrefab).name + "' hinge anchors now=" + VtolGear.CountAnchors(((UnitDefinition)def).unitPrefab.transform)));
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log4 = C75VtolPlugin.Log;
			if (log4 != null)
			{
				log4.LogWarning((object)("[C75VTOL] DumpHierarchy failed: " + ex.Message));
			}
		}
	}

	private void FixedUpdate()
	{
		if (!built)
		{
			TryInit();
		}
		else if (!((Object)(object)aircraft == (Object)null) && !((Object)(object)((Component)aircraft).transform == (Object)null))
		{
			if (!thrustScaled)
			{
				ApplyThrustScale();
			}
			UpdateLever(Time.fixedDeltaTime);
			if (!flyByWireResolved)
			{
				ResolveFlyByWire();
			}
			UpdateFlyByWireGate();
			if ((Object)(object)((Unit)aircraft).rb != (Object)null && ((Unit)aircraft).LocalSim && inputs != null)
			{
				ApplyHoverAssist(inputs);
				ApplyAutoHoverHold();
			}
			else
			{
				hoverAssistLevel = 0f;
				hoverCmdPitch = (hoverCmdRoll = (hoverCmdYaw = 0f));
			}
			ComputeTiltOffsets();
			ApplyDifferentialThrust();
			ApplyTilt();
		}
	}

	private void Update()
	{
		if (built)
		{
			ApplyTilt();
		}
	}

	private void UpdateLever(float dt)
	{
		if (!GameManager.IsLocalAircraft(aircraft))
		{
			return;
		}
		bool flag = false;
		try
		{
			flag = aircraft.IsAutoHoverEnabled();
		}
		catch
		{
		}
		if (flag)
		{
			if (!autoTiltLogged)
			{
				autoTiltLogged = true;
				ManualLogSource log = C75VtolPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("[C75VTOL] v0.10 auto tilt linked to hover system: swivelling up at " + 70f + " deg/s"));
				}
			}
			tiltAngle = Mathf.Min(90f, tiltAngle + 70f * dt);
			return;
		}
		bool flag2 = false;
		bool flag3 = false;
		try
		{
			Keyboard keyboard = ReInput.controllers.Keyboard;
			if (keyboard != null)
			{
				flag2 = keyboard.GetKey((KeyCode)55) || keyboard.GetKey((KeyCode)263);
				flag3 = keyboard.GetKey((KeyCode)56) || keyboard.GetKey((KeyCode)264);
			}
		}
		catch (Exception ex)
		{
			if (!leverErrorLogged)
			{
				leverErrorLogged = true;
				ManualLogSource log2 = C75VtolPlugin.Log;
				if (log2 != null)
				{
					log2.LogWarning((object)("[C75VTOL] Rewired key read failed: " + ex.Message));
				}
			}
			return;
		}
		if (flag2)
		{
			tiltAngle = Mathf.Min(100f, tiltAngle + 40f * dt);
		}
		else if (flag3)
		{
			tiltAngle = Mathf.Max(0f, tiltAngle - 40f * dt);
		}
	}

	private void ComputeTiltOffsets()
	{
		if (tiltOffsets == null || tiltOffsets.Length != rigs.Count)
		{
			tiltOffsets = new float[rigs.Count];
		}
		if (inputs == null || rigs.Count == 0)
		{
			return;
		}
		float num = Mathf.Sin(tiltAngle * (MathF.PI / 180f));
		if (num <= 0.01f)
		{
			for (int i = 0; i < tiltOffsets.Length; i++)
			{
				tiltOffsets[i] = 0f;
			}
			return;
		}
		float num2 = Mathf.Clamp(inputs.pitch + hoverCmdPitch * hoverAssistLevel, -1f, 1f);
		float num3 = Mathf.Clamp(inputs.yaw + hoverCmdYaw * hoverAssistLevel, -1f, 1f);
		for (int j = 0; j < rigs.Count && j < tiltOffsets.Length; j++)
		{
			TiltRig tiltRig = rigs[j];
			float num4 = 0f;
			if (tiltRig != null)
			{
				num4 += 10f * num2 * num * (tiltRig.isTail ? 1f : (-1f));
				num4 += -10f * num3 * num * tiltRig.sideSign;
			}
			tiltOffsets[j] = Mathf.Clamp(num4, -12f, 12f);
		}
	}

	private void ApplyTilt()
	{
		if (rigs.Count == 0 || (Object)(object)aircraft == (Object)null)
		{
			return;
		}
		for (int i = 0; i < rigs.Count; i++)
		{
			TiltRig tiltRig = rigs[i];
			if (tiltRig == null || (Object)(object)tiltRig.part == (Object)null || (Object)(object)tiltRig.anchor == (Object)null || (Object)(object)tiltRig.connected == (Object)null)
			{
				continue;
			}
			float num = ((tiltOffsets != null && i < tiltOffsets.Length) ? tiltOffsets[i] : 0f);
			float num2 = Mathf.Clamp(tiltAngle + num, 0f, 112f);
			try
			{
				tiltRig.part.SetHingeJoint(0, tiltRig.connected, 20000000f, 900000f, num2, 1E+12f, tiltRig.anchor, 8);
				VtolGear.RefreshAttachInfo((UnitPart)(object)tiltRig.part, tiltRig.anchor);
			}
			catch (Exception ex)
			{
				if (!tiltErrorLogged)
				{
					tiltErrorLogged = true;
					ManualLogSource log = C75VtolPlugin.Log;
					if (log != null)
					{
						log.LogWarning((object)("[C75VTOL] SetHingeJoint failed on " + tiltRig.label + ": " + ex.Message));
					}
				}
			}
		}
	}

	private void ApplyHoverAssist(ControlInputs inp)
	{
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		float num = Mathf.InverseLerp(12f, 60f, tiltAngle);
		if (num <= 0.001f)
		{
			hoverAssistLevel = 0f;
			hoverCmdPitch = (hoverCmdRoll = (hoverCmdYaw = 0f));
			return;
		}
		float num2 = Mathf.Clamp01(inp.throttle);
		num *= Mathf.Clamp01(num2 / 0.08f);
		if (num <= 0.001f)
		{
			hoverAssistLevel = 0f;
			hoverCmdPitch = (hoverCmdRoll = (hoverCmdYaw = 0f));
			return;
		}
		hoverAssistLevel = num;
		Transform transform = ((Component)aircraft).transform;
		Vector3 val = transform.InverseTransformDirection(((Unit)aircraft).rb.angularVelocity);
		float x = val.x;
		float y = val.y;
		float z = val.z;
		float num3 = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f));
		float num4 = 0f - transform.right.y;
		bool flag = false;
		try
		{
			flag = aircraft.IsAutoHoverEnabled();
		}
		catch
		{
		}
		float num5 = (flag ? 1.35f : 1f);
		float num6 = inp.pitch;
		float num7 = inp.roll;
		float num8 = inp.yaw;
		if (flag)
		{
			if (Mathf.Abs(num6) < 0.04f)
			{
				num6 = 0f;
			}
			if (Mathf.Abs(num7) < 0.04f)
			{
				num7 = 0f;
			}
			if (Mathf.Abs(num8) < 0.04f)
			{
				num8 = 0f;
			}
		}
		float num9 = 2.4f * num3 - 3.2f * x;
		float num10 = 2.4f * num4 - 3.2f * z;
		if (flag)
		{
			pitchInt = Mathf.Clamp(pitchInt + num3 * Time.fixedDeltaTime, -0.25f, 0.25f);
			rollInt = Mathf.Clamp(rollInt + num4 * Time.fixedDeltaTime, -0.25f, 0.25f);
			num9 += 0.5f * pitchInt;
			num10 += 0.5f * rollInt;
		}
		float num11 = 0.6f * num8 - 2.5f * y;
		if (flag)
		{
			float num12 = HeadingDeg(transform);
			if (num8 != 0f)
			{
				holdHeadingDeg = num12;
			}
			else
			{
				float num13 = Mathf.DeltaAngle(num12, holdHeadingDeg) * (MathF.PI / 180f);
				num11 += 1.5f * num13;
			}
		}
		hoverCmdPitch = Mathf.Clamp(num9 / 1.1f, -1f, 1f);
		hoverCmdRoll = Mathf.Clamp((0f - num10) / 1.1f, -1f, 1f);
		hoverCmdYaw = Mathf.Clamp(num11 / 0.6f, -1f, 1f);
		float num14 = num5 * (1.1f * num6 + num9);
		float num15 = num5 * (-1.1f * num7 - num10);
		float num16 = num5 * num11;
		AddAirframeTorque(new Vector3(num14, num16, num15) * (num * 0.6f));
	}

	private void ApplyAutoHoverHold()
	{
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		autoHoldFactor = 1f;
		bool flag = false;
		try
		{
			flag = aircraft.IsAutoHoverEnabled();
		}
		catch
		{
		}
		if (flag && !autoHoverPrev)
		{
			holdHeadingDeg = HeadingDeg(((Component)aircraft).transform);
			pitchInt = 0f;
			rollInt = 0f;
			nextAttLogTime = 0f;
			ManualLogSource log = C75VtolPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("[C75VTOL] AutoHover engaged: heading hold captured at " + holdHeadingDeg.ToString("F0") + " deg, tilt=" + tiltAngle.ToString("F0")));
			}
		}
		autoHoverPrev = flag;
		bool flag2 = false;
		try
		{
			flag2 = flag && GameManager.IsLocalAircraft(aircraft);
		}
		catch
		{
		}
		if (!flag2 || (Object)(object)((Unit)aircraft).rb == (Object)null)
		{
			return;
		}
		try
		{
			Rigidbody rb = ((Unit)aircraft).rb;
			Vector3 linearVelocity = rb.linearVelocity;
			float num = -1.6f * linearVelocity.y;
			autoHoldFactor = 1f + Mathf.Clamp(num / 9.81f, -0.25f, 0.25f);
			Vector3 val = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
			Vector3 val2 = -0.9f * val;
			float magnitude = val2.magnitude;
			if (magnitude > 2.2f)
			{
				val2 *= 2.2f / magnitude;
			}
			AddAirframeForce(val2);
			if (Time.unscaledTime >= nextAttLogTime)
			{
				nextAttLogTime = Time.unscaledTime + 1f;
				Transform transform = ((Component)aircraft).transform;
				float num2 = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * 57.29578f;
				float num3 = Mathf.Asin(Mathf.Clamp(0f - transform.right.y, -1f, 1f)) * 57.29578f;
				float num4 = Mathf.DeltaAngle(HeadingDeg(transform), holdHeadingDeg);
				Vector3 val3 = transform.InverseTransformDirection(rb.angularVelocity);
				string text = ((inputs != null) ? (inputs.pitch.ToString("F2") + "," + inputs.roll.ToString("F2") + "," + inputs.yaw.ToString("F2")) : "?");
				float num5 = ((inputs != null) ? inputs.throttle : (-1f));
				ManualLogSource log2 = C75VtolPlugin.Log;
				if (log2 != null)
				{
					log2.LogInfo((object)("[C75VTOL] hold: pitchErr=" + num2.ToString("F1") + " rollErr=" + num3.ToString("F1") + " headErr=" + num4.ToString("F1") + " w=(" + val3.x.ToString("F3") + "," + val3.y.ToString("F3") + "," + val3.z.ToString("F3") + ") stick=(" + text + ") thr=" + num5.ToString("F2") + " tilt=" + tiltAngle.ToString("F0") + " trim=" + autoHoldFactor.ToString("F2") + " cmd=(" + hoverCmdPitch.ToString("F2") + "," + hoverCmdRoll.ToString("F2") + "," + hoverCmdYaw.ToString("F2") + ")"));
				}
			}
		}
		catch
		{
			autoHoldFactor = 1f;
		}
	}
}
