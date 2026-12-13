using System.Web.Mvc;

namespace Contoso.Models
{
    public class Comment
    {
        public string Title { get; set; }

        [AllowHtml]
        public string Body { get; set; }
    }
}
