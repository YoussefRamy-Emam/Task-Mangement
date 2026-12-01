using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void label6_Click(object sender, EventArgs e)
        {

        }

        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void label3_Click_1(object sender, EventArgs e)
        {

        }

        private void label10_Click(object sender, EventArgs e)
        {

        }

        private void label11_Click(object sender, EventArgs e)
        {

        }

        private void label12_Click(object sender, EventArgs e)
        {

        }

        private void label14_Click(object sender, EventArgs e)
        {

        }

        private void lblRememder_Click(object sender, EventArgs e)
        {

        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void lblCreateAcc_Click(object sender, EventArgs e)
        {
            CreateAccount createAccount = new CreateAccount();
            this.Hide();
            //الكود هيقف هنا لحد ما يسجل دخول و يجرع ل تسجيل الدخول 
            createAccount.ShowDialog();
            this.Show();
        }

        private void btnLogin_Click(object sender, EventArgs e)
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

            //database connection

            btnlogin.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "SELECT UserID, FullName, Username, Email FROM Users WHERE Email = @Email AND PasswordHash = @Password";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Password", password);

                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // حفظ بيانات اليوزر اللي دخل 
                                DbHelper.CurrentUserID = Convert.ToInt32(reader["UserID"]);
                                DbHelper.CurrentFullName = reader["FullName"].ToString();
                                DbHelper.CurrentUsername = reader["Username"].ToString();
                                DbHelper.CurrentEmail = reader["Email"].ToString();

                                MessageBox.Show("Login successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                                this.Hide();
                                MainBarForm mainForm = new MainBarForm();
                                mainForm.ShowDialog();
                                txtPassword.Clear();
                                this.Show();
                            }
                            else
                            {
                                MessageBox.Show("Invalid email or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Connection Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnlogin.Enabled = true;
                this.Cursor = Cursors.Default;
            }

        }

        private void checkBox_Remember_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void label9_Click(object sender, EventArgs e)
        {

        }

        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e)
        {
            if(checkBox_ShowPass.Checked)
            {
                txtPassword.UseSystemPasswordChar = false;
            }
            else
            {
                txtPassword.UseSystemPasswordChar = true;
            }
        }

        private void TextBoxPass_TextChanged(object sender, EventArgs e)
        {

        }

        private void textBoxEmail_TextChanged(object sender, EventArgs e)
        {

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

        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnlogin_MouseCaptureChanged(object sender, EventArgs e)
        {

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
            Forget_pass Forgetpass = new Forget_pass();


            Forgetpass.ShowDialog();
        }

        private void Login_Load(object sender, EventArgs e)
        {

        }
    }
}
