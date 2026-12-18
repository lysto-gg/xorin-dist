using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using Xorin.Editor.Tools.Debugging;
using InputKey = UnityEngine.InputSystem.Key;

namespace Xorin.Editor.InputSystem
{
    /// <summary>
    /// Phase 92c: play_and_check's mouse and keyboard, so a pointer handler
    /// (through the UI input module), a script reading Mouse.current or
    /// Keyboard.current, and the game's actions all see the input, as for a user
    /// in an Input-System-only project.
    ///
    /// Feedback (Dec 2026, a Unity 6 creature project: W never moved the
    /// character). Two ways keys were lost, both reproduced:
    /// - Focus. In the Editor the game only gets keyboard and mouse input while
    ///   the Game view has focus; a click in the Xorin window, or a Game view set to
    ///   Play Unfocused, disabled the keyboard and W never reached the game. For the
    ///   check, input goes to the game whatever has focus (as Unity's own input
    ///   tests do), with a copy of the project's input settings, never saved, put
    ///   back after.
    /// - A new keyboard. Keys went to a keyboard added at the first key step, so a
    ///   script that kept Keyboard.current from Awake (or a PlayerInput paired at
    ///   start) still read the real one. Keys now go to the game's own keyboard.
    /// The mouse stays a separate one, added only for pointer steps: the real mouse
    /// moves all the time and would shift a click under way.
    /// Known trade-off: the keyboard is shared, and while the check runs the game
    /// gets input whatever has focus, so a real key typed during a hold (in the
    /// Xorin box, say) sends the keyboard's whole state and lets go of the held
    /// key. "reached_game" says the game saw the press, not that it lasted.
    /// </summary>
    internal sealed class InputSystemVirtualInput : IVirtualInput
    {
        private const string UnityDebugMap = "Debug Menu";
        internal const string CheckSettingsName = "Xorin Play check input settings";

        private bool _begun;
        private Keyboard _keyboard;
        private bool _addedKeyboard;
        private Mouse _mouse;
        private readonly HashSet<InputKey> _held = new HashSet<InputKey>();
        // Every key the check pressed.
        private readonly HashSet<InputKey> _pressed = new HashSet<InputKey>();
        // Keys held whose press a game update saw (Update or FixedUpdate), since
        // their last press.
        private readonly HashSet<InputKey> _reached = new HashSet<InputKey>();
        private bool _keysSent;
        private Vector2 _position;
        // Held buttons as MouseState's bits (left 1, right 2, middle 4).
        private ushort _buttons;
        private string _used;
        private InputSettings _projectSettings;

        [InitializeOnLoadMethod]
        private static void Register()
        {
            // Not in asset import workers. Unity's own check: this file ships as
            // source, and the obfuscated DLL renames XorinEditorProcess.
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            VirtualInputRegistry.Factory = () => new InputSystemVirtualInput();
            // A check cut short by a reload: the project's settings come back (once
            // the Input System has started). Entering Play mode reloads too, and the
            // check may have begun by then: its copy is left alone.
            EditorApplication.delayCall += RestoreLeftover;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        // The check whose copy of the input settings is in use, if one is.
        private static InputSystemVirtualInput s_running;

        internal static void RestoreLeftover()
        {
            if (s_running == null) RestoreProjectSettings(null);
        }

        // Play mode ended without the check's End (stopped by hand, say).
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            var running = s_running;
            s_running = null;
            RestoreProjectSettings(running?._projectSettings);
        }

        public void Begin()
        {
            if (_begun) return;
            _begun = true;
            InputToGameWhateverHasFocus();
            _keyboard = Keyboard.current;
            if (_keyboard == null)
            {
                _keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>("XorinVirtualKeyboard");
                _addedKeyboard = true;
            }
            // Turned off while the Game view had no focus, before the check began.
            // Always: `enabled` says true for such a device during an Editor update,
            // where this runs (live, 2026-12-14: Play Unfocused kept it off).
            // Enabling an enabled device does nothing.
            UnityEngine.InputSystem.InputSystem.EnableDevice(_keyboard);
            UnityEngine.InputSystem.InputSystem.onActionChange += OnActionChange;
            UnityEngine.InputSystem.InputSystem.onAfterUpdate += OnAfterUpdate;
        }

        private void EnsureMouse()
        {
            Begin();
            if (_mouse != null) return;
            // From where the game's pointer is, not the corner.
            _position = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            _mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>("XorinVirtualMouse");
            UnityEngine.InputSystem.InputSystem.EnableDevice(_mouse);
            _mouse.MakeCurrent();
        }

        // The project's input settings with input going to the game whatever has
        // focus, while the check runs.
        private void InputToGameWhateverHasFocus()
        {
#if XORIN_INPUT_SYSTEM_FOCUS
            var current = UnityEngine.InputSystem.InputSystem.settings;
            if (current == null || current.name == CheckSettingsName) return;
            var copy = UnityEngine.Object.Instantiate(current);
            copy.name = CheckSettingsName;
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            copy.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // The Input System destroys the settings it replaces when they are its
            // own defaults (a project with no settings asset; HideAndDontSave),
            // from 1.20 at least. One flag off keeps them for putting back.
            if (current.hideFlags == HideFlags.HideAndDontSave) current.hideFlags = KeptDefaults;
            _projectSettings = current;
            s_running = this;
            // Not an asset, so the Input System does not record it in the project.
            UnityEngine.InputSystem.InputSystem.settings = copy;
#endif
        }

        /// <summary>
        /// The project's input settings back in place of the check's copy, if the
        /// copy is in use; leftover copies are destroyed. Without the settings it
        /// replaced (after a reload), the project's settings asset, else defaults.
        /// </summary>
        internal static void RestoreProjectSettings(InputSettings project)
        {
#if XORIN_INPUT_SYSTEM_FOCUS
            var current = UnityEngine.InputSystem.InputSystem.settings;
            if (current != null && current.name == CheckSettingsName)
            {
                if (project == null || project.name == CheckSettingsName)
                    project = EditorBuildSettings.TryGetConfigObject("com.unity.input.settings", out InputSettings asset)
                        && asset != null ? asset : KeptDefaultsOrNew();
                UnityEngine.InputSystem.InputSystem.settings = project;
            }
            var inUse = UnityEngine.InputSystem.InputSystem.settings;
            if (inUse != null && inUse.hideFlags == KeptDefaults) inUse.hideFlags = HideFlags.HideAndDontSave;
            if (s_running != null && UnityEngine.InputSystem.InputSystem.settings.name != CheckSettingsName)
                s_running = null;
            foreach (var leftover in Resources.FindObjectsOfTypeAll<InputSettings>())
                if (leftover != null && leftover.name == CheckSettingsName && leftover != UnityEngine.InputSystem.InputSystem.settings)
                    UnityEngine.Object.DestroyImmediate(leftover);
#endif
        }

#if XORIN_INPUT_SYSTEM_FOCUS
        // The Input System's own default settings while the check's copy is in use.
        private const HideFlags KeptDefaults = HideFlags.HideAndDontSave & ~HideFlags.NotEditable;

        // After a reload: the defaults the check kept, else new ones.
        private static InputSettings KeptDefaultsOrNew()
        {
            foreach (var kept in Resources.FindObjectsOfTypeAll<InputSettings>())
                if (kept != null && kept.hideFlags == KeptDefaults && kept.name != CheckSettingsName) return kept;
            return DefaultSettings();
        }

        // As the Input System makes its own when a project has no settings asset:
        // kept when Play mode ends. Without the flags Unity unloads it as unused,
        // and the Input System is left with a destroyed object (live, 2026-12-14).
        private static InputSettings DefaultSettings()
        {
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.hideFlags = HideFlags.HideAndDontSave;
            return settings;
        }
#endif

        public string TakeUsed()
        {
            string used = _used;
            _used = null;
            return used;
        }

        // Phase 99e: an action these devices started or performed. These don't count:
        // the pointer's position (the UI module's Point follows every mouse event,
        // so it would make each click "used"); keys reaching only a map named "UI"
        // (Navigate takes WASD even while the game's controls are off); Unity's own
        // Rendering Debugger ("Debug Menu", always on in the Editor; its Debug
        // Multiplier takes Shift, LTS1 2026-10-30); and the project-wide actions
        // no game script reads.
        private void OnActionChange(object changed, InputActionChange change)
        {
            if (change != InputActionChange.ActionStarted && change != InputActionChange.ActionPerformed) return;
            if (!(changed is InputAction action)) return;
            if (action.actionMap?.name == UnityDebugMap) return;
            if (IsUnreadProjectWide(action)) return;
            var control = action.activeControl;
            if (control == null) return;
            // On the shared keyboard, only the keys the check pressed: not the
            // user's own typing.
            bool used = _mouse != null && control.device == _mouse
                ? control != _mouse.position && control.parent != _mouse.position
                : control.device == _keyboard && action.actionMap?.name != "UI"
                    && control is KeyControl key && _pressed.Contains(key.keyCode);
            if (used && _used == null)
                _used = action.actionMap != null ? action.actionMap.name + "/" + action.name : action.name;
        }

        // A held key the game's own update sees pressed has reached the game. Editor
        // updates keep a state of their own, which the game does not read.
        private void OnAfterUpdate()
        {
            if (_keyboard == null || _held.Count == 0) return;
            var update = InputState.currentUpdateType;
            if (update != InputUpdateType.Dynamic && update != InputUpdateType.Fixed && update != InputUpdateType.Manual)
                return;
            foreach (var key in _held)
                if (_keyboard[key].isPressed)
                    _reached.Add(key);
        }

        public bool? Reached(string key)
        {
            if (!_begun || !TryParseKey(key, out InputKey parsed)) return null;
            return _reached.Contains(parsed);
        }

        public void Pointer(Vector2 screenPosition, bool pressed)
        {
            EnsureMouse();
            _position = screenPosition;
            SetButton(MouseButton.Left, pressed);
            Send(Vector2.zero, Vector2.zero);
        }

        public void PointerDelta(Vector2 delta)
        {
            EnsureMouse();
            _position += delta;
            Send(delta, Vector2.zero);
        }

        public void PointerTo(Vector2 screenPosition)
        {
            EnsureMouse();
            Vector2 delta = screenPosition - _position;
            _position = screenPosition;
            Send(delta, Vector2.zero);
        }

        public bool Button(string button, bool pressed)
        {
            MouseButton which;
            switch ((button ?? "left").Trim().ToLowerInvariant())
            {
                case "left": which = MouseButton.Left; break;
                case "right": which = MouseButton.Right; break;
                case "middle": which = MouseButton.Middle; break;
                default: return false;
            }
            EnsureMouse();
            SetButton(which, pressed);
            Send(Vector2.zero, Vector2.zero);
            return true;
        }

        public void Scroll(float delta)
        {
            EnsureMouse();
            Send(Vector2.zero, new Vector2(0f, delta));
        }

        private void SetButton(MouseButton button, bool pressed)
        {
            ushort bit = (ushort)(1 << (int)button);
            _buttons = pressed ? (ushort)(_buttons | bit) : (ushort)(_buttons & ~bit);
        }

        private void Send(Vector2 delta, Vector2 scroll)
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(_mouse,
                new MouseState { position = _position, delta = delta, scroll = scroll, buttons = _buttons });
        }

        public bool Key(string key, bool pressed)
        {
            if (!TryParseKey(key, out InputKey parsed)) return false;
            Begin();
            if (pressed)
            {
                _held.Add(parsed);
                _pressed.Add(parsed);
                _reached.Remove(parsed);
            }
            else _held.Remove(parsed);
            SendKeys();
            return true;
        }

        private void SendKeys()
        {
            var held = new InputKey[_held.Count];
            _held.CopyTo(held);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(_keyboard, new KeyboardState(held));
            _keysSent = true;
        }

        // Unity enables the project-wide actions by itself in Play mode; they
        // show the game reacted only when a game script may read them, or a
        // PlayerInput uses them (Unity 6's templates set it up so).
        private static bool IsUnreadProjectWide(InputAction action)
        {
#if XORIN_INPUT_SYSTEM_PROJECT_ACTIONS && UNITY_2022_3_OR_NEWER
            var projectWide = UnityEngine.InputSystem.InputSystem.actions;
            if (projectWide == null || action.actionMap?.asset != projectWide || DirectDeviceReads.ProjectWideActionsRead)
                return false;
            foreach (var player in PlayerInput.all)
                if (player.actions == projectWide) return false;
            return true;
#else
            return false;
#endif
        }

        public void End()
        {
            UnityEngine.InputSystem.InputSystem.onActionChange -= OnActionChange;
            UnityEngine.InputSystem.InputSystem.onAfterUpdate -= OnAfterUpdate;
            if (_keyboard != null)
            {
                if (_addedKeyboard) UnityEngine.InputSystem.InputSystem.RemoveDevice(_keyboard);
                else if (_keysSent)
                {
                    // The game's own keyboard stays: its keys are let go.
                    _held.Clear();
                    SendKeys();
                }
            }
            if (_mouse != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(_mouse);
            if (_begun) RestoreProjectSettings(_projectSettings);
            if (s_running == this) s_running = null;
            _keyboard = null;
            _addedKeyboard = false;
            _mouse = null;
            _held.Clear();
            _pressed.Clear();
            _reached.Clear();
            _keysSent = false;
            _buttons = 0;
            _used = null;
            _projectSettings = null;
            _begun = false;
        }

        // "space", "W", "left arrow", "1", "enter": the Input System's Key names.
        internal static bool TryParseKey(string key, out InputKey parsed)
        {
            parsed = default;
            if (string.IsNullOrWhiteSpace(key)) return false;
            string name = key.Replace(" ", "").Replace("_", "");
            if (name.Length == 1 && char.IsDigit(name[0])) name = "Digit" + name;
            if (string.Equals(name, "return", StringComparison.OrdinalIgnoreCase)) name = "Enter";
            if (string.Equals(name, "esc", StringComparison.OrdinalIgnoreCase)) name = "Escape";
            // Phase 99e: "shift" is what a user calls it; the Input System has only
            // the left and right keys (live 2026-10-30: a Shift test sent nothing).
            switch (name.ToLowerInvariant())
            {
                case "shift": name = "LeftShift"; break;
                case "ctrl": case "control": name = "LeftCtrl"; break;
                case "alt": name = "LeftAlt"; break;
            }
            // Feedback #13: only a key's name. Enum.TryParse also takes numbers
            // ("10" is Backslash; "300" and "-1" are no key, and KeyboardState
            // writes them past its buffer, which can crash the Editor) and comma
            // lists ("W,A" is Digit7, the two values joined).
            if (name.Length == 0 || char.IsDigit(name[0])) // "_" leaves no name
                return false;
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c)) return false;
            return Enum.TryParse(name, true, out parsed) && parsed != InputKey.None
                && Enum.IsDefined(typeof(InputKey), parsed);
        }
    }
}
