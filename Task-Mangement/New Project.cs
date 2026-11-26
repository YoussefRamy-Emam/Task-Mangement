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
    public partial class New_Project : Form
    {
        public New_Project()
        {
            InitializeComponent();
        }

        private void lblnewtask_Click(object sender, EventArgs e)
        {

        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void btnSave_Click(object sender, EventArgs e)
        {

        }

        private void label17_Click(object sender, EventArgs e)
        {

        }

        private void btnCancel_Click(object sender, EventArgs e)
        {

            this.Close();
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void label25_Click(object sender, EventArgs e)
        {

        }

        private void btnCreateProject_Click(object sender, EventArgs e)
        {
            MessageBox.Show("The Project has been saved successfully.!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            this.Close();
        }

        private void txtprojectname_TextChanged(object sender, EventArgs e)
        {
             
        }

        private void txtprojectname_Enter(object sender, EventArgs e)
        {
            if (txtprojectname.Text == "CS312 Project")
            {
                txtprojectname.Text = "";
                txtprojectname.ForeColor = Color.Black;
            }
        }

        private void txtprojectname_Leave(object sender, EventArgs e)
        {
            if(txtprojectname.Text == "")
            {
                txtprojectname.Text = "CS312 Project";
                txtprojectname.ForeColor = Color.Gray;
            }
        }
    }
}
