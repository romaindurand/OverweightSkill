using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace OverweightSkill
{
    [BepInPlugin(Guid, "OverweightSkill", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.overweightskill";
        private const string Version = "1.0.0";

        // Keep this ID stable. Valheim stores its integer value in character saves.
        private const Skills.SkillType Overweight = (Skills.SkillType)476197535;
        private const string DescriptionKey = "overweightskill_description";
        private static readonly string NameKey = "skill_" + ((int)Overweight).ToString(CultureInfo.InvariantCulture);
        private static Sprite skillIcon;

        private readonly WalkingProgress progress = new WalkingProgress();
        private Harmony harmony;
        private Texture2D iconTexture;
        private Player trackedPlayer;
        private Rigidbody body;
        private Vector2 previousPosition;
        private bool hasPreviousPosition;
        private bool wasWalkingOverweight;

        private void Awake()
        {
            using (Stream icon = typeof(Plugin).Assembly.GetManifestResourceStream("OverweightSkill.icon.png"))
            using (var bytes = new MemoryStream())
            {
                icon.CopyTo(bytes);
                iconTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                // Select the byte[] overload when Unity also exposes ReadOnlySpan<byte>.
                var load = typeof(ImageConversion).GetMethod("LoadImage",
                    new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                if (!(bool)load.Invoke(null, new object[] { iconTexture, bytes.ToArray(), true }))
                    throw new InvalidDataException("Could not decode the Overweight skill icon.");
            }

            skillIcon = Sprite.Create(iconTexture, new Rect(0, 0, iconTexture.width, iconTexture.height),
                new Vector2(0.5f, 0.5f));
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
            Destroy(skillIcon);
            Destroy(iconTexture);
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

        [HarmonyPatch(typeof(Skills), nameof(Skills.Awake))]
        private static class RegisterSkill
        {
            private static void Postfix(Skills __instance)
            {
                __instance.m_skills.Add(new Skills.SkillDef
                {
                    m_skill = Overweight,
                    m_icon = skillIcon,
                    m_description = "$" + DescriptionKey,
                    m_increseStep = 1f
                });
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
