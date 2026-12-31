using System;
using System.Collections.Generic;
using UnityEngine;
using XrMusicViz.Core;
using Icon = XrMusicViz.App.Ui.UiIcon.Kind;

namespace XrMusicViz.App.Hands
{
    public sealed partial class WorldSpaceHud
    {
        // Pages replace the existing 4 × 3 controls. Keep the scene header, aim
        // and poke histories alive, so a held press cannot enter the next page.
        const int HomeButtonCount = 15;
        const int GridCells = 12;
        const float StripHeight = 0.031f;
        readonly Dictionary<Icon, Mesh> _iconMeshes = new Dictionary<Icon, Mesh>();
        readonly Dictionary<string, Texture2D> _thumbnails = new Dictionary<string, Texture2D>();
        string _homeTitle = "VIBE VISION";
        Transform _statusStrip;
        TextMesh _statusLine;
        bool _showStrip;
        internal bool PageOpen { get; private set; }
        internal int MenuSlot { get; private set; }
        internal float PanelScale => _size;

        internal void SetPlacement(float distance, float drop, float tilt, float size)
        {
            _distance = Mathf.Clamp(distance, 0.38f, 0.64f);
            _drop = Mathf.Clamp(drop, 0.16f, 0.36f);
            _tilt = Mathf.Clamp(tilt, 0f, 36f);
            _size = Mathf.Clamp(size, 0.9f, 1.2f);
            RequestPlace();
        }

        Mesh IconMesh(Icon icon)
        {
            if (!_iconMeshes.TryGetValue(icon, out var mesh))
            {
                mesh = _icons.Build(icon);
                _iconMeshes.Add(icon, mesh);
                _owned.Add(mesh);
            }
            return mesh;
        }

        Texture2D Thumbnail(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return null;
            if (!_thumbnails.TryGetValue(scene, out var texture))
            {
                texture = Resources.Load<Texture2D>("Thumbs/" + HudCopy.ThumbnailKey(scene));
                _thumbnails.Add(scene, texture);
            }
            return texture;
        }

        static void FitText(TextMesh text, float height, float width)
        {
            text.characterSize = height / 11.5f;
            float used = text.GetComponent<Renderer>().localBounds.size.x;
            if (used > width) text.characterSize *= width / used;
        }

        // A single extra line, above Explain when it is open. Use it for
        // permission feedback as well as the opt-in frame diagnostics.
        float PanelTop => PanelH * 0.5f
            + (_explanationCard.gameObject.activeSelf ? ExplanationGap + ExplanationH : 0f)
            + (_showStrip ? ExplanationGap + StripHeight : 0f);

        void PlaceStatusStrip()
        {
            if (_statusStrip != null)
                _statusStrip.localPosition = new Vector3(0f, PanelTop - StripHeight * 0.5f, 0.006f);
        }

        internal void SetStatusStrip(string line)
        {
            bool show = !string.IsNullOrEmpty(line);
            if (!show && !_showStrip) return;
            if (_statusStrip == null)
            {
                _statusStrip = MakePlate("Feedback", _root, PanelW, StripHeight,
                    0.01f, PanelColor, 0f, _panelMat, 20).transform;
                _statusLine = CreateText("Message", _statusStrip, new Vector3(0f, 0f, -0.006f), 0.013f, TextAnchor.MiddleCenter);
                _statusLine.color = Mint;
            }
            if (show != _showStrip)
            {
                _showStrip = show;
                _statusStrip.gameObject.SetActive(show);
                PlaceStatusStrip();
            }
            if (show && line != _statusLine.text)
            {
                _statusLine.text = line;
                FitText(_statusLine, 0.013f, 0.37f);
            }
        }

        internal void BeginPage(string title)
        {
            if (_buttons.Length == HomeButtonCount)
            {
                Array.Resize(ref _buttons, HomeButtonCount + GridCells);
                for (int i = 0; i < GridCells; i++)
                {
                    ref var cell = ref _buttons[HomeButtonCount + i];
                    cell = MakeButton(i, "Item " + i, Action.MenuCell, Icon.Grid, "");
                    cell.Root.gameObject.SetActive(false);
                }
            }
            PageOpen = true;
            _title.text = title;
            FitText(_title, 0.0125f, 0.207f);
            for (int i = 0; i < GridCells; i++)
            {
                _buttons[i].Root.gameObject.SetActive(false);
                _buttons[HomeButtonCount + i].Root.gameObject.SetActive(false);
            }
        }

        internal void ClosePage()
        {
            if (!PageOpen) return;
            PageOpen = false;
            _title.text = _homeTitle;
            _title.characterSize = 0.0125f / 11.5f;
            for (int i = 0; i < GridCells; i++)
            {
                _buttons[i].Root.gameObject.SetActive(true);
                _buttons[HomeButtonCount + i].Root.gameObject.SetActive(false);
            }
        }

        internal void SetCell(int slot, Icon icon, string label, string detail, string hint,
            bool active = false, string scene = null)
        {
            ref var cell = ref _buttons[HomeButtonCount + slot];
            cell.Root.gameObject.SetActive(true);
            cell.Hint = hint;
            cell.EnabledState = active;
            cell.Appearance = -1;
            cell.Symbol.GetComponent<MeshFilter>().sharedMesh = IconMesh(icon);
            if (scene != null)
            {
                if (cell.Picture == null)
                {
                    cell.Picture = MakePlate("Thumbnail", cell.Plate, 0.038f, 0.024f, 0.003f,
                        Color.white, -0.007f, _panelMat, 22);
                    cell.Picture.transform.localPosition = new Vector3(-0.005f, 0.006f, -0.001f);
                }
                var texture = Thumbnail(scene);
                cell.Picture.enabled = texture != null;
                if (texture != null)
                {
                    _block ??= new MaterialPropertyBlock();
                    _block.Clear();
                    _block.SetTexture("_MainTex", texture);
                    cell.Picture.SetPropertyBlock(_block);
                }
            }
            else if (cell.Picture != null) cell.Picture.enabled = false;

            bool thumbnail = scene != null && cell.Picture.enabled;
            cell.Symbol.transform.localPosition = thumbnail ? new Vector3(0.026f, 0.006f, -0.002f)
                : new Vector3(-0.027f, 0f, -0.002f);
            cell.Symbol.enabled = !thumbnail || active;
            cell.Label.anchor = thumbnail ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            cell.Label.transform.localPosition = thumbnail ? new Vector3(0f, -0.013f, -0.002f)
                : new Vector3(-0.012f, string.IsNullOrEmpty(detail) ? 0f : 0.007f, -0.002f);
            cell.Label.text = label;
            FitText(cell.Label, thumbnail ? 0.0105f : 0.0125f, thumbnail ? 0.079f : 0.050f);
            cell.Detail.text = detail;
            FitText(cell.Detail, 0.0105f, 0.050f);
        }

        internal Vector3 CellPosition(int slot) => _buttons[HomeButtonCount + slot].Root.position;

        internal void ShowPlayhead(int step)
        {
            // No rebuilding text or allocating on each step change.
            for (int i = 0; i < 8; i++)
            {
                ref var cell = ref _buttons[HomeButtonCount + i];
                var filter = cell.Symbol.GetComponent<MeshFilter>();
                var mesh = IconMesh(i == step ? Icon.Play : cell.EnabledState ? Icon.Check : Icon.Pulse);
                if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            }
        }
    }
}
