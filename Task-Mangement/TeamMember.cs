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
    public partial class TeamMember : Form
    {
        public TeamMember()
        {
            InitializeComponent();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            MessageBox.Show("The Team Member has been saved successfully.!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        private List<string> existingMembers = new List<string>
        {
            "yousef@gmail.com",
            "ahmed@gmail.com",
            "sara@gmail.com",
            "omar@gmail.com"
        };

        private void btnSendInvite_Click(object sender, EventArgs e)
        {
            errorProviderInvite.Clear();
            string inviteEmail = txtInviteEmail.Text.Trim();

            
            if (string.IsNullOrWhiteSpace(inviteEmail) ||
                !inviteEmail.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) ||
                inviteEmail.Length <= 10 ||
                inviteEmail.Contains(" "))
            {
                errorProviderInvite.SetError(txtInviteEmail, "Please enter a valid @gmail.com address.");
                txtInviteEmail.Focus();
                return;
            }

            
            if (existingMembers.Any(email => email.Equals(inviteEmail, StringComparison.OrdinalIgnoreCase)))
            {
                errorProviderInvite.SetError(txtInviteEmail, "This email is already invited.");
                txtInviteEmail.Focus();
                return;
            }

            
            existingMembers.Add(inviteEmail);

            MessageBox.Show($"Invitation sent to {inviteEmail}!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            txtInviteEmail.Clear();
        }

    }
}
