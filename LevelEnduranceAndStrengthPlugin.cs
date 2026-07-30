using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace LevelEnduranceAndStrength;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.cj.SkillsExtended", BepInDependency.DependencyFlags.SoftDependency)]
public class LevelEnduranceAndStrengthPlugin : BaseUnityPlugin
{
	public const string PluginGuid = "xyz.nekogaming.orion.tarkov.levelenduranceandstrength";
	public const string PluginName = "Level Endurance and Strength";
	public const string PluginVersion = "1.0.1";
	internal static ManualLogSource PluginLogger = null!;

	internal static Type? SkillsExtendedType;

	internal static readonly Harmony harmony = new(PluginGuid);

	public void Awake()
	{
		PluginLogger = Logger;
		SetupConfig();
		harmony.PatchAll(typeof(EndurancePatches));
		harmony.PatchAll(typeof(StrengthPatches));
	}

	public void Start()
	{
		foreach ((_, PluginInfo value) in Chainloader.PluginInfos)
		{
			BepInPlugin metadata = value.Metadata;
			if (!metadata.GUID.Equals("com.cj.SkillsExtended")) continue;
			SkillsExtendedType = value.Instance.GetType();
			harmony.PatchAll(typeof(SkillsExtendedEndurancePatches));
			harmony.PatchAll(typeof(SkillsExtendedStrengthPatches));
			return;
		}
	}

	private void SetupConfig()
	{
		MinEndurance = Config.Bind("Endurance", "Start", 0.5f,
			new ConfigDescription("Endurance gain rate at start of yellow.", new AcceptableValueRange<float>(0f, 1f)));
		MaxEndurance = Config.Bind("Endurance", "End", 0.5f,
			new ConfigDescription("Endurance gain rate at end of yellow.", new AcceptableValueRange<float>(0f, 1f)));
		MinStrength = Config.Bind("Strength", "Start", 0.5f,
			new ConfigDescription("Strength gain rate at start of yellow.", new AcceptableValueRange<float>(0f, 1f)));
		MaxStrength = Config.Bind("Strength", "End", 0.5f,
			new ConfigDescription("Strength gain rate at end of yellow.", new AcceptableValueRange<float>(0f, 1f)));
	}

	internal static ConfigEntry<float> MinEndurance { get; private set; } = null!;
	internal static ConfigEntry<float> MaxEndurance { get; private set; } = null!;
	internal static ConfigEntry<float> MinStrength { get; private set; } = null!;
	internal static ConfigEntry<float> MaxStrength { get; private set; } = null!;
}

public static class MethodGetters
{
	public static IEnumerable<MethodInfo> MovementActions(string name)
	{
		CodeMatcher codeMatcher1 =
			new(PatchProcessor.GetOriginalInstructions(AccessTools.Constructor(typeof(SkillManager), [])));
		codeMatcher1.MatchForward(true, new CodeMatch(OpCodes.Call, AccessTools.Constructor(typeof(object))));
		while (true)
		{
			codeMatcher1.MatchForward(true,
				new CodeMatch(il =>
					il.opcode == OpCodes.Call && il.operand is MethodInfo method &&
					method.DeclaringType == typeof(SkillManager) && !method.IsStatic &&
					method.GetParameters().Length == 0));
			if (codeMatcher1.IsInvalid)
			{
				break;
			}

			CodeMatcher codeMatcher2 = new(PatchProcessor.GetOriginalInstructions((MethodInfo)codeMatcher1.Operand));
			codeMatcher2.MatchForward(true,
				new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(SkillManager), name)));
			if (codeMatcher2.IsInvalid)
			{
				continue;
			}

			int position = codeMatcher2.Pos;
			codeMatcher2.MatchBack(true, new CodeMatch(OpCodes.Ldfld,
				AccessTools.Field(typeof(SkillManager), nameof(SkillManager.SprintAction))));
			if (codeMatcher2.IsValid)
			{
				codeMatcher2.MatchForward(false, new CodeMatch(OpCodes.Ldftn));
				if (codeMatcher2.IsValid)
				{
					yield return (MethodInfo)codeMatcher2.Operand;
				}
				else
				{
					LevelEnduranceAndStrengthPlugin.PluginLogger.LogError($"Could not find {name} sprint action.");
				}
			}
			else
			{
				LevelEnduranceAndStrengthPlugin.PluginLogger.LogError($"Could not find {name} sprint action.");
			}

			codeMatcher2.Start();
			codeMatcher2.Advance(position);
			codeMatcher2.MatchBack(true, new CodeMatch(OpCodes.Ldfld,
				AccessTools.Field(typeof(SkillManager), nameof(SkillManager.MovementAction))));
			if (codeMatcher2.IsValid)
			{
				codeMatcher2.MatchForward(false, new CodeMatch(OpCodes.Ldftn));
				if (codeMatcher2.IsValid)
				{
					yield return (MethodInfo)codeMatcher2.Operand;
				}
				else
				{
					LevelEnduranceAndStrengthPlugin.PluginLogger.LogError($"Could not find {name} movement action.");
				}
			}
			else
			{
				LevelEnduranceAndStrengthPlugin.PluginLogger.LogError($"Could not find {name} movement action.");
			}

			yield break;
		}

		LevelEnduranceAndStrengthPlugin.PluginLogger.LogError($"Could not find {name} skill initialization.");
	}
}

[HarmonyPatch]
internal static class EndurancePatches
{
	internal static IEnumerable<MethodBase> TargetMethods() =>
		MethodGetters.MovementActions(nameof(SkillManager.Endurance));

	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator ilGenerator)
	{
		CodeMatcher codeMatcher = new(instructions, ilGenerator);
		codeMatcher.MatchForward(false, new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Ldc_R4, 0f));
		FieldInfo field = (FieldInfo)codeMatcher.Operand;
		codeMatcher.Advance(1);
		codeMatcher.Operand = 0.33333334f;
		codeMatcher.Start();
		codeMatcher.End();
		codeMatcher.MatchBack(true, new CodeMatch(OpCodes.Mul));
		codeMatcher.Advance(1);
		codeMatcher.CreateLabel(out Label label);
		codeMatcher.Insert(
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 0f),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Approximately))),
			new CodeInstruction(OpCodes.Brtrue, label),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MinEndurance))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MaxEndurance))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 3f),
			new CodeInstruction(OpCodes.Mul),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))),
			new CodeInstruction(OpCodes.Mul)
		);
		return codeMatcher.InstructionEnumeration();
	}
}

[HarmonyPatch]
internal static class StrengthPatches
{
	internal static IEnumerable<MethodBase> TargetMethods() =>
		MethodGetters.MovementActions(nameof(SkillManager.Strength));

	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator ilGenerator)
	{
		CodeMatcher codeMatcher = new(instructions, ilGenerator);
		codeMatcher.MatchForward(false, new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Ldc_R4, 0f));
		FieldInfo field = (FieldInfo)codeMatcher.Operand;
		codeMatcher.End();
		codeMatcher.MatchBack(true, new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))));
		codeMatcher.Advance(1);
		codeMatcher.CreateLabel(out Label label);
		codeMatcher.Insert(
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 0.33333334f),
			new CodeInstruction(OpCodes.Bge, label),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MinStrength))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MaxStrength))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 3f),
			new CodeInstruction(OpCodes.Mul),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))),
			new CodeInstruction(OpCodes.Mul)
		);
		return codeMatcher.InstructionEnumeration();
	}
}

[HarmonyPatch]
internal static class SkillsExtendedEndurancePatches
{
	internal static IEnumerable<MethodBase> TargetMethods()
	{
		Type type = LevelEnduranceAndStrengthPlugin.SkillsExtendedType!.Assembly.GetType(
			"SkillsExtended.Skills.SkillClasses.Physical.EnduranceSkill+EnduranceActions");
		yield return type.GetMethod("MovementAction", BindingFlags.Public | BindingFlags.Instance)!;
		yield return type.GetMethod("SprintAction", BindingFlags.Public | BindingFlags.Instance)!;
	}

	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator ilGenerator)
	{
		CodeMatcher codeMatcher = new(instructions, ilGenerator);
		codeMatcher.MatchForward(false, new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Ldc_R4, 0f));
		FieldInfo field = (FieldInfo)codeMatcher.Operand;
		codeMatcher.Advance(1);
		codeMatcher.Operand = 0.33333334f;
		codeMatcher.Start();
		codeMatcher.End();
		codeMatcher.MatchBack(true, new CodeMatch(OpCodes.Mul));
		codeMatcher.Advance(1);
		codeMatcher.CreateLabel(out Label label);
		codeMatcher.Insert(
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 0f),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Approximately))),
			new CodeInstruction(OpCodes.Brtrue, label),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MinEndurance))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MaxEndurance))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 3f),
			new CodeInstruction(OpCodes.Mul),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))),
			new CodeInstruction(OpCodes.Mul)
		);
		return codeMatcher.InstructionEnumeration();
	}
}

[HarmonyPatch]
internal static class SkillsExtendedStrengthPatches
{
	internal static IEnumerable<MethodBase> TargetMethods()
	{
		Type type = LevelEnduranceAndStrengthPlugin.SkillsExtendedType!.Assembly.GetType(
			"SkillsExtended.Skills.SkillClasses.Physical.StrengthSkill+StrengthActions");
		
		yield return type!.GetMethod("MovementAction", BindingFlags.Public | BindingFlags.Instance)!;
		yield return type.GetMethod("SprintAction", BindingFlags.Public | BindingFlags.Instance)!;
	}

	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator ilGenerator)
	{
		CodeMatcher codeMatcher = new(instructions, ilGenerator);
		codeMatcher.MatchForward(false, new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Ldc_R4, 0f));
		FieldInfo field = (FieldInfo)codeMatcher.Operand;
		codeMatcher.End();
		codeMatcher.MatchBack(true, new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))));
		codeMatcher.Advance(1);
		codeMatcher.CreateLabel(out Label label);
		codeMatcher.Insert(
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 0.33333334f),
			new CodeInstruction(OpCodes.Bge, label),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MinStrength))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(LevelEnduranceAndStrengthPlugin),
					nameof(LevelEnduranceAndStrengthPlugin.MaxStrength))),
			new CodeInstruction(OpCodes.Call,
				AccessTools.PropertyGetter(typeof(ConfigEntry<float>), nameof(ConfigEntry<>.Value))),
			new CodeInstruction(OpCodes.Ldarg_1),
			new CodeInstruction(OpCodes.Ldfld, field),
			new CodeInstruction(OpCodes.Ldc_R4, 3f),
			new CodeInstruction(OpCodes.Mul),
			new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Lerp))),
			new CodeInstruction(OpCodes.Mul)
		);
		return codeMatcher.InstructionEnumeration();
	}
}