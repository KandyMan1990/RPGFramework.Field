using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// What a camera shows on a screen of another shape than the picture it was framed in, a shape being width over height.
    /// The picture is all seen, by the same rule the UI's frame is, so a window stays over what it was placed by.
    /// </summary>
    internal static class PictureShape
    {
        // Pixels a picture may differ from the screen by and still fill it: a screen of 1366 by 768 is a hair wider than 16 by 9.
        private const int NEAR = 2;

        /// <summary>The orthographic size that shows at least the picture framed at <paramref name="framed" />.</summary>
        internal static float OrthographicSize(float framed, float shape, float screen)
        {
            return framed * Heightening(shape, screen);
        }

        /// <summary>The vertical field of view, in degrees, that shows at least the picture framed at <paramref name="framed" />.</summary>
        internal static float FieldOfView(float framed, float shape, float screen)
        {
            float half = math.tan(math.radians(framed) / 2f) * Heightening(shape, screen);

            return math.degrees(2f * math.atan(half));
        }

        /// <summary>The largest picture of a shape in the middle of a screen, in pixels.</summary>
        internal static RectInt Within(int width, int height, float shape)
        {
            int pictureWidth  = math.min(width,  (int)math.round(height * shape));
            int pictureHeight = math.min(height, (int)math.round(width  / shape));

            if (width - pictureWidth < NEAR && height - pictureHeight < NEAR)
            {
                return new RectInt(0, 0, width, height);
            }

            return new RectInt((width - pictureWidth) / 2, (height - pictureHeight) / 2, pictureWidth, pictureHeight);
        }

        // Unity keeps a camera's height, so a wider screen shows more by itself and only a narrower one has to be made taller.
        private static float Heightening(float shape, float screen)
        {
            return math.max(1f, shape / screen);
        }
    }
}
