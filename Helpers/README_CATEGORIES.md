# How to Add More Categories

## Quick Guide

To add more product categories to your application, simply edit the `CategoryHelper.cs` file.

### Steps:

1. Open the file: `finalproject/Helpers/CategoryHelper.cs`

2. Find the `Categories` list (around line 15)

3. Add your new category to the list. For example:
   ```csharp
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
       "Electronics",
       "Books",        // <-- Add your new category here
       "Home & Garden" // <-- Or here
   };
   ```

4. Save the file

5. The new category will automatically appear in:
   - Product Create page
   - Product Edit page
   - All category dropdowns throughout the application

### Notes:

- Categories are automatically sorted alphabetically
- Categories are case-sensitive, so use consistent capitalization
- No need to restart the application - changes take effect immediately
- Categories are shared across all views that use the `ViewBag.Categories`

### Example:

If you want to add "Gaming" and "Furniture" categories:

```csharp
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
    "Electronics",
    "Gaming",     // New category
    "Furniture"   // New category
};
```

That's it! Your new categories will be available immediately.

