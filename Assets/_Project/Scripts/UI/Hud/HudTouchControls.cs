using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Opoint8182.UI
{
	/// <summary>
	/// Pointer logic for the HUD's on-screen controls: a floating joystick (appears under the touch in its half of the panel;
	/// a faded one rests in the corner until then) and the boost button. Ported from the old per-panel TouchControlsUI; it only raises events, the
	/// <see cref="HudPresenter"/> writes them to the plane. Positions are in panel space, so the joystick base must be a
	/// child of a full-panel, non-inset element (<c>hud-input</c>).
	/// <para>
	/// A press event cannot be taken at its word with two fingers down: UI Toolkit's input layer keeps one position for all
	/// touches, sends a finger that is already down another press when it starts to move, and may stamp either press with the
	/// other finger's position. So a press from a finger a control already holds is ignored, and a new one is placed by the
	/// finger's own position from the <see cref="Touchscreen"/>.
	/// </para>
	/// </summary>
	public class HudTouchControls
	{
		// The values below are the M size (Settings JOYSTICK SIZE); S / M / L multiply all of them by m_S_SizeScales, applied
		// inline over the Hud.uss defaults when a touch starts.

		/// <summary>How far the handle may travel from the base centre: (base 300 - handle 132) / 2, matches <c>.hud-joy-base</c> / <c>.hud-joy-handle</c>.</summary>
		public const float HandleMaxTravel = 84f;

		/// <summary>Effective finger travel (panel px) that gives full steer deflection: where the handle reaches the ring.</summary>
		public const float SteerFullRadius = HandleMaxTravel;

		/// <summary>Effective finger travel (panel px) that does not steer at all; steer grows from zero at its edge (backlog #46).</summary>
		public const float DeadZoneRadius = 16f;

		/// <summary>Matches <c>.hud-joy-base</c> width/height in Hud.uss; used to centre the base on the touch without a layout query.</summary>
		public const float BaseSize = 300f;

		/// <summary>Matches <c>.hud-joy-handle</c> width/height in Hud.uss.</summary>
		public const float HandleSize = 132f;

		// Indexed by SettingsService.JoystickSize (S / M / L): the same ratios as the Settings preview's 150 / 190 / 230 rings.
		private static readonly float[] m_S_SizeScales = { 0.8f, 1f, 1.2f };

		private readonly VisualElement m_zone;
		private readonly VisualElement m_base;
		private readonly VisualElement m_handle;
		private readonly VisualElement m_boostButton;
		private readonly VisualElement m_idle;
		private readonly VisualElement m_idleHandle;
		// Which pointer each control holds, and which finger that was (a pointer id is reused by later fingers).
		private int m_joystickPointer = PointerId.invalidPointerId;
		private int m_joystickFinger;
		private int m_boostPointer = PointerId.invalidPointerId;
		private int m_boostFinger;
		private Vector2 m_origin;
		private bool m_enabled = true;
		private float m_scale = 1f;
		private float m_sensitivity = 1f;

		/// <summary>Steer in -1..1 per axis, up positive (matches PlaneController.TouchSteer).</summary>
		public event Action<Vector2> SteerChanged;

		public event Action<bool> BoostChanged;

		public HudTouchControls(VisualElement root)
		{
			m_zone = root.Q<VisualElement>("touch-joystick-zone");
			m_base = root.Q<VisualElement>("touch-joystick-background");
			m_handle = root.Q<VisualElement>("touch-joystick-handle");
			m_boostButton = root.Q<VisualElement>("touch-boost-button");
			m_idle = root.Q<VisualElement>("touch-joystick-idle");
			m_idleHandle = root.Q<VisualElement>("touch-joystick-idle-handle");

			m_zone.RegisterCallback<PointerDownEvent>(evt => OnPointerDown(evt, m_zone));
			m_zone.RegisterCallback<PointerMoveEvent>(OnJoystickPointerMove);
			m_zone.RegisterCallback<PointerUpEvent>(OnJoystickPointerUp);
			m_zone.RegisterCallback<PointerCancelEvent>(OnJoystickPointerCancel);

			m_boostButton.AddManipulator(new PressedClassManipulator(playsSound: false));
			m_boostButton.RegisterCallback<PointerDownEvent>(evt => OnPointerDown(evt, m_boostButton));
			m_boostButton.RegisterCallback<PointerUpEvent>(OnBoostPointerUp);
			m_boostButton.RegisterCallback<PointerCancelEvent>(OnBoostPointerCancel);

			ApplyIdle();
		}

		/// <summary>
		/// Steer, length 0..1, for a finger <paramref name="delta"/> (effective panel px, y down) from the joystick centre at a
		/// size <paramref name="scale"/>: nothing inside the dead zone, then growing from zero to full at the ring.
		/// </summary>
		public static Vector2 SteerFrom(Vector2 delta, float scale)
		{
			var distance = delta.magnitude;
			var dead = DeadZoneRadius * scale;
			if (distance <= dead) return Vector2.zero;

			return delta / distance * Mathf.Clamp01((distance - dead) / (SteerFullRadius * scale - dead));
		}

		/// <summary>Sizes the resting joystick to the JOYSTICK SIZE setting; its side follows the HUD root's hand modifier (USS).</summary>
		public void ApplyIdle()
		{
			var scale = m_S_SizeScales[SettingsService.JoystickSize];
			SetSize(m_idle, BaseSize * scale);
			SetSize(m_idleHandle, HandleSize * scale);

			// Centred on its anchor, a point mirrored from the boost button's centre.
			m_idle.style.left = -BaseSize * scale * 0.5f;
			m_idle.style.top = -BaseSize * scale * 0.5f;
		}

		/// <summary>
		/// Turns the controls off (run ended) or back on. Disabling releases any held finger, so steer and boost fall back
		/// to zero and the joystick base disappears; while off, new touches are ignored.
		/// </summary>
		public void SetEnabled(bool enabled)
		{
			if (m_enabled == enabled) return;
			m_enabled = enabled;
			if (enabled)
			{
				SetIdleVisible(true);
				return;
			}

			for (var i = 0; i < PointerId.maxPointers; i++)
			{
				if (m_zone.HasPointerCapture(i)) m_zone.ReleasePointer(i);
				if (m_boostButton.HasPointerCapture(i)) m_boostButton.ReleasePointer(i);
			}

			ResetJoystick();
			ResetBoost();
		}

		/// <summary>Shows the joystick base at <paramref name="origin"/> (panel px) with the handle offset; used by the gallery preview.</summary>
		public void ShowPreview(Vector2 origin, Vector2 handleOffset)
		{
			ApplySettings();
			PlaceBase(origin);
			SetHandle(handleOffset);
			SetIdleVisible(false);
		}

		public void HidePreview()
		{
			HideBase();
			SetIdleVisible(m_enabled);
		}

		// Both controls' presses come here, delivered to the zone or to BOOST.
		private void OnPointerDown(PointerDownEvent evt, VisualElement deliveredTo)
		{
			if (!m_enabled) return;

			// Another press from a finger that is already held (see the class summary): it changes nothing.
			var finger = FingerId(evt.pointerId);
			if (IsHeld(m_joystickPointer, m_joystickFinger, evt.pointerId, finger) || IsHeld(m_boostPointer, m_boostFinger, evt.pointerId, finger)) return;

			// Backlog #45: a new finger can reach the wrong control (the id and position of one that has just lifted), so it goes
			// to what is really under it.
			var position = FingerPosition(evt);
			var under = Under(position);
			var target = under == m_zone ? m_zone : IsBoost(under) ? m_boostButton : null;
			if (target != deliveredTo)
			{
				deliveredTo.ReleasePointer(evt.pointerId);
				if (deliveredTo == m_boostButton) m_boostButton.RemoveFromClassList(PressedClassManipulator.PressedClassName);
				Debug.Log($"[Touch] pointer {evt.pointerId} reached {deliveredTo.name} but is at {position}, not on it");
			}

			// An id still held for an earlier finger belongs to this one now.
			if (evt.pointerId == m_joystickPointer && target != m_zone) EndJoystick(evt.pointerId);
			if (evt.pointerId == m_boostPointer && target != m_boostButton) EndBoost(evt.pointerId);

			if (target == m_zone) StartJoystick(evt.pointerId, position);
			else if (target == m_boostButton) StartBoost(evt.pointerId);
		}

		private static bool IsHeld(int heldPointer, int heldFinger, int pointerId, int finger) => pointerId == heldPointer && finger == heldFinger;

		// The Input System's record of the finger behind a touch pointer; null for a mouse or a pen.
		private static TouchControl Finger(int pointerId)
		{
			var screen = Touchscreen.current;
			var slot = pointerId - PointerId.touchPointerIdBase;
			if (screen == null || slot < 0 || slot >= PointerId.touchPointerCount || slot >= screen.touches.Count) return null;

			return screen.touches[slot];
		}

		private static int FingerId(int pointerId) => Finger(pointerId)?.touchId.ReadValue() ?? 0;

		// Where a finger really is, in panel px. The event's own position serves for a mouse or a pen.
		private Vector2 FingerPosition(IPointerEvent evt)
		{
			var finger = Finger(evt.pointerId);
			if (finger == null || m_zone.panel == null) return evt.position;

			var screen = finger.position.ReadValue();
			return RuntimePanelUtils.ScreenToPanel(m_zone.panel, new Vector2(screen.x, Screen.height - screen.y));
		}

		private void StartJoystick(int pointerId, Vector2 position)
		{
			// The newest finger owns the stick.
			if (m_joystickPointer != PointerId.invalidPointerId && m_joystickPointer != pointerId) m_zone.ReleasePointer(m_joystickPointer);
			m_joystickPointer = pointerId;
			m_joystickFinger = FingerId(pointerId);
			m_zone.CapturePointer(pointerId);

			ApplySettings();
			m_origin = position;
			PlaceBase(m_origin);
			SetIdleVisible(false);
			UpdateJoystick(position);
		}

		private void OnJoystickPointerMove(PointerMoveEvent evt)
		{
			if (evt.pointerId != m_joystickPointer || !m_zone.HasPointerCapture(evt.pointerId)) return;
			UpdateJoystick(evt.position);
		}

		private void OnJoystickPointerUp(PointerUpEvent evt) => EndJoystick(evt.pointerId);

		private void OnJoystickPointerCancel(PointerCancelEvent evt) => EndJoystick(evt.pointerId);

		private void EndJoystick(int pointerId)
		{
			if (pointerId != m_joystickPointer) return;
			m_zone.ReleasePointer(pointerId);
			ResetJoystick();
		}

		// The element a press at this panel position really lands on, captures aside.
		private VisualElement Under(Vector2 position) => m_zone.panel?.Pick(position);

		private bool IsBoost(VisualElement element) => element != null && (element == m_boostButton || m_boostButton.Contains(element));

		// Size and sensitivity are read from the settings at every touch-down (cheap), so they are never stale: the player
		// changes them in the menu's Settings screen, long after this view was built.
		private void ApplySettings()
		{
			m_scale = m_S_SizeScales[SettingsService.JoystickSize];
			m_sensitivity = SettingsService.Sensitivity;

			SetSize(m_base, BaseSize * m_scale);
			SetSize(m_handle, HandleSize * m_scale);
		}

		private static void SetSize(VisualElement element, float size)
		{
			element.style.width = size;
			element.style.height = size;
			element.style.borderTopLeftRadius = size * 0.5f;
			element.style.borderTopRightRadius = size * 0.5f;
			element.style.borderBottomLeftRadius = size * 0.5f;
			element.style.borderBottomRightRadius = size * 0.5f;
		}

		private void PlaceBase(Vector2 origin)
		{
			var halfSize = BaseSize * m_scale * 0.5f;
			m_base.style.left = origin.x - halfSize;
			m_base.style.top = origin.y - halfSize;
			m_base.style.display = DisplayStyle.Flex;
		}

		private void HideBase()
		{
			m_base.style.display = DisplayStyle.None;
			SetHandle(Vector2.zero);
		}

		private void SetHandle(Vector2 offset)
		{
			m_handle.style.translate = new StyleTranslate(new Translate(offset.x, offset.y, 0f));
		}

		private void UpdateJoystick(Vector2 pointerPosition)
		{
			// Sensitivity scales the finger offset, like the Settings preview: the handle and the steer both follow it.
			var delta = (pointerPosition - m_origin) * m_sensitivity;

			SetHandle(Vector2.ClampMagnitude(delta, HandleMaxTravel * m_scale));

			// UI-space Y grows downward; gameplay steer Y is "up positive" (matches PlaneController.Velocity.y).
			var steer = SteerFrom(delta, m_scale);
			SteerChanged?.Invoke(new Vector2(steer.x, -steer.y));
		}

		private void ResetJoystick()
		{
			m_joystickPointer = PointerId.invalidPointerId;
			HideBase();
			SetIdleVisible(m_enabled);
			SteerChanged?.Invoke(Vector2.zero);
		}

		private void SetIdleVisible(bool visible)
		{
			m_idle.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void StartBoost(int pointerId)
		{
			if (m_boostPointer != PointerId.invalidPointerId && m_boostPointer != pointerId) m_boostButton.ReleasePointer(m_boostPointer);
			m_boostPointer = pointerId;
			m_boostFinger = FingerId(pointerId);
			m_boostButton.CapturePointer(pointerId);
			// The press manipulator only sees presses delivered to the button; a rerouted one is shown here.
			m_boostButton.AddToClassList(PressedClassManipulator.PressedClassName);
			BoostChanged?.Invoke(true);
		}

		private void OnBoostPointerUp(PointerUpEvent evt) => EndBoost(evt.pointerId);

		private void OnBoostPointerCancel(PointerCancelEvent evt) => EndBoost(evt.pointerId);

		private void EndBoost(int pointerId)
		{
			if (pointerId != m_boostPointer) return;
			m_boostButton.ReleasePointer(pointerId);
			ResetBoost();
		}

		private void ResetBoost()
		{
			m_boostPointer = PointerId.invalidPointerId;
			m_boostButton.RemoveFromClassList(PressedClassManipulator.PressedClassName);
			BoostChanged?.Invoke(false);
		}
	}
}
