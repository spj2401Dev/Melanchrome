namespace Melanchrome.Helpers
{
    public static class IconHelper
    {
        // VERRY VERRRY WORK IN PROGRESS
        public static Icon CreateApplicationIcon()
        {
            using var bitmap = new Bitmap(16, 16);
            using var graphics = Graphics.FromImage(bitmap);

            graphics.Clear(Color.FromArgb(52, 152, 219));

            using var pen = new Pen(Color.White, 2);
            graphics.DrawRectangle(pen, 3, 3, 10, 10);

            IntPtr hIcon = bitmap.GetHicon();
            Icon icon = Icon.FromHandle(hIcon);

            return icon;
        }
    }
}
