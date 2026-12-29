using System.Windows;

namespace Amanah
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            txtUsername.Focus();

            // First window of the app, so the tables are created here
            try
            {
                DatabaseHelper.InitializeDatabase();
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في فتح قاعدة البيانات: " + ex.Message);
            }
        }

        // Login Button
        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            if (username == "" || password == "")
            {
                MessageHelper.Warning("اكتب اسم المستخدم وكلمة المرور.");
                return;
            }

            try
            {
                if (DatabaseHelper.ValidateUser(username, password))
                {
                    MainWindow mainWindow = new MainWindow(username);
                    mainWindow.Show();

                    Close();
                }
                else
                {
                    MessageHelper.Warning("اسم المستخدم أو كلمة المرور غير صحيحة.");
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                App.LogError(ex);
                MessageHelper.Error("خطأ في تسجيل الدخول: " + ex.Message);
            }
        }

        // Create Account Button
        private void SignUp_Click(object sender, RoutedEventArgs e)
        {
            SignUpWindow signUpWindow = new SignUpWindow
            {
                Owner = this
            };

            signUpWindow.ShowDialog();
        }
    }
}
