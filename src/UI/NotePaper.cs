using System.Windows.Media;

namespace ScreenLine
{
    internal static class NotePaper
    {
        static readonly string[] colors = { "#FFF1AE", "#FAD5DD", "#D7F0D7", "#D9EAFE", "#E6DDF7" };
        public static string[] Colors { get { return colors; } }
        public static Brush Background(int index) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[(index % colors.Length + colors.Length) % colors.Length])); }
        public static Brush Wash(int index) { var c = (Color)ColorConverter.ConvertFromString(colors[(index % colors.Length + colors.Length) % colors.Length]); return new SolidColorBrush(Color.FromRgb((byte)(c.R * .12 + 255 * .88), (byte)(c.G * .12 + 255 * .88), (byte)(c.B * .12 + 255 * .88))); }
        public static Brush Ink { get { return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#463F37")); } }
    }
}
