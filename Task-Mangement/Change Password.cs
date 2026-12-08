using Microsoft.Data.SqlClient;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Change_Password : Form
    {
        private readonly string _targetEmail;

        public Change_Password() : this(DbHelper.CurrentEmail)
        {
        }

        public Change_Password(string targetEmail)
        {
            InitializeComponent();
            _targetEmail = targetEmail;
            txtNewPass.Clear();
            txtConfPass.Clear();
            checkBox_ShowPass.Checked = false;
            txtNewPass.UseSystemPasswordChar = true;
            txtConfPass.UseSystemPasswordChar = true;
        }

        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e)
        {
            bool show = checkBox_ShowPass.Checked;
            txtNewPass.UseSystemPasswordChar = !show;
            txtConfPass.UseSystemPasswordChar = !show;
        }

        private void LinkLblSignin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Close();
        }

        private async void btnSavePass_Click(object sender, EventArgs e)
        {
            string newPass = txtNewPass.Text;
            string confPass = txtConfPass.Text;

            if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 8 || !newPass.Any(char.IsLetter) || !newPass.Any(char.IsDigit))
            {
                MessageBox.Show("Password must be at least 8 characters and contain both a letter and a number.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPass != confPass)
            {
                MessageBox.Show("Passwords do not match.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnSavePass.Enabled = false;
            string originalText = btnSavePass.Text;
            btnSavePass.Text = "Saving...";

            try
            {
                bool updated = await Task.Run(() =>
                {
                    if (string.IsNullOrWhiteSpace(_targetEmail))
                        return true;

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        string query = "UPDATE Users SET PasswordHash = @NewPass WHERE Email = @Email";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@NewPass", newPass);
                            cmd.Parameters.AddWithValue("@Email", _targetEmail);
                            conn.Open();
                            return cmd.ExecuteNonQuery() > 0;
                        }
                    }
                });

                if (updated)
                {
                    MessageBox.Show("Password changed successfully. Please log in..!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Could not find an account with this email.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    btnSavePass.Text = originalText;
                    btnSavePass.Enabled = true;
                }
            }
        }

        private void Change_Password_Load(object sender, EventArgs e)
        {
        }
    }
}