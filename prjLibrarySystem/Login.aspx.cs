using System;
using System.Web.UI;
using prjLibrarySystem.Models;
using System.Security.Cryptography;
using System.Text;

namespace prjLibrarySystem
{
    public partial class Login : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Check if user is already logged in
            if (Session["UserRole"] != null && Session["Username"] != null)
            {
                // Redirect to appropriate page based on role
                string role = Session["UserRole"].ToString();
                if (role == "Admin")
                {
                    Response.Redirect("WebForm1.aspx");
                }
                else
                {
                    Response.Redirect("StudentDashboard.aspx");
                }
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();
            string role = hfSelectedRole.Value;

            // Validate input
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter both username and password");
                return;
            }

            try
            {
                // Authenticate against database with password hashing
                User user = DatabaseHelper.AuthenticateUser(username, password);
                
                if (user != null && user.Role == role)
                {
                    // Set session variables
                    Session["UserID"] = user.UserID;
                    Session["Username"] = user.Username;
                    Session["UserRole"] = user.Role;
                    Session["FullName"] = user.FullName;
                    Session["Email"] = user.Email;
                    Session["LoginTime"] = DateTime.Now;

                    // Redirect based on role
                    if (user.Role == "Admin")
                    {
                        Response.Redirect("WebForm1.aspx");
                    }
                    else
                    {
                        Response.Redirect("StudentDashboard.aspx");
                    }
                }
                else if (user != null && user.Role != role)
                {
                    ShowError($"User {username} exists but with different role. Selected: {role}, Actual: {user.Role}");
                }
                else
                {
                    ShowError("Invalid username or password");
                }
            }
            catch (Exception ex)
            {
                ShowError("Login failed: " + ex.Message);
            }
        }


        private void ShowError(string message)
        {
            lblError.Text = message;
            divError.Visible = true;
        }
    }
}
