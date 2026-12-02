using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class CreateAccount : Form
    {
        public CreateAccount()
        {
            InitializeComponent();
        }

        private void lblLogin_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void checkBox_ShowPass_CheckedChanged_1(object sender, EventArgs e)
        {
            if (checkBox_ShowPass.Checked)
            {
                txtPassword.UseSystemPasswordChar = false;
                txtConfirmPassword.UseSystemPasswordChar = false;
            }
            else
            {
                txtPassword.UseSystemPasswordChar = true;
                txtConfirmPassword.UseSystemPasswordChar = true;
            }
        }

        private void btnCreateAccount_Click(object sender, EventArgs e)
        {
            ErrorCreateAcc.Clear();
            bool isValid = true;

            string fullName = txtUserName.Text.Trim();
            string email = txtemail.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            if (string.IsNullOrWhiteSpace(fullName) || fullName == "Your name")
            {
                ErrorCreateAcc.SetError(txtUserName, "Please enter a username.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(email) || email == "Name@Gmail.com")
            {
                ErrorCreateAcc.SetError(txtemail, "Please enter an email address.");
                isValid = false;
            }
            else if (!email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || email.Length <= 10 || email.Contains(" "))
            {
                ErrorCreateAcc.SetError(txtemail, "Please enter a valid @gmail.com address.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(password) || password == "P@$$w0rd")
            {
                ErrorCreateAcc.SetError(txtPassword, "Please enter a password.");
                isValid = false;
            }
            else if (password.Length < 8)
            {
                ErrorCreateAcc.SetError(txtPassword, "Password must be at least 8 characters long.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(confirmPassword) || confirmPassword == "P@$$w0rd")
            {
                ErrorCreateAcc.SetError(txtConfirmPassword, "Please confirm your password.");
                isValid = false;
            }
            else if (password != confirmPassword)
            {
                ErrorCreateAcc.SetError(txtConfirmPassword, "Passwords do not match.");
                isValid = false;
            }

            if (!isValid)
            {
                MessageBox.Show("Please correct the errors and try again.\nAll fields must be filled in, and the password must be at least 8 characters long.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnCreateAccount.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            // تكوين Username بدون مسافات لحفظه في عمود Username
            string cleanUsername = fullName.Replace(" ", "_");

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    // 1. التأكد إن الإيميل أو اسم المستخدم غير مسجل مسبقاً
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Email = @Email OR Username = @Username";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", email);
                        checkCmd.Parameters.AddWithValue("@Username", cleanUsername);

                        int exists = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (exists > 0)
                        {
                            ErrorCreateAcc.SetError(txtemail, "Email or username already exists.");
                            MessageBox.Show("This email or username is already registered. Please use another one or log in.", "Duplicate Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 2. إدخال المستخدم الجديد في جدول Users
                    string insertQuery = @"INSERT INTO Users (FullName, Username, Email, PasswordHash, IsOnline) 
                                           VALUES (@FullName, @Username, @Email, @PasswordHash, 0)";
                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@FullName", fullName);
                        insertCmd.Parameters.AddWithValue("@Username", cleanUsername);
                        insertCmd.Parameters.AddWithValue("@Email", email);
                        insertCmd.Parameters.AddWithValue("@PasswordHash", password);

                        int rowsAffected = insertCmd.ExecuteNonQuery();
                        if (rowsAffected > 0)
                        {
                            MessageBox.Show("Account created successfully; please log in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.Close();
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while creating account: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnCreateAccount.Enabled = true;
                this.Cursor = Cursors.Default;
            }
        }

        private void txtUserName_Enter(object sender, EventArgs e)
        {
            if (txtUserName.Text == "Your name")
            {
                txtUserName.Text = "";
                txtUserName.ForeColor = Color.Black;
            }
        }

        private void txtUserName_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUserName.Text))
            {
                txtUserName.Text = "Your name";
                txtUserName.ForeColor = Color.Gray;
            }
        }

        private void txtemail_Enter(object sender, EventArgs e)
        {
            if (txtemail.Text == "Name@Gmail.com")
            {
                txtemail.Text = "";
                txtemail.ForeColor = Color.Black;
            }
        }

        private void txtemail_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtemail.Text))
            {
                txtemail.Text = "Name@Gmail.com";
                txtemail.ForeColor = Color.Gray;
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

        private void txtConfirmPassword_Enter(object sender, EventArgs e)
        {
            if (txtConfirmPassword.Text == "P@$$w0rd")
            {
                txtConfirmPassword.Text = "";
                txtConfirmPassword.ForeColor = Color.Black;
            }
        }

        private void txtConfirmPassword_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtConfirmPassword.Text))
            {
                txtConfirmPassword.Text = "P@$$w0rd";
                txtConfirmPassword.ForeColor = Color.Gray;
            }
        }

        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e) { }
        private void textBoxPass_TextChanged(object sender, EventArgs e) { }
        private void textBoxConfPass_TextChanged(object sender, EventArgs e) { }
        private void CreateAccount_Load(object sender, EventArgs e) { }
        private void txtUserName_TextChanged(object sender, EventArgs e) { }
        private void txtemail_TextChanged(object sender, EventArgs e) { }
    }
}