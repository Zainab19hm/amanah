using System.Windows;

namespace Amanah
{
    // Right-to-left message boxes
    public class MessageHelper
    {
        private const MessageBoxOptions Rtl =
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

        public static void Info(string message)
        {
            MessageBox.Show(message, "أمانة", MessageBoxButton.OK,
                MessageBoxImage.Information, MessageBoxResult.OK, Rtl);
        }

        public static void Warning(string message)
        {
            MessageBox.Show(message, "أمانة", MessageBoxButton.OK,
                MessageBoxImage.Warning, MessageBoxResult.OK, Rtl);
        }

        public static void Error(string message)
        {
            MessageBox.Show(message, "أمانة", MessageBoxButton.OK,
                MessageBoxImage.Error, MessageBoxResult.OK, Rtl);
        }

        public static bool Confirm(string message)
        {
            return MessageBox.Show(message, "أمانة", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No, Rtl) == MessageBoxResult.Yes;
        }
    }
}
