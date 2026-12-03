//using System;
//using System.Data;
//using Microsoft.Data.SqlClient;
//using System.Windows.Forms;

//namespace Task_Mangement 
//{
//    public static class DbHelper
//    {

//        public static string ConnectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\TaskifyDB.mdf;Integrated Security=True;Connect Timeout=30;";
//        public static int CurrentUserID { get; set; } 
//        public static string CurrentFullName { get; set; }
//        public static string CurrentUsername { get; set; } 
//        public static string CurrentEmail { get; set; } 

        
//        public static SqlConnection GetConnection()
//        {
//            return new SqlConnection(ConnectionString);
//        }

//        public static DataTable GetDataTable(string query, params SqlParameter[] parameters)
//        {
//            DataTable dt = new DataTable();
//            try
//            {
//                using (SqlConnection conn = GetConnection())
//                using (SqlCommand cmd = new SqlCommand(query, conn))
//                {
//                    if (parameters != null)
//                        cmd.Parameters.AddRange(parameters);

//                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
//                    {
//                        adapter.Fill(dt);
//                    }
//                }
//            }
//            catch (SqlException ex)
//            {
//                MessageBox.Show("Database Error: " + ex.Message, "SQL Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
//            }
//            return dt;
//        }
//    }
//}


using System;
using System.Data;
using System.IO;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace Task_Mangement 
{
    public static class DbHelper
    {
        public static string ConnectionString
        {
            get
            {
                // يبحث عن ملف القاعدة في مجلد المشروع الرئيسي (3 خطوات للخلف من bin\Debug\net8.0-windows أو 2 من bin\Debug)
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string devDbPath2 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\TaskifyDB.mdf"));
                string devDbPath3 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\TaskifyDB.mdf"));

                string targetDb = File.Exists(devDbPath3) ? devDbPath3
                                : File.Exists(devDbPath2) ? devDbPath2
                                : Path.Combine(baseDir, "TaskifyDB.mdf");

                return $@"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename={targetDb};Integrated Security=True;Connect Timeout=30;";
            }
        }

        public static int CurrentUserID { get; set; } 
        public static string CurrentFullName { get; set; }
        public static string CurrentUsername { get; set; } 
        public static string CurrentEmail { get; set; } 

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static DataTable GetDataTable(string query, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            try
            {
                using (SqlConnection conn = GetConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "SQL Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return dt;
        }
    }
}