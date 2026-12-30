using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HomeApp.SqlModels
{
    [Table("user")]
    public class User
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public long ID { get; set; }
        [Column("username")]

        public string? Username { get; set; } = "";
        [Column("role")]

        public string? Role { get; set; } = "";
        [Column("password")]

        public string? Password { get; set; } = "";
        [Column("file_root_location")]

        public string? FileRootLocation { get; set; } = "";
        [Column("current_file_system_location")]

        public string? CurrentFileSystemLocation { get; set; } = "";

        [Column("creation_date")]

        public DateTime Creation_date { get; set; }
        [Column("is_reviewed")]

        public bool IsReviewed { get; set; }
        [Column("email")]
        public string? Email { get;  set; }


        public List<Article> Articles { get; set; } = [];
        public List<Album> Albums { get; set; } = [];
        public List<DbFile> DbFiles { get; set; } = [];
        public List<UserSharing> UserSharings { get; set; } = [];
    }
}
