using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OPAOWebService.Server.Models.Entities
{
    [Table("AuthTokens")]
    public class Auth
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Users")]
        public int UserId { get; set; }
    }
}
