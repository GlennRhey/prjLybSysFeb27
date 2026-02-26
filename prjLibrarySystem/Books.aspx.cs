using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Data;
using System.Data.SqlClient;
using prjLibrarySystem.Models;

namespace prjLibrarySystem
{
    public partial class Books : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadBooks();
            }
        }

        private void LoadBooks()
        {
            try
            {
                string query = "SELECT ISBN, Title, Author, Category, TotalCopies, AvailableCopies, Description, CreatedAt FROM Books";
                List<SqlParameter> parameters = new List<SqlParameter>();

                // Add search conditions - simplified
                if (!string.IsNullOrEmpty(txtSearch.Text.Trim()))
                {
                    string searchTerm = txtSearch.Text.Trim();
                    query += " WHERE (Title LIKE @Search OR Author LIKE @Search OR ISBN LIKE @Search OR Description LIKE @Search)";
                    parameters.Add(new SqlParameter("@Search", "%" + searchTerm + "%"));
                }

                // Add category filter
                if (!string.IsNullOrEmpty(ddlCategory.SelectedValue))
                {
                    if (query.Contains("WHERE"))
                        query += " AND Category = @Category";
                    else
                        query += " WHERE Category = @Category";
                    parameters.Add(new SqlParameter("@Category", ddlCategory.SelectedValue));
                }

                // Add availability filter
                if (!string.IsNullOrEmpty(ddlAvailability.SelectedValue))
                {
                    if (ddlAvailability.SelectedValue == "Available")
                    {
                        if (query.Contains("WHERE"))
                            query += " AND AvailableCopies > 0";
                        else
                            query += " WHERE AvailableCopies > 0";
                    }
                    else if (ddlAvailability.SelectedValue == "Borrowed")
                    {
                        if (query.Contains("WHERE"))
                            query += " AND AvailableCopies < TotalCopies";
                        else
                            query += " WHERE AvailableCopies < TotalCopies";
                    }
                }

                query += " ORDER BY Title";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters.ToArray());
                gvBooks.DataSource = dt;
                gvBooks.DataBind();
            }
            catch (Exception ex)
            {
                // Handle errors gracefully
                gvBooks.DataSource = null;
                gvBooks.DataBind();
                
                // Show error message
                ScriptManager.RegisterStartupScript(this, this.GetType(), "error", 
                    $"alert('Error loading books: {ex.Message}');", true);
            }
        }

        protected void btnAddBook_Click(object sender, EventArgs e)
        {
            ClearBookForm();
            lblModalTitle.Text = "Add New Book";
            hfBookId.Value = "";
            ScriptManager.RegisterStartupScript(this, this.GetType(), "showModal", "showBookModal();", true);
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            // Force search to work
            gvBooks.PageIndex = 0; // Reset to first page
            LoadBooks();
        }

        protected void ddlCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadBooks();
        }

        protected void ddlAvailability_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadBooks();
        }

        protected void gvBooks_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvBooks.PageIndex = e.NewPageIndex;
            LoadBooks();
        }

        protected void gvBooks_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string isbn = e.CommandArgument.ToString();

            switch (e.CommandName)
            {
                case "EditBook":
                    LoadBookForEdit(isbn);
                    break;
                case "DeleteBook":
                    DeleteBook(isbn);
                    break;
                case "ViewDetails":
                    ViewBookDetails(isbn);
                    break;
            }
        }

        private void LoadBookForEdit(string isbn)
        {
            try
            {
                string query = "SELECT * FROM Books WHERE ISBN = @ISBN";
                var parameters = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };

                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters);
                
                if (dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    hfBookId.Value = row["ISBN"].ToString();
                    txtISBN.Text = row["ISBN"].ToString();
                    txtISBN.Enabled = false; // Disable ISBN editing for existing books
                    txtTitle.Text = row["Title"].ToString();
                    txtAuthor.Text = row["Author"].ToString();
                    ddlBookCategory.SelectedValue = row["Category"].ToString();
                    txtTotalCopies.Text = row["TotalCopies"].ToString();
                    txtDescription.Text = row["Description"].ToString();

                    lblModalTitle.Text = "Edit Book";
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "showModal", "showBookModal();", true);
                }
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterStartupScript(this, this.GetType(), "alert", 
                    $"alert('Error loading book: {ex.Message}');", true);
            }
        }

        private void DeleteBook(string isbn)
        {
            try
            {
                // Check if book has active transactions
                string checkQuery = "SELECT COUNT(*) FROM Transactions WHERE ISBN = @ISBN AND Status = 'Borrowed'";
                var checkParams = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };
                
                DataTable checkDt = DatabaseHelper.ExecuteQuery(checkQuery, checkParams);
                int activeTransactions = Convert.ToInt32(checkDt.Rows[0][0]);
                
                if (activeTransactions > 0)
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "alert", 
                        "alert('Cannot delete book with active borrow transactions.');", true);
                    return;
                }

                string query = "DELETE FROM Books WHERE ISBN = @ISBN";
                var parameters = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };
                
                DatabaseHelper.ExecuteQuery(query, parameters);
                LoadBooks();
                
                ScriptManager.RegisterStartupScript(this, this.GetType(), "success", 
                    "alert('Book deleted successfully.');", true);
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterStartupScript(this, this.GetType(), "alert", 
                    $"alert('Error deleting book: {ex.Message}');", true);
            }
        }

        private void ViewBookDetails(string isbn)
        {
            LoadBookForEdit(isbn);
        }

        protected void btnSaveBook_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(hfBookId.Value))
                {
                    // Add new book
                    string query = @"
                        INSERT INTO Books (ISBN, Title, Author, Category, TotalCopies, AvailableCopies, Description, CreatedAt)
                        VALUES (@ISBN, @Title, @Author, @Category, @TotalCopies, @TotalCopies, @Description, GETDATE())";

                    var parameters = new SqlParameter[]
                    {
                        new SqlParameter("@ISBN", txtISBN.Text),
                        new SqlParameter("@Title", txtTitle.Text),
                        new SqlParameter("@Author", txtAuthor.Text),
                        new SqlParameter("@Category", ddlBookCategory.SelectedValue),
                        new SqlParameter("@TotalCopies", Convert.ToInt32(txtTotalCopies.Text)),
                        new SqlParameter("@Description", txtDescription.Text)
                    };

                    DatabaseHelper.ExecuteQuery(query, parameters);
                    
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "success", 
                        "alert('Book added successfully.');", true);
                }
                else
                {
                    // Update existing book
                    string query = @"
                        UPDATE Books SET 
                            Title = @Title, Author = @Author, Category = @Category, 
                            TotalCopies = @TotalCopies, Description = @Description
                        WHERE ISBN = @ISBN";

                    var parameters = new SqlParameter[]
                    {
                        new SqlParameter("@ISBN", hfBookId.Value),
                        new SqlParameter("@Title", txtTitle.Text),
                        new SqlParameter("@Author", txtAuthor.Text),
                        new SqlParameter("@Category", ddlBookCategory.SelectedValue),
                        new SqlParameter("@TotalCopies", Convert.ToInt32(txtTotalCopies.Text)),
                        new SqlParameter("@Description", txtDescription.Text)
                    };

                    DatabaseHelper.ExecuteQuery(query, parameters);
                    
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "success", 
                        "alert('Book updated successfully.');", true);
                }

                LoadBooks();
                ScriptManager.RegisterStartupScript(this, this.GetType(), "hideModal", "hideBookModal();", true);
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterStartupScript(this, this.GetType(), "alert", 
                    $"alert('Error saving book: {ex.Message}');", true);
            }
        }

        private void ClearBookForm()
        {
            txtISBN.Text = "";
            txtISBN.Enabled = true; // Re-enable ISBN for new books
            txtTitle.Text = "";
            txtAuthor.Text = "";
            ddlBookCategory.SelectedIndex = 0;
            txtTotalCopies.Text = "";
            txtDescription.Text = "";
        }
    }
}
