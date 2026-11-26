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
    public partial class ProfileForm : Form
    {
        public ProfileForm()
        {
            InitializeComponent();
        }

        private void ProfileForm_Load(object sender, EventArgs e)
        {

        }

        private void btnProfile_Click(object sender, EventArgs e)
        {

        }

        private void btnNavDashboard_Click(object sender, EventArgs e)
        {
            
            
            
        }

        private void ProfileBar_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnNotifications_Click(object sender, EventArgs e)
        {
            

        }

        private void btnWorkFlowBoard_Click(object sender, EventArgs e)
        {
           
        }

        private void btnProjects_Click(object sender, EventArgs e)
        {
        }

        private void btnSignOut_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Yes;


            this.Close();
        }

        private void saveChangesButton_Click(object sender, EventArgs e)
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

            MessageBox.Show("Changes saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

        }

        private void updatePasswordButton_Click(object sender, EventArgs e)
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

            //--------------------------------------------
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

            // ---------------------------------------------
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

            // ---------------------------------------------
            if (!isValidPass)
            {
                MessageBox.Show("Please correct the highlighted errors and try again.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                MessageBox.Show("Changes saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                currentPasswordTextBox.Clear();
                newPasswordTextBox.Clear();
                confirmPasswordTextBox.Clear();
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

        private void accountCard_Paint(object sender, PaintEventArgs e)
        {

        }

        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
        {

        }
    }
}
