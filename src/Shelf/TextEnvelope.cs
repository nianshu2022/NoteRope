using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ScreenLine
{
    internal static class TextEnvelope
    {
        static readonly Dictionary<string, BitmapSource> images = new Dictionary<string, BitmapSource>();
        static readonly Int32Rect[] bounds = {
            new Int32Rect(112, 73, 1031, 1103), new Int32Rect(136, 112, 982, 1031),
            new Int32Rect(184, 195, 887, 892), new Int32Rect(127, 90, 1001, 1062),
            new Int32Rect(112, 72, 1031, 1103)
        };

        public static BitmapSource Source(LineTheme theme)
        {
            BitmapSource image;
            if (images.TryGetValue(theme.Id, out image)) return image;
            image = SkinImages.Crop("PicRope.Envelope." + theme.Id, bounds[Array.IndexOf(LineTheme.All, theme)]);
            images.Add(theme.Id, image);
            return image;
        }
    }
}
