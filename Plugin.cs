using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace OverweightSkill
{
    [BepInPlugin(Guid, "OverweightSkill", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.overweightskill";
        private const string Version = "1.0.4";
        private const string ProgressKey = Guid + ".progress.v1";

        // Keep this ID stable. Valheim stores its integer value in character saves.
        private const Skills.SkillType Overweight = (Skills.SkillType)476197535;
        private const string DescriptionKey = "overweightskill_description";
        private static readonly string NameKey = "skill_" + ((int)Overweight).ToString(CultureInfo.InvariantCulture);
        // Skills retain this definition even if their component awakes before ObjectDB.
        private static readonly Skills.SkillDef SkillDefinition = new Skills.SkillDef
        {
            m_skill = Overweight,
            m_description = "$" + DescriptionKey,
            m_increseStep = 1f
        };
        private static readonly FieldInfo SkillDataField = typeof(Skills).GetField("m_skillData",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly WalkingProgress progress = new WalkingProgress();
        private Harmony harmony;
        private Player trackedPlayer;
        private Rigidbody body;
        private Vector2 previousPosition;
        private bool hasPreviousPosition;
        private bool wasWalkingOverweight;

        private void Awake()
        {
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"OverweightSkill {Info.Metadata.Version} loaded ({Info.Metadata.GUID}).");
        }

        private void Start()
        {
            Localization localization = Localization.instance;
            SetTranslations(localization.GetSelectedLanguage(),
                AccessTools.FieldRefAccess<Localization, Dictionary<string, string>>(localization, "m_translations"));
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }

        private void FixedUpdate()
        {
            Player player = Player.m_localPlayer;
            if (!ReferenceEquals(player, trackedPlayer))
            {
                trackedPlayer = player;
                body = player ? player.GetComponent<Rigidbody>() : null;
                ResetTracking();
            }

            if (!body || player.IsDead() || player.IsTeleporting() || player.InIntro() || player.IsDebugFlying())
            {
                ResetTracking();
                return;
            }

            Vector3 position = body.position;
            var horizontalPosition = new Vector2(position.x, position.z);
            Vector2 movement = horizontalPosition - previousPosition;
            Vector3 input = player.GetMoveDir();
            var direction = new Vector2(input.x, input.z);
            bool walkingOverweight = direction.sqrMagnitude > 0.01f && player.IsOnGround()
                && !player.IsSwimming() && !player.IsAttached() && !player.IsRiding()
                && !player.InDodge() && !player.IsStaggering() && !player.GetStandingOnShip()
                && player.HaveStamina() && player.IsEncumbered();

            if (hasPreviousPosition)
            {
                float distance = movement.magnitude;
                float tick = Time.fixedDeltaTime;
                if (distance > 15f * tick)
                {
                    progress.Reset();
                }
                else if (distance >= 0.1f * tick)
                {
                    bool matchesInput = Vector2.Dot(movement, direction) >= 0.5f * distance * direction.magnitude;
                    double experience = progress.Record(movement.x, movement.y,
                        walkingOverweight && wasWalkingOverweight && matchesInput);
                    if (experience > 0)
                        player.RaiseSkill(Overweight, (float)experience);
                }
            }

            previousPosition = horizontalPosition;
            hasPreviousPosition = true;
            wasWalkingOverweight = walkingOverweight;
        }

        private void ResetTracking()
        {
            if (hasPreviousPosition)
                progress.Reset();
            hasPreviousPosition = false;
            wasWalkingOverweight = false;
        }

        private static void SetTranslations(string language, Dictionary<string, string> words)
        {
            bool french = language == "French";
            words[NameKey] = french ? "Surcharge" : "Overweight";
            words[DescriptionKey] = french
                ? "Marchez en étant surchargé pour progresser. Chaque niveau ajoute 2 à votre capacité de portage."
                : "Walk while overencumbered to gain experience. Each level adds 2 to your carrying capacity.";
        }

        private static void SetEncumberedIcon(ObjectDB database)
        {
            if (!database)
                return;

            StatusEffect encumbered = database.GetStatusEffect(SEMan.s_statusEffectEncumbered);
            if (encumbered)
                SkillDefinition.m_icon = encumbered.m_icon;
        }

        [HarmonyPatch(typeof(ObjectDB), "UpdateRegisters")]
        private static class LoadEncumberedIcon
        {
            private static void Postfix(ObjectDB __instance) => SetEncumberedIcon(__instance);
        }

        [HarmonyPatch(typeof(Skills), nameof(Skills.Awake))]
        private static class RegisterSkill
        {
            private static void Postfix(Skills __instance)
            {
                if (!SkillDefinition.m_icon)
                    SetEncumberedIcon(ObjectDB.instance);

                __instance.m_skills.Add(SkillDefinition);
            }
        }

        [HarmonyPatch(typeof(Skills), "IsSkillValid")]
        private static class LoadSkill
        {
            private static void Postfix(Skills.SkillType __0, ref bool __result)
            {
                __result |= __0 == Overweight;
            }
        }

        private static Dictionary<Skills.SkillType, Skills.Skill> GetSkillData(Player player) =>
            (Dictionary<Skills.SkillType, Skills.Skill>)SkillDataField.GetValue(player.GetSkills());

        [HarmonyPatch(typeof(Player), nameof(Player.Save))]
        private static class SaveSkillProgress
        {
            private static void Prefix(Player __instance)
            {
                if (GetSkillData(__instance).TryGetValue(Overweight, out Skills.Skill skill))
                {
                    __instance.m_customData[ProgressKey] = string.Format(CultureInfo.InvariantCulture,
                        "{0:G9}|{1:G9}", skill.m_level, skill.m_accumulator);
                }
                else
                {
                    __instance.m_customData.Remove(ProgressKey);
                }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Load))]
        private static class RestoreSkillProgress
        {
            private static void Postfix(Player __instance)
            {
                var skills = GetSkillData(__instance);
                if (skills.ContainsKey(Overweight) || !__instance.m_customData.TryGetValue(ProgressKey, out string saved))
                    return;

                // Vanilla keeps custom data when it drops the unknown entry from the native skill list.
                string[] parts = saved.Split('|');
                if (parts.Length == 2
                    && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float level)
                    && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float xp)
                    && level >= 0f && level <= Skills.c_MaxSkillLevel
                    && xp >= 0f && !float.IsInfinity(xp))
                {
                    skills.Add(Overweight, new Skills.Skill(SkillDefinition)
                    {
                        m_level = level,
                        m_accumulator = xp
                    });
                }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetMaxCarryWeight))]
        private static class IncreaseCapacity
        {
            private static void Postfix(Player __instance, ref float __result)
            {
                if (__instance != Player.m_localPlayer)
                    return;

                Skills skills = __instance.GetSkills();
                if (skills)
                    __result += WalkingProgress.CarryBonus(skills.GetSkillLevel(Overweight));
            }
        }

        [HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
        private static class LocalizeSkill
        {
            private static void Postfix(string __0, Dictionary<string, string> ___m_translations)
            {
                SetTranslations(__0, ___m_translations);
            }
        }
    }
}
