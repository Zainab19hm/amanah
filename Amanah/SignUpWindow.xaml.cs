using System.Windows;

namespace Amanah
{
    public partial class SignUpWindow : Window
    {
        public SignUpWindow()
        {
            InitializeComponent();
            txtNewUsername.Focus();
        }

        // Create Account Button
        private void CreateAccount_Click(object sender, RoutedEventArgs e)
        {
            string username = txtNewUsername.Text.Trim();
            string password = txtNewPassword.Password;
            string confirmPassword = txtConfirmPassword.Password;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageHelper.Warning("املأ كل الحقول.");
                return;
            }

            if (password != confirmPassword)
            {
                MessageHelper.Warning("كلمتا المرور غير متطابقتين.");
                txtConfirmPassword.Clear();
                txtConfirmPassword.Focus();
                return;
            }

            try
            {
                if (DatabaseHelper.AddUser(username, password))
                {
                    MessageHelper.Info("أُنشئ الحساب. يمكنك الآن تسجيل الدخول.");
                    Close();
                }
                else
                {
                    MessageHelper.Warning("اسم المستخدم مستعمل، اختر اسماً آخر.");
                    txtNewUsername.Focus();
                }
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في إنشاء الحساب: " + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
