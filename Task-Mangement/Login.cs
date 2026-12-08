using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            // بدء تحميل جدول Users وتسخين اتصال SQL Server في الخلفية فوراً
            _ = DbHelper.PreloadUsersCacheAsync();
        }

        private void lblCreateAcc_Click(object sender, EventArgs e)
        {
            CreateAccount createAccount = new CreateAccount();
            this.Hide();
            createAccount.ShowDialog();
            // تحديث الكاش في الخلفية في حال تم إنشاء حساب جديد
            _ = DbHelper.PreloadUsersCacheAsync(forceRefresh: true);
            this.Show();
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            errorLogin.Clear();
            bool isValid = true;

            string email = textBoxEmail.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(email) || email == "Name@Gmail.com")
            {
                errorLogin.SetError(textBoxEmail, "Please enter an email address.");
                isValid = false;
            }
            else if (!email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || email.Length <= 10 || email.Contains(" "))
            {
                errorLogin.SetError(textBoxEmail, "Please enter a valid @gmail.com address.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(password) || password == "P@$$w0rd")
            {
                errorLogin.SetError(txtPassword, "Please enter your password.");
                isValid = false;
            }
            else if (password.Length < 6)
            {
                errorLogin.SetError(txtPassword, "Password must be at least 6 characters long.");
                isValid = false;
            }

            if (!isValid)
            {
                MessageBox.Show("Please enter correct Email and Password.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnlogin.Enabled = false;

            try
            {
                // البحث الفوري من جدول Users المحمّل مسبقاً في الذاكرة
                CachedUserRecord user = await DbHelper.FindUserForLoginAsync(email);

                if (user != null && string.Equals(user.Password, password, StringComparison.Ordinal))
                {
                    DbHelper.CurrentUserID = user.UserID;
                    DbHelper.CurrentFullName = user.FullName;
                    DbHelper.CurrentUsername = user.Username;
                    DbHelper.CurrentEmail = user.Email;

                    MessageBox.Show("Login successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    this.Hide();
                    using (MainBarForm mainForm = new MainBarForm())
                    {
                        mainForm.ShowDialog();
                    }
                    txtPassword.Clear();
                    this.Show();
                }
                else
                {
                    MessageBox.Show("Invalid email or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Connection Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnlogin.Enabled = true;
                }
            }
        }

        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !checkBox_ShowPass.Checked;
        }

        private void textBoxEmail_Enter(object sender, EventArgs e)
        {
            if (textBoxEmail.Text == "Name@Gmail.com")
            {
                textBoxEmail.Text = "";
                textBoxEmail.ForeColor = Color.Black;
            }
        }

        private void textBoxEmail_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxEmail.Text))
            {
                textBoxEmail.Text = "Name@Gmail.com";
                textBoxEmail.ForeColor = Color.Gray;
            }
        }

        private void txtPassword_Enter(object sender, EventArgs e)
        {
            if (txtPassword.Text == "P@$$w0rd")
            {
                txtPassword.Text = "";
                txtPassword.ForeColor = Color.Black;
            }
        }

        private void txtPassword_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                txtPassword.Text = "P@$$w0rd";
                txtPassword.ForeColor = Color.Gray;
            }
        }

        private void lblForgotPass_Click(object sender, EventArgs e)
        {
            using (Forget_pass forgetPass = new Forget_pass())
            {
                forgetPass.ShowDialog();
            }
            // تحديث الكاش في حال تم تغيير كلمة المرور
            _ = DbHelper.PreloadUsersCacheAsync(forceRefresh: true);
        }

        private void label2_Click(object sender, EventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click_1(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void lblRememder_Click(object sender, EventArgs e) { }
        private void checkBox1_CheckedChanged(object sender, EventArgs e) { }
        private void textBox2_TextChanged(object sender, EventArgs e) { }
        private void checkBox_Remember_CheckedChanged(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void TextBoxPass_TextChanged(object sender, EventArgs e) { }
        private void textBoxEmail_TextChanged(object sender, EventArgs e) { }
        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void btnlogin_MouseCaptureChanged(object sender, EventArgs e) { }
        private void Login_Load(object sender, EventArgs e) { }
    }
}