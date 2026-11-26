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
    public partial class Change_Password : Form
    {
        public Change_Password()
        {
            InitializeComponent();
        }

        private void checkBox_ShowPass_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_ShowPass.Checked)
            {
                txtNewPass.UseSystemPasswordChar = false;
                txtConfPass.UseSystemPasswordChar = false;
            }
            else
            {
                txtNewPass.UseSystemPasswordChar = true;
                txtConfPass.UseSystemPasswordChar = true;
            }
        }

        private void LinkLblSignin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Close();
        }

        

        private void btnSavePass_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Password changed successfully. Please log in..!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);


            this.Close();
        }
    }
}
