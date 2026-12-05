using System;

namespace Shared.Rendering
{
    public static class LightGenerator
    {
        public static byte[] CreateLightData(int width, int height)
        {
            if (width <= 0 || height <= 0)
                return Array.Empty<byte>();

            byte[] result = new byte[width * height * 4];
            float cx = width * 0.5F;
            float cy = height * 0.5F;
            float invRx = 1F / Math.Max(0.5F, cx);
            float invRy = 1F / Math.Max(0.5F, cy);

            for (int y = 0; y < height; y++)
            {
                float dy = (y + 0.5F - cy) * invRy;
                float dySq = dy * dy;
                int row = y * width * 4;

                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5F - cx) * invRx;
                    float distSq = dx * dx + dySq;
                    if (distSq >= 1F)
                        continue;

                    float t = 1F - MathF.Sqrt(distSq);
                    byte rgb = (byte)Math.Clamp((int)MathF.Round(200F * t), 0, 255);
                    byte alpha = (byte)Math.Clamp((int)MathF.Round(255F * t), 0, 255);

                    int idx = row + x * 4;
                    result[idx] = rgb;
                    result[idx + 1] = rgb;
                    result[idx + 2] = rgb;
                    result[idx + 3] = alpha;
                }
            }

            return result;
        }
    }
}
