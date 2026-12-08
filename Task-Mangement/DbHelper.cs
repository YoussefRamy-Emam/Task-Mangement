using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace Task_Mangement
{
    public class CachedUserRecord
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public static class DbHelper
    {
        // حساب مسار قاعدة البيانات مرة واحدة فقط طوال تشغيل التطبيق لتسريع الاتصالات
        private static readonly Lazy<string> _cachedConnectionString = new Lazy<string>(() =>
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string devDbPath2 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\TaskifyDB.mdf"));
            string devDbPath3 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\TaskifyDB.mdf"));

            string targetDb = File.Exists(devDbPath3) ? devDbPath3
                            : File.Exists(devDbPath2) ? devDbPath2
                            : Path.Combine(baseDir, "TaskifyDB.mdf");

            return $@"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename={targetDb};Integrated Security=True;Connect Timeout=30;";
        });

        public static string ConnectionString => _cachedConnectionString.Value;

        public static int CurrentUserID { get; set; }
        public static string CurrentFullName { get; set; }
        public static string CurrentUsername { get; set; }
        public static string CurrentEmail { get; set; }

        // ذاكرة مؤقتة لجدول Users لمنع أي تأخير أثناء Login أو Create Account
        private static readonly object _usersLock = new object();
        private static List<CachedUserRecord> _cachedUsers = new List<CachedUserRecord>();
        private static Task _usersPreloadTask;
        private static bool _isUsersLoaded = false;

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        /// <summary>
        /// يبدأ تحميل جدول Users وتسخين الاتصال بـ LocalDB في الخلفية فور فتح التطبيق أو شاشة Login
        /// </summary>
        public static Task PreloadUsersCacheAsync(bool forceRefresh = false)
        {
            lock (_usersLock)
            {
                if (!forceRefresh && _usersPreloadTask != null && !_usersPreloadTask.IsFaulted)
                    return _usersPreloadTask;

                _usersPreloadTask = Task.Run(() =>
                {
                    var loadedUsers = new List<CachedUserRecord>();
                    using (SqlConnection conn = GetConnection())
                    {
                        conn.Open();
                        // قراءة جميع الأعمدة للتوافق سواء كان عمود كلمة المرور اسمه Password أو PasswordHash
                        using (SqlCommand cmd = new SqlCommand("SELECT * FROM Users WITH (NOLOCK)", conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < r.FieldCount; i++)
                                cols.Add(r.GetName(i));

                            string passCol = cols.Contains("PasswordHash") ? "PasswordHash"
                                           : cols.Contains("Password") ? "Password"
                                           : null;

                            while (r.Read())
                            {
                                loadedUsers.Add(new CachedUserRecord
                                {
                                    UserID = Convert.ToInt32(r["UserID"]),
                                    FullName = cols.Contains("FullName") && r["FullName"] != DBNull.Value ? r["FullName"].ToString() : "",
                                    Username = cols.Contains("Username") && r["Username"] != DBNull.Value ? r["Username"].ToString() : "",
                                    Email = cols.Contains("Email") && r["Email"] != DBNull.Value ? r["Email"].ToString() : "",
                                    Password = passCol != null && r[passCol] != DBNull.Value ? r[passCol].ToString() : ""
                                });
                            }
                        }
                    }

                    lock (_usersLock)
                    {
                        _cachedUsers = loadedUsers;
                        _isUsersLoaded = true;
                    }
                });

                return _usersPreloadTask;
            }
        }

        /// <summary>
        /// البحث الفوري عن المستخدم بالبريد الإلكتروني أو اسم المستخدم لتسجيل الدخول بدون انتظار SQL
        /// </summary>
        public static async Task<CachedUserRecord> FindUserForLoginAsync(string usernameOrEmail)
        {
            if (!_isUsersLoaded)
            {
                await PreloadUsersCacheAsync();
            }

            string input = usernameOrEmail?.Trim() ?? "";
            lock (_usersLock)
            {
                return _cachedUsers.FirstOrDefault(u =>
                    string.Equals(u.Username, input, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(u.Email, input, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>
        /// التحقق الفوري من وجود اسم المستخدم أو البريد الإلكتروني قبل إنشاء حساب جديد
        /// </summary>
        public static async Task<(bool UsernameExists, bool EmailExists)> CheckDuplicateUserAsync(string username, string email)
        {
            if (!_isUsersLoaded)
            {
                await PreloadUsersCacheAsync();
            }

            string uTrim = username?.Trim() ?? "";
            string eTrim = email?.Trim() ?? "";

            lock (_usersLock)
            {
                bool userExists = _cachedUsers.Any(u => string.Equals(u.Username, uTrim, StringComparison.OrdinalIgnoreCase));
                bool emailExists = _cachedUsers.Any(u => string.Equals(u.Email, eTrim, StringComparison.OrdinalIgnoreCase));
                return (userExists, emailExists);
            }
        }

        /// <summary>
        /// تحديث الذاكرة فوراً بعد إنشاء حساب جديد أو تعديل بيانات الملف الشخصي
        /// </summary>
        public static void AddOrUpdateCachedUser(CachedUserRecord user)
        {
            if (user == null) return;
            lock (_usersLock)
            {
                int idx = _cachedUsers.FindIndex(u => u.UserID == user.UserID);
                if (idx >= 0)
                    _cachedUsers[idx] = user;
                else
                    _cachedUsers.Add(user);
            }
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