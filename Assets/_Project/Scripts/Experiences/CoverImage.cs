using UnityEngine;

namespace VrBaseline.Experiences
{
    // Cover pictures come from other people's files, so their size is checked before any memory is taken.
    public static class CoverImage
    {
        public const int Width = 512;
        public const int Height = 288;
        const int MaxSize = 1024;

        // Null when it is not a usable JPEG. The caller destroys the texture.
        public static Texture2D Decode(byte[] jpeg)
        {
            if (!TryReadSize(jpeg, out int width, out int height) || width < 1 || height < 1 || width > MaxSize || height > MaxSize)
                return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            if (texture.LoadImage(jpeg, true))
                return texture;
            Object.Destroy(texture);
            return null;
        }

        // Walks the JPEG segments up to the frame header, which holds the size.
        internal static bool TryReadSize(byte[] jpeg, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (jpeg == null || jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != 0xD8)
                return false;
            int at = 2;
            while (at + 9 <= jpeg.Length)
            {
                if (jpeg[at] != 0xFF)
                    return false;
                byte marker = jpeg[at + 1];
                if (marker == 0xFF)
                {
                    at++;
                    continue;
                }
                int length = jpeg[at + 2] << 8 | jpeg[at + 3];
                bool frame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
                if (frame)
                {
                    height = jpeg[at + 5] << 8 | jpeg[at + 6];
                    width = jpeg[at + 7] << 8 | jpeg[at + 8];
                    return true;
                }
                if (length < 2)
                    return false;
                at += 2 + length;
            }
            return false;
        }
    }
}
