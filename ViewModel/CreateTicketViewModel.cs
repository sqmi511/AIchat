using System.ComponentModel.DataAnnotations;
using System.Web;

namespace AIchat.ViewModels
{
    public class CreateTicketViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Please select a category")]
        public string Category { get; set; }

        public HttpPostedFileBase AttachedFile { get; set; }
    }
}