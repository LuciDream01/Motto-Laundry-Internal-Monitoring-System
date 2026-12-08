using System.Text.RegularExpressions;

namespace MottoLaundry.Services
{
    public static class CustomerNameService
    {
        public static string GetValidationError(string? customerName)
        {
            string name = (customerName ?? string.Empty).Trim();

            if (name.Length == 0)
                return "Customer name is required.";

            if (name.Length > 100)
                return "Customer name cannot exceed 100 characters.";

            if (Regex.IsMatch(name, @"\p{N}"))
                return "Customer name must not contain numbers.";

            if (!Regex.IsMatch(name, @"\A[\p{L}\p{M} .’'\-]+\z") ||
                !Regex.IsMatch(name, @"\p{L}"))
                return "Customer name must contain letters and valid name punctuation only.";

            return string.Empty;
        }
    }
}