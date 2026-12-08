using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class ProfileForm : Form
    {
        private CancellationTokenSource _statsCts;

        private class ProfileStatsResult
        {
            public int ProjectsCount { get; set; }
            public int OpenTasksCount { get; set; }
            public int CompletedTasksCount { get; set; }
            public string CurrentPassword { get; set; }
        }

        public ProfileForm()
        {
            InitializeComponent();
            RefreshProfileUI();
            _ = LoadProfileStatsAsync();
        }

        // دالة لتحديث بيانات الشاشة من DbHelper في أي وقت
        private void RefreshProfileUI()
        {
            if (!string.IsNullOrEmpty(DbHelper.CurrentFullName))
            {
                avatarLabel.Text = DbHelper.CurrentFullName.Substring(0, 1).ToUpper();
            }
            profileNameLabel.Text = DbHelper.CurrentFullName;
            profileEmailLabel.Text = DbHelper.CurrentEmail;

            fullNameTextBox.Text = DbHelper.CurrentFullName;
            usernameTextBox.Text = DbHelper.CurrentUsername;
            emailTextBox.Text = DbHelper.CurrentEmail;
        }

        private async Task LoadProfileStatsAsync()
        {
            _statsCts?.Cancel();
            _statsCts?.Dispose();
            _statsCts = new CancellationTokenSource();
            CancellationToken token = _statsCts.Token;

            try
            {
                ProfileStatsResult stats = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    var result = new ProfileStatsResult();

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string batchSql = @"
                            SELECT COUNT(*) FROM ProjectMembers WHERE UserID = @UserID;
                            SELECT COUNT(*) FROM Tasks WHERE AssignedTo = @UserID AND Status <> 'Done';
                            SELECT COUNT(*) FROM Tasks WHERE AssignedTo = @UserID AND Status = 'Done';
                            SELECT PasswordHash FROM Users WHERE UserID = @UserID;";

                        using (SqlCommand cmd = new SqlCommand(batchSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read() && r[0] != DBNull.Value)
                                    result.ProjectsCount = Convert.ToInt32(r[0]);

                                if (r.NextResult() && r.Read() && r[0] != DBNull.Value)
                                    result.OpenTasksCount = Convert.ToInt32(r[0]);

                                if (r.NextResult() && r.Read() && r[0] != DBNull.Value)
                                    result.CompletedTasksCount = Convert.ToInt32(r[0]);

                                if (r.NextResult() && r.Read() && r[0] != DBNull.Value)
                                    result.CurrentPassword = r[0].ToString();
                            }
                        }
                    }

                    return result;
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                projectsStatValueLabel.Text = stats.ProjectsCount.ToString();
                openTasksStatValueLabel.Text = stats.OpenTasksCount.ToString();
                completedStatValueLabel.Text = stats.CompletedTasksCount.ToString();

                if (!string.IsNullOrEmpty(stats.CurrentPassword))
                {
                    currentPasswordTextBox.Text = stats.CurrentPassword;
                    currentPasswordTextBox.UseSystemPasswordChar = true;
                }
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading stats: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void saveChangesButton_Click(object sender, EventArgs e)
        {
            errorProviderUser_Email.Clear();
            bool isValid = true;

            string fullName = fullNameTextBox.Text.Trim();
            string username = usernameTextBox.Text.Trim();
            string email = emailTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                errorProviderUser_Email.SetError(fullNameTextBox, "Please enter your full name.");
                isValid = false;
            }
            else if (fullName.Length < 3)
            {
                errorProviderUser_Email.SetError(fullNameTextBox, "Full name must be at least 3 characters.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                errorProviderUser_Email.SetError(usernameTextBox, "Please enter a username.");
                isValid = false;
            }
            else if (username.Contains(" "))
            {
                errorProviderUser_Email.SetError(usernameTextBox, "Username cannot contain spaces.");
                isValid = false;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                errorProviderUser_Email.SetError(emailTextBox, "Please enter your email address.");
                isValid = false;
            }
            else if (!email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || email.Length <= 10 || email.Contains(" "))
            {
                errorProviderUser_Email.SetError(emailTextBox, "Please enter a valid @gmail.com address.");
                isValid = false;
            }

            if (!isValid)
            {
                MessageBox.Show("Please correct the highlighted errors and try again.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            saveChangesButton.Enabled = false;
            string originalBtnText = saveChangesButton.Text;
            saveChangesButton.Text = "Saving...";

            try
            {
                // إرجاع: 1 = تم التحديث بنجاح، -1 = الإيميل أو اليوزرنيم مستخدم بالفعل، 0 = لم يتغير شيء
                int status = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string checkQuery = "SELECT COUNT(*) FROM Users WHERE (Email = @Email OR Username = @Username) AND UserID <> @UserID";
                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@Email", email);
                            checkCmd.Parameters.AddWithValue("@Username", username);
                            checkCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                            if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                                return -1;
                        }

                        string updateQuery = @"UPDATE Users 
                                               SET FullName = @FullName, Username = @Username, Email = @Email 
                                               WHERE UserID = @UserID";

                        using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@FullName", fullName);
                            updateCmd.Parameters.AddWithValue("@Username", username);
                            updateCmd.Parameters.AddWithValue("@Email", email);
                            updateCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                            return updateCmd.ExecuteNonQuery() > 0 ? 1 : 0;
                        }
                    }
                });

                if (status == -1)
                {
                    MessageBox.Show("This email or username is already taken by another account.", "Duplicate Data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (status == 1)
                {
                    DbHelper.CurrentFullName = fullName;
                    DbHelper.CurrentUsername = username;
                    DbHelper.CurrentEmail = email;

                    RefreshProfileUI();

                    if (Application.OpenForms["MainBarForm"] is MainBarForm mainBar)
                    {
                        mainBar.RefreshUserInfo();
                    }

                    MessageBox.Show("Changes saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    saveChangesButton.Text = originalBtnText;
                    saveChangesButton.Enabled = true;
                }
            }
        }

        private async void updatePasswordButton_Click(object sender, EventArgs e)
        {
            errorProviderPass.Clear();
            bool isValidPass = true;

            string currentPass = currentPasswordTextBox.Text;
            string newPass = newPasswordTextBox.Text;
            string confirmPass = confirmPasswordTextBox.Text;

            if (string.IsNullOrWhiteSpace(currentPass))
            {
                errorProviderPass.SetError(currentPasswordTextBox, "Please enter your current password.");
                isValidPass = false;
            }

            if (string.IsNullOrWhiteSpace(newPass))
            {
                errorProviderPass.SetError(newPasswordTextBox, "Please enter a new password.");
                isValidPass = false;
            }
            else if (newPass.Length < 8 || !newPass.Any(char.IsLetter) || !newPass.Any(char.IsDigit))
            {
                errorProviderPass.SetError(newPasswordTextBox, "Use at least 8 characters, with a letter and a number.");
                isValidPass = false;
            }
            else if (currentPass == newPass)
            {
                errorProviderPass.SetError(newPasswordTextBox, "Please enter a different password from the current one.");
                isValidPass = false;
            }

            if (string.IsNullOrWhiteSpace(confirmPass))
            {
                errorProviderPass.SetError(confirmPasswordTextBox, "Please confirm your new password.");
                isValidPass = false;
            }
            else if (newPass != confirmPass)
            {
                errorProviderPass.SetError(confirmPasswordTextBox, "Passwords do not match.");
                isValidPass = false;
            }

            if (!isValidPass)
            {
                MessageBox.Show("Please correct the highlighted errors and try again.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            updatePasswordButton.Enabled = false;
            string originalBtnText = updatePasswordButton.Text;
            updatePasswordButton.Text = "Updating...";

            try
            {
                // إرجاع: 1 = تم التحديث بنجاح، -1 = الباسوورد الحالي غير صحيح، 0 = لم يتغير شيء
                int status = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string verifyQuery = "SELECT COUNT(*) FROM Users WHERE UserID = @UserID AND PasswordHash = @CurrentPass";
                        using (SqlCommand verifyCmd = new SqlCommand(verifyQuery, conn))
                        {
                            verifyCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                            verifyCmd.Parameters.AddWithValue("@CurrentPass", currentPass);

                            if (Convert.ToInt32(verifyCmd.ExecuteScalar()) == 0)
                                return -1;
                        }

                        string updatePassQuery = "UPDATE Users SET PasswordHash = @NewPass WHERE UserID = @UserID";
                        using (SqlCommand updateCmd = new SqlCommand(updatePassQuery, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@NewPass", newPass);
                            updateCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                            return updateCmd.ExecuteNonQuery() > 0 ? 1 : 0;
                        }
                    }
                });

                if (status == -1)
                {
                    errorProviderPass.SetError(currentPasswordTextBox, "Current password is incorrect.");
                    MessageBox.Show("Current password does not match our records.", "Authentication Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (status == 1)
                {
                    MessageBox.Show("Password updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    currentPasswordTextBox.Text = newPass;
                    newPasswordTextBox.Clear();
                    confirmPasswordTextBox.Clear();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    updatePasswordButton.Text = originalBtnText;
                    updatePasswordButton.Enabled = true;
                }
            }
        }

        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_ShowPass.Checked)
            {
                currentPasswordTextBox.UseSystemPasswordChar = false;
                newPasswordTextBox.UseSystemPasswordChar = false;
                confirmPasswordTextBox.UseSystemPasswordChar = false;
            }
            else
            {
                currentPasswordTextBox.UseSystemPasswordChar = true;
                newPasswordTextBox.UseSystemPasswordChar = true;
                confirmPasswordTextBox.UseSystemPasswordChar = true;
            }
        }

        private void btnSignOut_Click(object sender, EventArgs e)
        {
            _statsCts?.Cancel();
            this.DialogResult = DialogResult.Yes;
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _statsCts?.Cancel();
            _statsCts?.Dispose();
            base.OnFormClosing(e);
        }

        private void btnProfile_Click(object sender, EventArgs e) { }
        private void btnNavDashboard_Click(object sender, EventArgs e) { }
        private void ProfileBar_Paint(object sender, PaintEventArgs e) { }
        private void btnNotifications_Click(object sender, EventArgs e) { }
        private void btnWorkFlowBoard_Click(object sender, EventArgs e) { }
        private void btnProjects_Click(object sender, EventArgs e) { }
        private void accountCard_Paint(object sender, PaintEventArgs e) { }
        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e) { }
        private void avatarLabel_Click(object sender, EventArgs e) { }
        private void ProfileForm_Load(object sender, EventArgs e) { }
    }
}