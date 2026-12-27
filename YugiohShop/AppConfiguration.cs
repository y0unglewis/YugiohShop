namespace YugiohShop
{
    internal static class AppConfiguration
    {
        internal static string ConnectionString
        {
            get
            {
                var value = Environment.GetEnvironmentVariable("YUGIOHSHOP_CONNECTION_STRING");
                if (string.IsNullOrWhiteSpace(value))
                    throw new InvalidOperationException("Chưa cấu hình YUGIOHSHOP_CONNECTION_STRING. Xem README.");
                return value;
            }
        }

        internal static bool DemoQrEnabled =>
            Environment.GetEnvironmentVariable("YUGIOHSHOP_ENABLE_DEMO_QR") == "1";

        internal static string DataDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YugiohShop");
    }
}
