using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class CreateAccount : Form
    {
        public CreateAccount()
        {
            InitializeComponent();
            _ = DbHelper.PreloadUsersCacheAsync();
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

        private async void btnCreateAccount_Click(object sender, EventArgs e)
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
            string cleanUsername = fullName.Replace(" ", "_");

            try
            {
                // 1. التحقق الفوري من تكرار الاسم أو البريد من الذاكرة المسبقة بدون انتظار SQL
                var (usernameExists, emailExists) = await DbHelper.CheckDuplicateUserAsync(cleanUsername, email);
                if (usernameExists || emailExists)
                {
                    if (usernameExists)
                        ErrorCreateAcc.SetError(txtUserName, "This username is already taken.");
                    if (emailExists)
                        ErrorCreateAcc.SetError(txtemail, "This email is already registered.");

                    MessageBox.Show("This email or username is already registered. Please use another one or log in.", "Duplicate Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. إدخال الحساب الجديد وإرجاع UserID لتحديث الذاكرة فوراً
                int newUserId = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string insertQuery = @"INSERT INTO Users (FullName, Username, Email, PasswordHash, IsOnline) 
                                               OUTPUT INSERTED.UserID
                                               VALUES (@FullName, @Username, @Email, @PasswordHash, 0)";
                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@FullName", fullName);
                            insertCmd.Parameters.AddWithValue("@Username", cleanUsername);
                            insertCmd.Parameters.AddWithValue("@Email", email);
                            insertCmd.Parameters.AddWithValue("@PasswordHash", password);

                            object res = insertCmd.ExecuteScalar();
                            return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
                        }
                    }
                });

                if (newUserId > 0)
                {
                    // إضافة المستخدم الجديد إلى الكاش فوراً حتى يكون تسجيل الدخول بعدها لحظياً
                    DbHelper.AddOrUpdateCachedUser(new CachedUserRecord
                    {
                        UserID = newUserId,
                        FullName = fullName,
                        Username = cleanUsername,
                        Email = email,
                        Password = password
                    });

                    MessageBox.Show("Account created successfully; please log in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            catch (SqlException ex)
            {
                // معالجة احتمال وجود قيد Unique في قاعدة البيانات إن حدث تعارض متزامن
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    _ = DbHelper.PreloadUsersCacheAsync(forceRefresh: true);
                    ErrorCreateAcc.SetError(txtemail, "Email or username already exists.");
                    MessageBox.Show("This email or username is already registered. Please use another one or log in.", "Duplicate Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("Database error while creating account: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnCreateAccount.Enabled = true;
                }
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