using HomeApp.Common;
using HomeApp.Helpers;
using HomeApp.Interfaces;
using HomeApp.Models;
using HomeApp.SqlModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Asn1.Mozilla;

namespace HomeApp.Controllers
{
    [ApiController]
    [Route("/filesystems")]
    public class FileSystemController : Controller
    {
        private HomeDbContext _context;
        private IConfiguration _configuration;


        public FileSystemController(HomeDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet("GetFiles")]
        public List<FsFile> GetFiles()
        {
            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return new List<FsFile>() { new FsFile { Name = "UNAUTHORIZED" } };
            CreateRootDirIfNotExist(principal);

            var currentLocation = GetCurrentPath(principal);

            if (!Directory.Exists(currentLocation)) return new List<FsFile>() { new FsFile { Name = "UNAUTHORIZED" } };

            try
            {
                return Directory.GetFiles(currentLocation).Select(f => 
                {
                    FileInfo fileInfo = new FileInfo(f);
                    return new FsFile
                    {
                        Name = Path.GetFileName(f),
                        Extension = fileInfo.Extension,
                        Creationtime = fileInfo.CreationTime,
                        LastWriteTime = fileInfo.LastWriteTime

                    };
                }).ToList();
            }
            catch
            {

                return new List<FsFile>() { new FsFile { Name = "UNAUTHORIZED" } };
            }
        }



        [HttpGet("GetDirs")]
        public List<FsDirectory> GetDirs()
        {
            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return new List<FsDirectory>();
            CreateRootDirIfNotExist(principal);
            var currentPath = GetCurrentPath(principal);
            
            return Directory.GetDirectories(currentPath).Select(d => 
            {
                DirectoryInfo info = new DirectoryInfo(d);
                return new FsDirectory 
                {
                    Name = Path.GetFileName(d),
                    Creationtime = info.CreationTime,
                    
                };
            } ).ToList();
        }
        [HttpPut("SetCurrentDir")]
        public string SetDir([FromBody] string dir)
        {
            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return "UNAUTHORIZED";
            CreateRootDirIfNotExist(principal);
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";
            return SetNewLocation(principal, user?.CurrentFileSystemLocation??"",dir);

        }
        [HttpPut("GoDirectoryBack")]
        public string GoBack()
        {
            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return "UNAUTHORIZED";
            CreateRootDirIfNotExist(principal);
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";

            string[] dirs = user?.CurrentFileSystemLocation?.Split(Path.DirectorySeparatorChar,StringSplitOptions.RemoveEmptyEntries) ?? new string[] { };
            string prevDir = "";

            for (int i = 0; i < dirs.Length-1; i++)
            {
                prevDir += dirs[i] + Path.DirectorySeparatorChar;
            }


            return SetNewLocation(principal, "",prevDir);

        }
        [HttpPut("Home")]
        public string GoHome()
        {
            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return "UNAUTHORIZED";
            CreateRootDirIfNotExist(principal);
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";
            try
            {
                user.CurrentFileSystemLocation = "";
                _context.SaveChanges();
            }
            catch
            {

            }
            return Path.Combine(GetUserRootPath(principal), user?.CurrentFileSystemLocation ?? "");

        }



        [RequestSizeLimit(500 * 1024 * 1024)]
        [Authorize]

        [HttpPost("upload")]
        public async Task<bool> UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            var principal = ControllerHelper.GetTokenFromRequest(Request);
            if (principal?.UserID == 0) return false;
            CreateRootDirIfNotExist(principal);
            var user = GetUser(principal);
            if (user == null) return false;
            var currentPath = GetCurrentPath(principal);
            if (currentPath?.Contains("UNAUTHORIZED")??true) return false;
            string path = Path.Combine(currentPath, file.FileName);
            using (var stream = new FileStream(path, FileMode.Create))
            {
                await file.CopyToAsync(stream);// original file size!
                stream.Close();
            }
            return true;
        }
        [HttpDelete("deletefiles")]
        public async Task<bool> DeleteFile(List<FsFile> files) 
        {
            return false;
        }

        private User? GetUser(Principal principal)
        {
            var user = _context.Users.SingleOrDefault(u => u.ID == principal.UserID);

            return user;
        }
        private string GetUserRootPath(Principal principal)
        {
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";
            var rootLocation = _configuration.GetValue<string>("Paths:UserFilesPath");
            if (rootLocation == null || user.FileRootLocation == null) return string.Empty;

            return Path.Combine(rootLocation, user.FileRootLocation);
        }

        private string SetNewLocation(Principal principal,string currentLocation, string newLocation)
        {
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";

            string newLocationToStore = Path.Combine(GetUserRootPath(principal),  currentLocation??"", newLocation);

            if (!IsWithinUserFileSpace(principal, newLocationToStore)) return "UNAUTHORIZED";
            if (!Directory.Exists(newLocationToStore)) return "UNAUTHORIZED";
            user.CurrentFileSystemLocation = Path.Combine(currentLocation ?? "", newLocation); 

            _context.SaveChanges();

            return newLocation;
        }

        private string GetCurrentPath(Principal principal)
        {
            var user = GetUser(principal);
            if (user == null) return "UNAUTHORIZED";
            return Path.Combine(GetUserRootPath(principal), user?.CurrentFileSystemLocation ?? "");
        }

        private bool IsWithinUserFileSpace(Principal principal, string path)
        {
            string userPath = GetUserRootPath(principal);

            if (path.StartsWith(userPath)) return true;
            return false;
        }

        private void CreateRootDirIfNotExist(Principal? principal)
        {

            try
            {
                if (!Directory.Exists(GetUserRootPath(principal)))
                {
                    Directory.CreateDirectory(GetUserRootPath(principal));
                }
            }
            catch
            {

            }
        }

        public class FsDirectory() 
        {
            public string Name { get; set; } = "";

            public DateTime Creationtime { get; set; } = DateTime.MinValue;

            
        }
        public class FsFile() 
        {
            public string Name { get; set; } = "";
            public DateTime Creationtime { get; set; } = DateTime.MinValue;
            public DateTime LastWriteTime { get; set; } = DateTime.MinValue;
            public string Extension { get; set; } = "";

            
        }

    }




}
