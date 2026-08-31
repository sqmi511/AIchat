using System.ComponentModel.DataAnnotations;
using System.Web;

namespace AIchat.ViewModels
{
    public class ReplyTicketViewModel
    {
        [Required]
        public int TicketId { get; set; }

        [Required(ErrorMessage = "Reply message is required")]
        public string Content { get; set; }

        // Optional file attachment
        public HttpPostedFileBase AttachedFile { get; set; }
    }
}