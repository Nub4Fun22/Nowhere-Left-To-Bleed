using System.Collections.Generic;
using NLTB.Core;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using NLTB.Core.Telemetry;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NLTB.UI
{
    /// <summary>
    /// Lightweight, 100% EventBus-decoupled combat sandbox HUD for Phase 2 testing.
    /// Displays crosshair + anatomical hitmarker, equipped weapon & ammo, stamina bar,
    /// localized trauma feed, F4 Gore Toggle, and live DebugTelemetryRegistry preview when F3 is active.
    /// </summary>
    public sealed class SandboxCombatHud : MonoBehaviour
    {
        private const int MaxFeedLines = 6;

        private readonly List<string> _combatFeed = new List<string>(MaxFeedLines + 1);
        private readonly List<NoiseTelemetryEntry> _activeNoises = new List<NoiseTelemetryEntry>(16);

        private string _weaponName = "Unarmed";
        private WeaponCategory _weaponCategory = WeaponCategory.BladedLight;
        private int _weaponSlot = 0;
        private int _currentAmmo;
        private int _reserveAmmo;
        private float _stamina = 100f;
        private float _maxStamina = 100f;
        private bool _isExhausted;
        private float _hitMarkerTimer;
        private bool _lastHitWasBrutal;

        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private Texture2D _solidTex;
        private Texture2D _panelBgTex;

        private void OnEnable()
        {
            GameEventBus.Subscribe<PlayerWeaponEquippedEvent>(OnWeaponEquipped);
            GameEventBus.Subscribe<PlayerStaminaChangedEvent>(OnStaminaChanged);
            GameEventBus.Subscribe<LimbDamagedEvent>(OnLimbDamaged);
            GameEventBus.Subscribe<LimbCrippledEvent>(OnLimbCrippled);
            GameEventBus.Subscribe<EntityDisarmedEvent>(OnEntityDisarmed);
            GameEventBus.Subscribe<EntityIncapacitatedEvent>(OnEntityIncapacitated);
            GameEventBus.Subscribe<GoreLevelChangedEvent>(OnGoreLevelChanged);
        }

        private void OnDisable()
        {
            GameEventBus.Unsubscribe<PlayerWeaponEquippedEvent>(OnWeaponEquipped);
            GameEventBus.Unsubscribe<PlayerStaminaChangedEvent>(OnStaminaChanged);
            GameEventBus.Unsubscribe<LimbDamagedEvent>(OnLimbDamaged);
            GameEventBus.Unsubscribe<LimbCrippledEvent>(OnLimbCrippled);
            GameEventBus.Unsubscribe<EntityDisarmedEvent>(OnEntityDisarmed);
            GameEventBus.Unsubscribe<EntityIncapacitatedEvent>(OnEntityIncapacitated);
            GameEventBus.Unsubscribe<GoreLevelChangedEvent>(OnGoreLevelChanged);
        }

        private void OnDestroy()
        {
            if (_solidTex != null)
            {
                Destroy(_solidTex);
            }

            if (_panelBgTex != null)
            {
                Destroy(_panelBgTex);
            }
        }

        private void Update()
        {
            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer = Mathf.Max(0f, _hitMarkerTimer - Time.unscaledDeltaTime);
            }

            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
            {
                GameSettings.ToggleGoreLevel();
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawCrosshair();
            DrawControlsAndFeed();
            DrawWeaponAndStamina();

            if (GameSettings.IsDebugOverlayVisible)
            {
                DrawLiveTelemetryPreview();
            }
        }

        private void OnWeaponEquipped(PlayerWeaponEquippedEvent evt)
        {
            _weaponName = evt.DisplayName;
            _weaponCategory = evt.Category;
            _weaponSlot = evt.SlotIndex + 1;
            _currentAmmo = evt.CurrentAmmo;
            _reserveAmmo = evt.ReserveAmmo;
        }

        private void OnStaminaChanged(PlayerStaminaChangedEvent evt)
        {
            _stamina = evt.CurrentStamina;
            _maxStamina = Mathf.Max(1f, evt.MaxStamina);
            _isExhausted = evt.IsExhausted;
        }

        private void OnLimbDamaged(LimbDamagedEvent evt)
        {
            _hitMarkerTimer = evt.IsBrutalTrauma ? 0.24f : 0.14f;
            _lastHitWasBrutal = evt.IsBrutalTrauma;

            string tag = evt.IsBrutalTrauma ? " [BRUTAL]" : string.Empty;
            PushFeed($"HIT {evt.Limb}: -{evt.AppliedDamage:0.0} HP ({evt.RemainingLimbHealth:0}/{evt.MaxLimbHealth:0}) [{evt.NewCondition}]{tag}");
        }

        private void OnLimbCrippled(LimbCrippledEvent evt)
        {
            PushFeed($">> {evt.Limb} {evt.NewCondition}! Mobility: {evt.ResultingMobility}");
        }

        private void OnEntityDisarmed(EntityDisarmedEvent evt)
        {
            PushFeed($">> DISARMED ({evt.InjuredArm}) -> Dropped {evt.DroppedItemId}");
        }

        private void OnEntityIncapacitated(EntityIncapacitatedEvent evt)
        {
            PushFeed($">> TARGET INCAPACITATED ({evt.LethalLimb} / {evt.CauseOfIncapacitation})");
        }

        private void OnGoreLevelChanged(GoreLevelChangedEvent evt)
        {
            PushFeed($"[Settings] Gore Level -> {evt.NewLevel}");
        }

        private void PushFeed(string line)
        {
            _combatFeed.Add(line);
            if (_combatFeed.Count > MaxFeedLines)
            {
                _combatFeed.RemoveAt(0);
            }
        }

        private void DrawCrosshair()
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            Color prevColor = GUI.color;
            GUI.color = _hitMarkerTimer > 0f
                ? (_lastHitWasBrutal ? new Color(1f, 0.15f, 0.15f, 0.95f) : new Color(1f, 0.55f, 0.2f, 0.95f))
                : new Color(0.95f, 0.95f, 0.95f, 0.8f);

            float gap = _hitMarkerTimer > 0f ? 6f : 4f;
            float len = _hitMarkerTimer > 0f ? 9f : 6f;

            GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), _solidTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), _solidTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), _solidTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), _solidTex);

            GUI.color = prevColor;
        }

        private void DrawControlsAndFeed()
        {
            GUILayout.BeginArea(new Rect(14f, 14f, 440f, 225f), _panelStyle);
            GUILayout.Label("NOWHERE LEFT TO BLEED  |  PHASE 2 COMBAT SANDBOX", _headerStyle);
            GUILayout.Label("WASD Move | Shift Sprint | Ctrl Crouch | Space Jump | Esc Unlock Cursor", _labelStyle);
            GUILayout.Label("LMB Light | RMB Heavy | 1 Knife | 2 Crowbar | 3 Pistol | R Reload", _labelStyle);
            GUILayout.Label($"Gore: {GameSettings.GoreLevel} (Press F4)  |  Telemetry Preview: {(GameSettings.IsDebugOverlayVisible ? "ON" : "OFF")} (Press F3)", _labelStyle);
            GUILayout.Space(6f);

            for (int i = 0; i < _combatFeed.Count; i++)
            {
                GUILayout.Label(_combatFeed[i], _labelStyle);
            }

            GUILayout.EndArea();
        }

        private void DrawWeaponAndStamina()
        {
            float w = 290f;
            float h = 88f;
            Rect area = new Rect(Screen.width - w - 16f, Screen.height - h - 16f, w, h);

            GUILayout.BeginArea(area, _panelStyle);
            string ammoText = _weaponCategory == WeaponCategory.Firearm
                ? $"Ammo: {_currentAmmo} / {_reserveAmmo}"
                : "Melee";

            GUILayout.Label($"[{_weaponSlot}] {_weaponName}   ({ammoText})", _headerStyle);
            GUILayout.Space(4f);
            GUILayout.Label(_isExhausted ? "STAMINA (EXHAUSTED)" : "STAMINA", _labelStyle);

            Rect barBg = GUILayoutUtility.GetRect(w - 20f, 14f);
            Color prev = GUI.color;
            GUI.color = new Color(0.12f, 0.12f, 0.12f, 0.9f);
            GUI.DrawTexture(barBg, _solidTex);

            float fill = Mathf.Clamp01(_stamina / _maxStamina);
            GUI.color = _isExhausted ? new Color(0.85f, 0.22f, 0.2f, 1f) : new Color(0.82f, 0.78f, 0.65f, 1f);
            GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * fill, barBg.height), _solidTex);
            GUI.color = prev;

            GUILayout.EndArea();
        }

        private void DrawLiveTelemetryPreview()
        {
            IReadOnlyList<INpcTelemetrySource> npcs = DebugTelemetryRegistry.NpcSources;
            DebugTelemetryRegistry.CopyActiveNoises(_activeNoises, Time.time);

            float w = 440f;
            float h = Mathf.Min(Screen.height - 40f, 120f + npcs.Count * 92f + _activeNoises.Count * 18f);
            Rect area = new Rect(Screen.width - w - 16f, 14f, w, h);

            GUILayout.BeginArea(area, _panelStyle);
            GUILayout.Label($"F3 TELEMETRY  |  NPCs: {npcs.Count}  |  Active Noises: {_activeNoises.Count}  |  Bus Events: {GameEventBus.TotalPublishedCount}", _headerStyle);

            for (int i = 0; i < npcs.Count; i++)
            {
                if (npcs[i] == null)
                {
                    continue;
                }

                NpcTelemetrySnapshot snap = npcs[i].CaptureTelemetrySnapshot();
                GUILayout.Space(4f);
                GUILayout.Label($"{snap.DisplayName}  [{snap.CurrentState}]  Mob:{snap.Mobility}  Armed:{snap.IsArmed}", _headerStyle);
                GUILayout.Label($"  Pain: {snap.Pain:0}/{snap.MaxPain:0}  |  Reason: {snap.StateReason}", _labelStyle);
                GUILayout.Label(
                    $"  H:{snap.Head.CurrentHealth:0} T:{snap.Torso.CurrentHealth:0} LA:{snap.LeftArm.CurrentHealth:0} RA:{snap.RightArm.CurrentHealth:0} LL:{snap.LeftLeg.CurrentHealth:0} RL:{snap.RightLeg.CurrentHealth:0}",
                    _labelStyle);
            }

            if (_activeNoises.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("Recent Noises:", _headerStyle);
                for (int i = 0; i < _activeNoises.Count; i++)
                {
                    NoiseTelemetryEntry n = _activeNoises[i];
                    GUILayout.Label($"  {n.Category} (r={n.Radius:0.0}m, vent={n.IsInsideVent})", _labelStyle);
                }
            }

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_solidTex == null)
            {
                _solidTex = new Texture2D(1, 1);
                _solidTex.SetPixel(0, 0, Color.white);
                _solidTex.Apply();
            }

            if (_panelStyle == null)
            {
                _panelStyle = new GUIStyle(GUI.skin.box)
                {
                    padding = new RectOffset(10, 10, 8, 8)
                };

                _panelBgTex = new Texture2D(1, 1);
                _panelBgTex.SetPixel(0, 0, new Color(0.06f, 0.06f, 0.08f, 0.78f));
                _panelBgTex.Apply();
                _panelStyle.normal.background = _panelBgTex;
            }

            if (_headerStyle == null)
            {
                _headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 12
                };
                _headerStyle.normal.textColor = new Color(0.95f, 0.9f, 0.82f, 1f);
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    wordWrap = true
                };
                _labelStyle.normal.textColor = new Color(0.84f, 0.86f, 0.88f, 1f);
            }
        }
    }
}
