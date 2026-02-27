using System;
using System.Collections.Generic;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Data;
using System.Data.SqlClient;
using System.Web.Services;
using prjLibrarySystem.Models;

namespace prjLibrarySystem
{
    public partial class Books : System.Web.UI.Page
    {
        // Store search term in ViewState so it survives ALL postbacks reliably
        private string SearchTerm
        {
            get { return ViewState["SearchTerm"] as string ?? ""; }
            set { ViewState["SearchTerm"] = value; }
        }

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
                // Use ViewState-backed search term — guaranteed to survive postbacks
                string currentSearch = SearchTerm;
                string query = "SELECT ISBN, Title, Author, Category, TotalCopies, AvailableCopies, Description, CreatedAt FROM Books";
                List<SqlParameter> parameters = new List<SqlParameter>();

                if (!string.IsNullOrEmpty(currentSearch))
                {
                    query += " WHERE (Title LIKE @Search OR Author LIKE @Search OR ISBN LIKE @Search OR Description LIKE @Search)";
                    parameters.Add(new SqlParameter("@Search", "%" + currentSearch + "%"));
                }

                if (!string.IsNullOrEmpty(ddlCategory.SelectedValue))
                {
                    query += query.Contains("WHERE") ? " AND Category = @Category" : " WHERE Category = @Category";
                    parameters.Add(new SqlParameter("@Category", ddlCategory.SelectedValue));
                }

                if (!string.IsNullOrEmpty(ddlAvailability.SelectedValue))
                {
                    if (ddlAvailability.SelectedValue == "Available")
                        query += query.Contains("WHERE") ? " AND AvailableCopies > 0" : " WHERE AvailableCopies > 0";
                    else if (ddlAvailability.SelectedValue == "Borrowed")
                        query += query.Contains("WHERE") ? " AND AvailableCopies < TotalCopies" : " WHERE AvailableCopies < TotalCopies";
                }

                query += " ORDER BY Title";

                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters.ToArray());
                gvBooks.DataSource = dt;
                gvBooks.DataBind();

                // Keep the textbox in sync with what was actually searched
                txtSearch.Text = currentSearch;
            }
            catch (Exception ex)
            {
                gvBooks.DataSource = null;
                gvBooks.DataBind();
                ScriptManager.RegisterStartupScript(this, this.GetType(), "error",
                    $"alert('Error loading books: {ex.Message}');", true);
            }
        }

        protected void btnAddBook_Click(object sender, EventArgs e)
        {
            // Test: Change page title to verify click works
            this.Title = "Button Clicked!";

            ClearBookForm();
            lblModalTitle.Text = "Add New Book";
            hfBookId.Value = "";

            string script = "showBookModal();";
            ClientScript.RegisterStartupScript(this.GetType(), "showModal", script, true);
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            SearchTerm = txtSearch.Text.Trim();
            gvBooks.PageIndex = 0;
            LoadBooks();
        }

        protected void ddlCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            gvBooks.PageIndex = 0;
            LoadBooks();
        }

        protected void ddlAvailability_SelectedIndexChanged(object sender, EventArgs e)
        {
            gvBooks.PageIndex = 0;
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

            // Debug: Check if RowCommand is triggered
            System.Diagnostics.Debug.WriteLine($"RowCommand triggered: {e.CommandName} for ISBN: {isbn}");

            switch (e.CommandName)
            {
                case "EditBook":
                    System.Diagnostics.Debug.WriteLine("Calling LoadBookForEdit");
                    LoadBookForEdit(isbn);
                    break;
                case "DeleteBook":
                    System.Diagnostics.Debug.WriteLine("Calling DeleteBook");
                    DeleteBook(isbn);
                    break;
                case "ViewDetails":
                    System.Diagnostics.Debug.WriteLine("Calling ViewBookDetails");
                    ViewBookDetails(isbn);
                    break;
            }
        }

        private void LoadBookForEdit(string isbn)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"LoadBookForEdit called for ISBN: {isbn}");

                string query = "SELECT * FROM Books WHERE ISBN = @ISBN";
                var parameters = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };
                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters);

                if (dt.Rows.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine("Book found, loading data");

                    DataRow row = dt.Rows[0];
                    hfBookId.Value = row["ISBN"].ToString();
                    txtISBN.Text = row["ISBN"].ToString();
                    txtISBN.Enabled = false;
                    txtTitle.Text = row["Title"].ToString();
                    txtAuthor.Text = row["Author"].ToString();
                    ddlBookCategory.SelectedValue = row["Category"].ToString();
                    txtTotalCopies.Text = row["TotalCopies"].ToString();
                    txtAvailableCopies.Text = row["AvailableCopies"].ToString();
                    txtDescription.Text = row["Description"].ToString();

                    lblModalTitle.Text = "Edit Book";

                    System.Diagnostics.Debug.WriteLine("Registering startup script to show modal");
                    string scriptWithTags = "<script>showBookModal();</script>";
                    ClientScript.RegisterStartupScript(this.GetType(), "showModal", scriptWithTags);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("No book found with that ISBN");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LoadBookForEdit: {ex.Message}");
                ScriptManager.RegisterStartupScript(this, this.GetType(), "alert",
                    $"alert('Error loading book: {ex.Message}');", true);
            }
        }

        private void DeleteBook(string isbn)
        {
            try
            {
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
            try
            {
                System.Diagnostics.Debug.WriteLine($"ViewBookDetails called for ISBN: {isbn}");

                string query = "SELECT * FROM Books WHERE ISBN = @ISBN";
                var parameters = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };
                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters);

                if (dt.Rows.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine("Book found for view, preparing script");

                    DataRow row = dt.Rows[0];

                    // Clean data to avoid JavaScript issues
                    string isbnData = row["ISBN"].ToString().Replace("'", "\\'");
                    string titleData = row["Title"].ToString().Replace("'", "\\'");
                    string authorData = row["Author"].ToString().Replace("'", "\\'");
                    string categoryData = row["Category"].ToString().Replace("'", "\\'");
                    string totalData = row["TotalCopies"].ToString();
                    string availableData = row["AvailableCopies"].ToString();
                    string descriptionData = (row["Description"] ?? "").ToString().Replace("'", "\\'").Replace("\r\n", "\\n");

                    // Simple script approach
                    string script = $@"
                        document.getElementById('viewISBN').innerText = '{isbnData}';
                        document.getElementById('viewTitle').innerText = '{titleData}';
                        document.getElementById('viewAuthor').innerText = '{authorData}';
                        document.getElementById('viewCategory').innerText = '{categoryData}';
                        document.getElementById('viewTotalCopies').innerText = '{totalData}';
                        document.getElementById('viewAvailableCopies').innerText = '{availableData}';
                        document.getElementById('viewDescription').innerText = '{descriptionData}';
                        showViewBookModal();";

                    System.Diagnostics.Debug.WriteLine("Registering view modal script");
                    string scriptWithTags = "<script>" + script + "</script>";
                    ClientScript.RegisterStartupScript(this.GetType(), "showViewModal", scriptWithTags);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("No book found for view with that ISBN");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ViewBookDetails: {ex.Message}");
                ScriptManager.RegisterStartupScript(this, this.GetType(), "alert",
                    $"alert('Error loading book details: {ex.Message}');", true);
            }
        }

        protected void btnSaveBook_Click(object sender, EventArgs e)
        {
            try
            {
                // Debug: Check if save button is clicked
                System.Diagnostics.Debug.WriteLine("Save button clicked! hfBookId: " + hfBookId.Value);

                // Basic validation
                if (string.IsNullOrEmpty(txtISBN.Text) || string.IsNullOrEmpty(txtTitle.Text) ||
                    string.IsNullOrEmpty(txtAuthor.Text) || string.IsNullOrEmpty(ddlBookCategory.SelectedValue) ||
                    string.IsNullOrEmpty(txtTotalCopies.Text) || string.IsNullOrEmpty(txtAvailableCopies.Text))
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "validation",
                        "alert('Please fill in all required fields.');", true);
                    return;
                }

                if (string.IsNullOrEmpty(hfBookId.Value))
                {
                    // Debug: Adding new book
                    System.Diagnostics.Debug.WriteLine("Adding new book with ISBN: " + txtISBN.Text);

                    string query = @"
                        INSERT INTO Books (ISBN, Title, Author, Category, TotalCopies, AvailableCopies, Description, CreatedAt)
                        VALUES (@ISBN, @Title, @Author, @Category, @TotalCopies, @AvailableCopies, @Description, GETDATE())";

                    var parameters = new SqlParameter[]
                    {
                        new SqlParameter("@ISBN", txtISBN.Text),
                        new SqlParameter("@Title", txtTitle.Text),
                        new SqlParameter("@Author", txtAuthor.Text),
                        new SqlParameter("@Category", ddlBookCategory.SelectedValue),
                        new SqlParameter("@TotalCopies", Convert.ToInt32(txtTotalCopies.Text)),
                        new SqlParameter("@AvailableCopies", Convert.ToInt32(txtAvailableCopies.Text)),
                        new SqlParameter("@Description", txtDescription.Text)
                    };

                    DatabaseHelper.ExecuteQuery(query, parameters);
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "success",
                        "alert('Book added successfully.');", true);
                }
                else
                {
                    string query = @"
                        UPDATE Books SET 
                            Title = @Title, Author = @Author, Category = @Category, 
                            TotalCopies = @TotalCopies, AvailableCopies = @AvailableCopies, Description = @Description
                        WHERE ISBN = @ISBN";

                    var parameters = new SqlParameter[]
                    {
                        new SqlParameter("@ISBN", hfBookId.Value),
                        new SqlParameter("@Title", txtTitle.Text),
                        new SqlParameter("@Author", txtAuthor.Text),
                        new SqlParameter("@Category", ddlBookCategory.SelectedValue),
                        new SqlParameter("@TotalCopies", Convert.ToInt32(txtTotalCopies.Text)),
                        new SqlParameter("@AvailableCopies", Convert.ToInt32(txtAvailableCopies.Text)),
                        new SqlParameter("@Description", txtDescription.Text)
                    };

                    DatabaseHelper.ExecuteQuery(query, parameters);
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "success",
                        "alert('Book updated successfully.');", true);
                }

                // Clear search when saving so full list shows
                SearchTerm = "";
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
            txtISBN.Enabled = true;
            txtTitle.Text = "";
            txtAuthor.Text = "";
            ddlBookCategory.SelectedIndex = 0;
            txtTotalCopies.Text = "";
            txtAvailableCopies.Text = "";
            txtDescription.Text = "";
        }

        [WebMethod]
        public static BookData GetBookData(string isbn)
        {
            try
            {
                string query = "SELECT * FROM Books WHERE ISBN = @ISBN";
                var parameters = new SqlParameter[] { new SqlParameter("@ISBN", isbn) };
                DataTable dt = DatabaseHelper.ExecuteQuery(query, parameters);

                if (dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    return new BookData
                    {
                        ISBN = row["ISBN"].ToString(),
                        Title = row["Title"].ToString(),
                        Author = row["Author"].ToString(),
                        Category = row["Category"].ToString(),
                        TotalCopies = Convert.ToInt32(row["TotalCopies"]),
                        AvailableCopies = Convert.ToInt32(row["AvailableCopies"]),
                        Description = row["Description"]?.ToString() ?? ""
                    };
                }
                return null;
            }
            catch (Exception ex)
            {
                // Log error if needed
                return null;
            }
        }
    }

    public class BookData
    {
        public string ISBN { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Category { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public string Description { get; set; }
    }
}
