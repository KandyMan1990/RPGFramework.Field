using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace RPGFramework.Field
{
    /// <summary>
    /// The field's picture on a screen of any shape: which of its cameras it is seen through, how much that shows, and the
    /// two black bars beside a picture that keeps its shape. The bars are painted, behind the fades and the windows, as what is
    /// outside a camera's viewport is left as it was.
    /// </summary>
    internal sealed class FieldView
    {
        private readonly VisualElement m_Bars;
        private readonly VisualElement m_FirstBar;
        private readonly VisualElement m_SecondBar;

        private Camera        m_Output;
        private FieldCamera[] m_Cameras;
        private FieldCamera   m_Live;

        internal FieldView()
        {
            m_Bars      = new VisualElement { name = "PictureBars", pickingMode = PickingMode.Ignore };
            m_FirstBar  = NewBar();
            m_SecondBar = NewBar();

            m_Output  = null;
            m_Cameras = Array.Empty<FieldCamera>();
            m_Live    = null;

            m_Bars.style.position = Position.Absolute;
            m_Bars.style.left     = 0f;
            m_Bars.style.top      = 0f;
            m_Bars.style.right    = 0f;
            m_Bars.style.bottom   = 0f;

            m_Bars.Add(m_FirstBar);
            m_Bars.Add(m_SecondBar);
        }

        /// <summary>Puts the bars at the back of <paramref name="screen" />, beside the picture <paramref name="output" /> draws.</summary>
        internal void Enter(Camera output, VisualElement screen)
        {
            m_Output = output;

            screen.Insert(0, m_Bars);
        }

        internal void Exit()
        {
            m_Bars.RemoveFromHierarchy();
        }

        internal void SetCameras(FieldCamera[] cameras)
        {
            m_Cameras = cameras;
            m_Live    = null;
        }

        /// <summary>Lets go of the field's cameras as it is unloaded, so a window resized before the next has loaded finds none.</summary>
        internal void ClearCameras()
        {
            SetCameras(Array.Empty<FieldCamera>());
        }

        internal void SetShown(bool shown)
        {
            m_Bars.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Looks through the camera of an id. Only that one is on, so nothing else can take the view.</summary>
        internal void LookThrough(byte id)
        {
            for (int i = 0; i < m_Cameras.Length; i++)
            {
                FieldCamera camera = m_Cameras[i];
                bool        live   = camera.Id == id;

                camera.SetLive(live);

                if (live)
                {
                    m_Live = camera;
                }
            }

            Fit();
        }

        /// <summary>
        /// Fits the picture to the screen as it now is. Every camera is fitted, as a blend shows two of them in the shape of
        /// the one it goes to.
        /// </summary>
        internal void Fit()
        {
            if (m_Live == null)
            {
                return;
            }

            // The size the UI is drawn at, never Unity's Screen: in the editor that is at times the Game view's window, its tab
            // and toolbar included, not the picture in it.
            IPanel panel = m_Bars.panel;
            Rect   units = panel.visualTree.layout;

            // Not a number until the panel is first laid out, which then says so.
            if (!(units.width > 0f))
            {
                return;
            }

            int     width   = (int)math.round(units.width  * panel.scaledPixelsPerPoint);
            int     height  = (int)math.round(units.height * panel.scaledPixelsPerPoint);
            RectInt picture = m_Live.KeepsShape ? PictureShape.Within(width, height, m_Live.Shape) : new RectInt(0, 0, width, height);
            float   shape   = (float)picture.width / picture.height;

            m_Output.rect = new Rect((float)picture.x / width, (float)picture.y / height, (float)picture.width / width, (float)picture.height / height);

            for (int i = 0; i < m_Cameras.Length; i++)
            {
                m_Cameras[i].Fit(shape);
            }

            PlaceBars(m_Output.rect);
        }

        // Down both sides of a picture narrower than the screen, and above and below one that is not.
        private void PlaceBars(Rect picture)
        {
            bool  sides  = picture.width < 1f;
            float first  = sides ? picture.xMin : 1f - picture.yMax;
            float second = sides ? 1f - picture.xMax : picture.yMin;

            Place(m_FirstBar,  sides, first);
            Place(m_SecondBar, sides, second);

            m_FirstBar.style.left    = 0f;
            m_FirstBar.style.top     = 0f;
            m_SecondBar.style.right  = 0f;
            m_SecondBar.style.bottom = 0f;
        }

        private static void Place(VisualElement bar, bool side, float part)
        {
            bar.style.width  = Length.Percent(side ? part * 100f : 100f);
            bar.style.height = Length.Percent(side ? 100f : part * 100f);
        }

        private static VisualElement NewBar()
        {
            VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };

            bar.style.position        = Position.Absolute;
            bar.style.backgroundColor = Color.black;

            return bar;
        }
    }
}
