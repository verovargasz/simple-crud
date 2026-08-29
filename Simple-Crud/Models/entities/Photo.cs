using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models.entities;

[Table("Photos")]
public class Photo
{
    public int Id { get; set; }
    public string Url { get; set; } // Path or storage URL of the image
    
    // Foreign key and navigation property back to parent
    public int ProductID { get; set; }
    public Product Product { get; set; }
}
