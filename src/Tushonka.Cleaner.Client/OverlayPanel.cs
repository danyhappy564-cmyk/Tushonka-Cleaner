using System.Collections.Generic;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// The top-left panel. The plugin rebuilds the rows once per second (<see cref="Begin"/> ... <see cref="Bar"/>);
    /// OnGUI only draws them. Sections get a tinted title strip and a gap so memory / frames / mods / hitches
    /// don't run into each other.
    /// </summary>
    internal sealed class OverlayPanel
    {
        public static readonly Color Red = new Color(1f, 0.42f, 0.38f);
        public static readonly Color Yellow = new Color(1f, 0.82f, 0.35f);
        public static readonly Color Green = new Color(0.35f, 0.85f, 0.45f);
        public static readonly Color Blue = new Color(0.4f, 0.68f, 1f);
        public static readonly Color Purple = new Color(0.78f, 0.55f, 1f);
        public static readonly Color Gray = new Color(0.62f, 0.62f, 0.62f);
        public static readonly Color Dim = new Color(0.78f, 0.78f, 0.78f);

        private const float Pad = 6f;
        private const float LineHeight = 18f;
        private const float HeaderHeight = 20f;
        private const float SectionGap = 6f;
        private const float NameWidth = 165f;
        private const float BarWidth = 200f;
        private const float ValueWidth = 125f;
        private const float Width = Pad * 2 + NameWidth + BarWidth + ValueWidth + 8f;
        private const float TextWidth = Width - Pad * 2 - 6f;

        private const float Opacity = 0.86f;
        private static readonly Color Background = new Color(0.07f, 0.08f, 0.08f, 1f);

        private enum Kind
        {
            Header,
            Text,
            Bar,
        }

        private struct Row
        {
            public Kind Kind;
            public string Text;
            public string Right;
            public float Fraction;
            public Color Color;
            public Color Accent;
            public float Height;
            public GUIContent Content;
            public GUIContent RightContent;
        }

        private readonly List<Row> _rows = new List<Row>();
        private Color _sectionAccent = Color.white;
        private GUIStyle _label;
        private GUIStyle _labelRight;
        private GUIStyle _header;
        private GUIStyle _wrap;
        private Texture2D _white;
        private Color _color;
        private float _height = -1f;
        private RenderTexture _picture;

        public bool IsEmpty => _rows.Count == 0;

        public void Begin()
        {
            _rows.Clear();
            _height = -1f;
        }

        /// <summary>Starts a section: a tinted title strip, optional summary text on the right.</summary>
        public void Header(string title, Color accent, string right = null)
        {
            _sectionAccent = accent;
            _rows.Add(new Row { Kind = Kind.Header, Text = title, Right = right, Accent = accent });
        }

        public void Text(string text, Color? color = null)
        {
            _rows.Add(new Row { Kind = Kind.Text, Text = text, Color = color ?? Color.white, Accent = _sectionAccent, Height = -1f });
        }

        public void Bar(string name, float fraction, string value, Color color)
        {
            _rows.Add(new Row { Kind = Kind.Bar, Text = name, Right = value, Fraction = Mathf.Clamp01(fraction), Color = color, Accent = _sectionAccent });
        }

        public void Draw(float x, float y)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            // Drawing the rows costs about 0.26 ms, and they only change once per second. So they are drawn into a picture when
            // they change, and every other frame draws that one picture.
            if (_height < 0f || _picture == null || !_picture.IsCreated())
            {
                Render();
            }

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Opacity);
            GUI.DrawTexture(new Rect(x, y, _picture.width, _picture.height), _picture);
            GUI.color = previous;
        }

        /// <summary>
        /// Draws one sample row of each kind and throws it away. The first drawing prepares the fonts, which stops the game for
        /// about half a second: done while the game is still starting, nobody sees it.
        /// </summary>
        public void WarmUp(string sample)
        {
            Begin();
            Header(sample, Green, sample);
            Text(sample);
            Bar(sample, 0.5f, sample, Green);
            Render();
            Begin();
        }

        private void Render()
        {
            EnsureStyles();
            Measure();
            int width = Mathf.CeilToInt(Width);
            int height = Mathf.CeilToInt(_height);
            if (_picture == null || _picture.width != width || _picture.height != height)
            {
                if (_picture != null)
                {
                    _picture.Release();
                    UnityEngine.Object.Destroy(_picture);
                }

                _picture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
                _picture.Create();
            }

            RenderTexture target = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                RenderTexture.active = _picture;
                GL.LoadPixelMatrix(0f, width, height, 0f);
                GL.Clear(true, true, Background);
                DrawRows();
            }
            finally
            {
                RenderTexture.active = target;
                GL.PopMatrix();
            }
        }

        private void DrawRows()
        {
            const float x = 0f;
            Color previous = GUI.color;
            _color = previous;
            Texture2D white = _white;
            float cy = Pad;

            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                switch (row.Kind)
                {
                    case Kind.Header:
                        if (i > 0)
                        {
                            cy += SectionGap;
                        }

                        Tint(new Color(row.Accent.r, row.Accent.g, row.Accent.b, 0.28f));
                        GUI.DrawTexture(new Rect(x + 2f, cy, Width - 4f, HeaderHeight), white);
                        Tint(row.Accent);
                        GUI.DrawTexture(new Rect(x + 2f, cy, 3f, HeaderHeight), white);
                        Tint(Color.white);
                        Put(_header, new Rect(x + Pad + 4f, cy, Width - Pad * 2, HeaderHeight), row.Content);
                        if (row.RightContent != null)
                        {
                            Put(_labelRight, new Rect(x + Pad, cy, Width - Pad * 2 - 2f, HeaderHeight), row.RightContent);
                        }

                        cy += HeaderHeight;
                        break;

                    case Kind.Text:
                        Tint(row.Color);
                        Put(_wrap, new Rect(x + Pad + 6f, cy, TextWidth, row.Height), row.Content);
                        cy += row.Height;
                        break;

                    case Kind.Bar:
                        Tint(new Color(1f, 1f, 1f, 0.12f));
                        GUI.DrawTexture(new Rect(x + Pad + NameWidth, cy + 4f, BarWidth, LineHeight - 8f), white);
                        Tint(row.Color);
                        GUI.DrawTexture(new Rect(x + Pad + NameWidth, cy + 4f, BarWidth * row.Fraction, LineHeight - 8f), white);
                        Tint(Color.white);
                        Put(_label, new Rect(x + Pad + 6f, cy, NameWidth - 6f, LineHeight), row.Content);
                        Put(_label, new Rect(x + Pad + NameWidth + BarWidth + 6f, cy, ValueWidth, LineHeight), row.RightContent);
                        cy += LineHeight;
                        break;
                }
            }

            Tint(previous);
        }

        /// <summary>Once per rebuild: the text objects, and the height of long lines (suspect messages wrap instead of being cut off).</summary>
        private void Measure()
        {
            float height = Pad;
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                row.Content = new GUIContent(row.Text ?? string.Empty);
                row.RightContent = string.IsNullOrEmpty(row.Right) ? null : new GUIContent(row.Right);
                if (row.Kind == Kind.Text)
                {
                    row.Height = Mathf.Max(LineHeight, _wrap.CalcHeight(row.Content, TextWidth) + 3f);
                }

                _rows[i] = row;
                height += row.Kind == Kind.Header ? HeaderHeight + (i > 0 ? SectionGap : 0f) : row.Kind == Kind.Text ? row.Height : LineHeight;
            }

            _height = height + Pad;
        }

        private static void Put(GUIStyle style, Rect at, GUIContent content)
        {
            if (content != null)
            {
                style.Draw(at, content, false, false, false, false);
            }
        }

        private void Tint(Color color)
        {
            if (color != _color)
            {
                _color = color;
                GUI.color = color;
            }
        }

        private void EnsureStyles()
        {
            if (_label != null)
            {
                return;
            }

            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(3, 3, 0, 0), // the default 3 px above and below cut the letters in an 18 px row
            };
            _label.normal.textColor = Color.white;
            _labelRight = new GUIStyle(_label) { alignment = TextAnchor.MiddleRight, fontSize = 12 };
            _labelRight.normal.textColor = Dim;
            _header = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _wrap = new GUIStyle(_label) { wordWrap = true, alignment = TextAnchor.UpperLeft };
        }
    }
}
