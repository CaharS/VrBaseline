using System;

namespace VrBaseline.Experiences.Models
{
    // The size of a PNG or JPEG from its first bytes: a small file can unpack into gigabytes.
    static class PictureSize
    {
        public static bool TryRead(ArraySegment<byte> picture, out int width, out int height)
        {
            width = height = 0;
            byte[] data = picture.Array;
            int start = picture.Offset;
            int end = start + picture.Count;
            if (picture.Count >= 24 && data[start] == 0x89 && data[start + 1] == 'P' && data[start + 2] == 'N' && data[start + 3] == 'G')
            {
                width = Large(data, start + 16);
                height = Large(data, start + 20);
                return width > 0 && height > 0;
            }
            if (picture.Count < 4 || data[start] != 0xFF || data[start + 1] != 0xD8)
                return false;
            int at = start + 2;
            while (at + 9 < end)
            {
                if (data[at] != 0xFF)
                    return false;
                byte marker = data[at + 1];
                if (marker == 0xFF)
                {
                    at++;
                    continue;
                }
                // The frame header, in any of its kinds. Between them are tables with the same first digit.
                if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                {
                    height = data[at + 5] << 8 | data[at + 6];
                    width = data[at + 7] << 8 | data[at + 8];
                    return width > 0 && height > 0;
                }
                bool alone = marker == 0x01 || marker >= 0xD0 && marker <= 0xD8;
                at += alone ? 2 : 2 + (data[at + 2] << 8 | data[at + 3]);
            }
            return false;
        }

        static int Large(byte[] data, int at) => data[at] << 24 | data[at + 1] << 16 | data[at + 2] << 8 | data[at + 3];
    }
}
