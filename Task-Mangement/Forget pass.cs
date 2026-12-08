using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Forget_pass : Form
    {
        private string _generatedCode;
        private string _verifiedEmail;

        public Forget_pass()
        {
            InitializeComponent();
        }

        private void Forget_pass_Load(object sender, EventArgs e) { }
        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void textBox1_TextChanged(object sender, EventArgs e) { }
        private void textBox2_TextChanged(object sender, EventArgs e) { }
        private void textBox3_TextChanged(object sender, EventArgs e) { }
        private void textBox5_KeyPress(object sender, KeyPressEventArgs e) { }

        private async void button1_Click(object sender, EventArgs e)
        {
            string email = TxtEmail.Text.Trim();
            errorProviderEmail.Clear();

            if (string.IsNullOrWhiteSpace(email))
            {
                errorProviderEmail.SetError(TxtEmail, "Email address is required.");
                MessageBox.Show("Please enter your email address first.", "Alert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                TxtEmail.Focus();
                return;
            }

            if (!email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || email.Length <= 10 || email.Contains(" "))
            {
                errorProviderEmail.SetError(TxtEmail, "Please enter a valid Gmail address.");
                MessageBox.Show("Please enter a valid Gmail address.", "Email Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                TxtEmail.Focus();
                return;
            }

            button1.Enabled = false;
            string originalText = button1.Text;
            button1.Text = "Sending...";

            try
            {
                bool emailExists = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Email", email);
                            conn.Open();
                            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                        }
                    }
                });

                if (!emailExists)
                {
                    errorProviderEmail.SetError(TxtEmail, "No account found with this email.");
                    MessageBox.Show("This email is not registered in our system.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _verifiedEmail = email;
                _generatedCode = new Random().Next(100000, 999999).ToString();

                MessageBox.Show($"Verification code sent!\nYour reset code is: {_generatedCode}", "Code Sent", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CodeBox1.Focus();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    button1.Text = originalText;
                    button1.Enabled = true;
                }
            }
        }

        private void btnVerify_Click(object sender, EventArgs e)
        {
            errorProviderCode.Clear();

            string code = CodeBox1.Text + CodeBox2.Text + CodeBox3.Text +
                          CodeBox4.Text + CodeBox5.Text + CodeBox6.Text;

            if (code.Length < 6)
            {
                errorProviderCode.SetError(CodeBox6, "Please enter the full 6-digit code.");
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

            if (string.IsNullOrEmpty(_generatedCode) || string.IsNullOrEmpty(_verifiedEmail))
            {
                MessageBox.Show("Please request a reset code first.", "Missing Code", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (code != _generatedCode)
            {
                errorProviderCode.SetError(CodeBox6, "Invalid verification code.");
                MessageBox.Show("The verification code you entered is incorrect.", "Invalid Code", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (Change_Password changePass = new Change_Password(_verifiedEmail))
            {
                this.Hide();
                changePass.ShowDialog();
                this.Close();
            }
        }

        private void LinkLblSignin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Close();
        }

        private void CodeBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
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