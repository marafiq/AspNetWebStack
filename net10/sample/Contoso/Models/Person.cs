using System.ComponentModel.DataAnnotations;

namespace Contoso.Models
{
    public class Person
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(20)]
        public string Name { get; set; }

        [Range(1, 120)]
        public int Age { get; set; }
    }
}
