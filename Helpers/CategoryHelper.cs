namespace finalproject.Helpers
{
    /// <summary>
    /// Helper class to manage product categories.
    /// To add more categories, simply add them to the Categories list below.
    /// </summary>
    public static class CategoryHelper
    {
        /// <summary>
        /// List of all available product categories.
        /// Add new categories here to make them available throughout the application.
        /// </summary>
        public static readonly List<string> Categories = new List<string>
        {
            "Other",
            "Phones",
            "Computers",
            "Accessories",
            "Printers",
            "Cameras",
            "Fragrances",
            "Clothing",
            "Shoes",
            "Jewelry",
            "Sports",
            "Toys",
            "Electronics"
        };

        /// <summary>
        /// Get all categories as a sorted list
        /// </summary>
        public static List<string> GetAllCategories()
        {
            return Categories.OrderBy(c => c).ToList();
        }

        /// <summary>
        /// Check if a category exists
        /// </summary>
        public static bool CategoryExists(string category)
        {
            return Categories.Contains(category, StringComparer.OrdinalIgnoreCase);
        }
    }
}

