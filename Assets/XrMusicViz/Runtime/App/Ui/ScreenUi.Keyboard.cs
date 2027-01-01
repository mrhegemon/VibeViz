using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using XrMusicViz.Core;

namespace XrMusicViz.App.Ui
{
    public sealed partial class ScreenUi
    {
        // Keep keyboard actions identical to pointer actions, including disabled states.
        sealed class ActionButton : Button
        {
            readonly Action _action;
            public ActionButton(Action action) : base(action) => _action = action;
            public void Activate()
            {
                if (enabledInHierarchy) _action();
            }
        }

        readonly List<VisualElement> _tabStops = new List<VisualElement>();
        VisualElement _keyFocus;
        Button _sheetOwner;
        int _anchorLane;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public string FocusedControl => _keyFocus?.name ?? string.Empty;
#endif

        void PrepareKeyboard()
        {
            // Input System emits a second navigation event for the same keyboard press.
            // Let gamepads and assistive navigation through without duplicating key actions.
            _root.RegisterCallback<NavigationMoveEvent>(e =>
            {
                Keyboard k = Keyboard.current;
                if (k != null && (k.tabKey.isPressed || k.leftArrowKey.isPressed || k.rightArrowKey.isPressed
                    || k.upArrowKey.isPressed || k.downArrowKey.isPressed))
                    e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                Keyboard k = Keyboard.current;
                if (k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed))
                    e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Tab || (!EditingSearch && (e.keyCode == KeyCode.Return ||
                    e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space)))
                    e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerDownEvent>(_ => FocusKey(null), TrickleDown.TrickleDown);
        }

        bool EditingSearch
        {
            get
            {
                if (!BrowserOpen) return false;
                var focus = _root.panel?.focusController.focusedElement as VisualElement;
                return focus != null && (focus == _search || _search.Contains(focus));
            }
        }

        void FocusKey(VisualElement next)
        {
            if (next == _keyFocus && next != null)
            {
                next.Focus();
                return;
            }
            if (_keyFocus != null)
            {
                _keyFocus.RemoveFromClassList("xr-key-focus");
                if (next == null) _keyFocus.Blur();
            }
            _keyFocus = next;
            if (next == null) return;
            _idle = 0f;
            next.AddToClassList("xr-key-focus");
            next.Focus();
            var scroll = next.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return;
            // A different page of the grid may have become visible on this key.
            next.schedule.Execute(() =>
            {
                if (_keyFocus == next && scroll.Contains(next)) scroll.ScrollTo(next);
            });
        }

        void CollectStops(VisualElement element)
        {
            if (!element.enabledInHierarchy || element.style.display == DisplayStyle.None ||
                element.resolvedStyle.display == DisplayStyle.None) return;
            if (element is ActionButton || element == _search || element == _volume || element == _audioLevel)
            {
                // One tab stop for the entire grid, then arrow keys for individual steps.
                if (!element.ClassListContains("xr-step") || element == _cells[_anchorLane * BeatPattern.Steps + _anchorStep])
                    _tabStops.Add(element);
                return;
            }
            for (int i = 0; i < element.childCount; i++) CollectStops(element[i]);
        }

        void MoveTab(int direction)
        {
            _tabStops.Clear();
            if (BrowserOpen) CollectStops(_scrim);
            else
            {
                if (!SheetOpen) CollectStops(_errorActions);
                CollectStops(PadsOpen ? _padsSheet : StepsOpen ? _stepsSheet :
                    IsShown(_sourceSheet) ? _sourceSheet : IsShown(_lookSheet) ? _lookSheet :
                    IsShown(_helpSheet) ? _helpSheet : _dock);
            }
            int count = _tabStops.Count;
            if (count == 0) return;
            int index = _tabStops.IndexOf(EditingSearch ? _search : _keyFocus);
            if (index < 0) index = direction < 0 ? 0 : -1;
            FocusKey(_tabStops[(index + direction + count) % count]);
        }

        internal static int MoveGridCell(int lane, int step, int dx, int dy)
        {
            int row = Mathf.Clamp(lane + dy, 0, BeatPattern.Lanes - 1);
            int column = Mathf.Clamp(step + dx, 0, BeatPattern.Steps - 1);
            return row * BeatPattern.Steps + column;
        }

        void MoveGrid(int dx, int dy)
        {
            int index = MoveGridCell(_anchorLane, _anchorStep, dx, dy);
            _anchorLane = index / BeatPattern.Steps;
            int step = index % BeatPattern.Steps;
            if (step / _pageSize != _anchorStep / _pageSize) ShowPage(step);
            _anchorStep = step;
            FocusKey(_cells[index]);
        }

        // Keep arrows on scenes (or their bookmark buttons). The rendered positions
        // account for filtering, recent-first order and columns changing on rotation.
        bool MoveGallery(int dx, int dy)
        {
            if (_keyFocus is not Button button) return false;
            bool bookmark = button.ClassListContains("xr-bookmark");
            if (!bookmark && !button.ClassListContains("xr-tile")) return false;
            Vector2 origin = button.parent.worldBound.center;
            Button nearest = null;
            float distance = float.PositiveInfinity;
            foreach (Button item in bookmark ? _bookmarks : _tiles)
            {
                if (item == button || !IsShown(item.parent)) continue;
                Vector2 delta = item.parent.worldBound.center - origin;
                if (dx != 0 && (Mathf.Abs(delta.y) > 1f || delta.x * dx <= 0)) continue;
                if (dy != 0 && delta.y * dy <= 0) continue;
                if (delta.sqrMagnitude >= distance) continue;
                nearest = item;
                distance = delta.sqrMagnitude;
            }
            if (nearest != null) FocusKey(nearest);
            else if (dy < 0) FocusKey(_search);
            return true;
        }

        // Return true only when this UI owns the key. Shortcuts stay available outside text entry.
        public bool HandleKeyboard(Keyboard keyboard)
        {
            if (!_active || keyboard == null) return false;
            bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            bool space = keyboard.spaceKey.wasPressedThisFrame;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SheetOpen) CloseSheets();
                else FocusKey(null);
                return true;
            }
            if (_state.CanShareBeats && keyboard.ctrlKey.isPressed && !EditingSearch)
            {
                if (keyboard.vKey.wasPressedThisFrame)
                {
                    Send(UiCommandType.PasteBeatLink);
                    return true;
                }
                if (StepsOpen && keyboard.cKey.wasPressedThisFrame)
                {
                    Send(UiCommandType.CopyBeatLink);
                    return true;
                }
            }
            if (!_state.PreviewingBeat && keyboard.ctrlKey.isPressed && keyboard.fKey.wasPressedThisFrame)
            {
                if (!BrowserOpen) OpenBrowser();
                _search.schedule.Execute(() => { if (BrowserOpen) FocusKey(_search); });
                return true;
            }
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                _userHidden = false;
                _idle = 0f;
                MoveTab(keyboard.shiftKey.isPressed ? -1 : 1);
                return true;
            }
            if (EditingSearch)
            {
                if ((enter || keyboard.downArrowKey.wasPressedThisFrame) && _firstResult != null) FocusKey(_firstResult);
                return true;
            }
            int dx = keyboard.leftArrowKey.wasPressedThisFrame ? -1 : keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0;
            int dy = keyboard.upArrowKey.wasPressedThisFrame ? -1 : keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0;
            if (IsShown(_helpSheet))
            {
                var scroll = Explaining ? _explanation : _guideScroll;
                int pages = keyboard.pageUpKey.wasPressedThisFrame ? -1 : keyboard.pageDownKey.wasPressedThisFrame ? 1 : 0;
                if (dy != 0 || pages != 0)
                {
                    scroll.scrollOffset += Vector2.up * (dy * 48f + pages * scroll.contentViewport.layout.height * 0.85f);
                    return true;
                }
            }
            if (BrowserOpen && (dx != 0 || dy != 0) && MoveGallery(dx, dy)) return true;
            if (StepsOpen && (_keyFocus == null || _keyFocus.ClassListContains("xr-step")))
            {
                if (dx != 0 || dy != 0 || enter || space)
                {
                    MoveGrid(dx, dy);
                    if (enter || space) ((ActionButton)_keyFocus).Activate();
                    return true;
                }
            }
            if (_keyFocus is ActionButton button && (enter || space))
            {
                button.Activate();
                return true;
            }
            if (_keyFocus is Slider slider && (dx != 0 || dy != 0))
            {
                slider.value = Mathf.Clamp01(slider.value + (dx - dy) * 0.05f);
                return true;
            }
            if ((BrowserOpen || SheetOpen && _keyFocus != null) && (dx != 0 || dy != 0))
            {
                MoveTab(dx == 0 ? dy : dx);
                return true;
            }
            if (_state.PreviewingBeat)
            {
                if (keyboard.eKey.wasPressedThisFrame) CloseSheets();
                else if (keyboard.jKey.wasPressedThisFrame && !keyboard.shiftKey.isPressed) Send(UiCommandType.PlayPause);
                return true;
            }
            return BrowserOpen;
        }
    }
}
