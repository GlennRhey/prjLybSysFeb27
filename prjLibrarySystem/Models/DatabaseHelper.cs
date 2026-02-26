using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace prjLibrarySystem.Models
{
    public class DatabaseHelper
    {
        private static string connectionString = "Server=MSI\\SQLEXPRESS;Database=dbLibrarySystem;Integrated Security=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }

        public static bool TestConnection()
        {
            try
            {
                using (SqlConnection conn = GetConnection())
                {
                    conn.Open();
                    return conn.State == ConnectionState.Open;
                }
            }
            catch
            {
                return false;
            }
        }

        public static User AuthenticateUser(string username, string password)
        {
            User user = null;
            try
            {
                using (SqlConnection conn = GetConnection())
                {
                    conn.Open();
                    string query = "SELECT UserID, Username, PasswordHash, Role, FullName, Email, RegDate FROM Users WHERE Username = @Username";
                    
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedHash = reader["PasswordHash"].ToString();
                                string role = reader["Role"].ToString();
                                
                                // Simple password verification for now
                                if (password == storedHash)
                                {
                                    user = new User
                                    {
                                        UserID = Convert.ToInt32(reader["UserID"]),
                                        Username = reader["Username"].ToString(),
                                        PasswordHash = storedHash,
                                        Role = role,
                                        FullName = reader["FullName"].ToString(),
                                        Email = reader["Email"].ToString(),
                                        CreatedAt = Convert.ToDateTime(reader["RegDate"])
                                    };
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Authentication failed: " + ex.Message);
            }
            return user;
        }

        public static DataTable ExecuteQuery(string query, SqlParameter[] parameters = null)
        {
            DataTable dt = new DataTable();
            try
            {
                using (SqlConnection conn = GetConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (parameters != null)
                        {
                            cmd.Parameters.AddRange(parameters);
                        }
                        
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Query execution failed: " + ex.Message);
            }
            return dt;
        }
    }
}
