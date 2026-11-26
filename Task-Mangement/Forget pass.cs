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
    public partial class Forget_pass : Form
    {
        public Forget_pass()
        {
            InitializeComponent();
        }

        private void Forget_pass_Load(object sender, EventArgs e)
        {

        }

        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnVerify_Click(object sender, EventArgs e)
        {
            errorProviderCode.Clear();

            string code = CodeBox1.Text + CodeBox2.Text + CodeBox3.Text +
                          CodeBox4.Text + CodeBox5.Text + CodeBox6.Text;

            if (code.Length < 6)
            {
                errorProviderCode.SetError(CodeBox6, "من فضلك أدخل الـ 6 أرقام كاملة.");

                
                TextBox[] boxes = { CodeBox1, CodeBox2, CodeBox3, CodeBox4, CodeBox5, CodeBox6 };
                foreach (TextBox box in boxes)
                {
                    if (string.IsNullOrEmpty(box.Text))
                    {
                        box.Focus();
                        break;
                    }
                }
                return;
            }

            Change_Password changePass = new Change_Password();
            changePass.ShowDialog();
            this.Hide();

        }

        private void LinkLblSignin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Close();
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void textBox3_TextChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string email = TxtEmail.Text.Trim();
            errorProviderEmail.Clear();

            if (string.IsNullOrWhiteSpace(email))
            {
                errorProviderEmail.SetError(TxtEmail, "Email address is required.");
                MessageBox.Show("Please enter your email address first.", "alert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                TxtEmail.Focus();
                return;
            }

            if (!email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || email.Length <= 10)
            {
                errorProviderEmail.SetError(TxtEmail, "Please enter a valid Gmail address.");
                MessageBox.Show("Please enter a valid Gmail address.", "Email Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                TxtEmail.Focus();
                return;
            }

            MessageBox.Show("The verification code has been sent successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);



            
        }

        private void textBox5_KeyPress(object sender, KeyPressEventArgs e)
        {

        }

        private void CodeBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if(!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; 
            }
        }

        private void CodeBox_TextChanged(object sender, EventArgs e)
        {
            TextBox currentBox = sender as TextBox;
            if (currentBox != null && currentBox.Text.Length == 1)
            {
                
                errorProviderCode.SetError(CodeBox6, "");


                TextBox[] boxes = { CodeBox1, CodeBox2, CodeBox3, CodeBox4, CodeBox5, CodeBox6 };

                int currentIndex = Array.IndexOf(boxes, currentBox);

                if (currentIndex >= 0 && currentIndex < boxes.Length - 1)
                {
                    boxes[currentIndex + 1].Focus();
                }
            }
        }
    }
}
