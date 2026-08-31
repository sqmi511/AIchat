using System.ComponentModel.DataAnnotations;

namespace AIchat.ViewModels
{
    public class AddAgentViewModel
    {
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm your password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }

        public string Specialty { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        public string Gender { get; set; }

        [Required(ErrorMessage = "Age is required")]
        [Range(18, 65, ErrorMessage = "Age must be between 18 and 65")]
        public int Age { get; set; }

        // Schedule
        public string WorkingDays { get; set; }  // e.g. "Mon,Tue,Wed,Thu,Fri"

        [Range(0, 23, ErrorMessage = "Invalid hour")]
        public int StartHour { get; set; }

        [Range(0, 23, ErrorMessage = "Invalid hour")]
        public int EndHour { get; set; }
    }
}