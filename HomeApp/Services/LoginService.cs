using HomeApp.Common;
using HomeApp.Models;
using HomeApp.SqlModels;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.IdentityModel.Tokens;
using Org.BouncyCastle.Asn1.Ocsp;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace HomeApp.Services
{
    public class LoginService
    {
        private IConfiguration _configuration;
        private HomeDbContext _context;
        public LoginService(HomeDbContext context, IConfiguration configuration)
        {
            _configuration = configuration;
            _context = context;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="signUpRequest"></param>
        /// <returns>string exists,success,failed</returns>
        public string SignUp(SignUpRequest signUpRequest)
        {
            var user = _context?.Users?.ToList()?.SingleOrDefault(u => u?.Username?.ToLower() == signUpRequest.UserName.ToLower());
            if (user != null) return "exists";
            try
            {
                _context.Users.Add(new User
                {
                    ID = 0,
                    Username = signUpRequest.UserName,
                    Role = "USER",
                    IsReviewed = false,
                    Creation_date = DateTime.Now.ToUniversalTime(),
                    Password = Hash(signUpRequest.Password.Trim()),
                });
                _context.SaveChanges();
                return "success";
            }
            catch (Exception)
            {
                return "failed";
            }

        }

        public User GetUserDetail(Principal? principal)
        {
            var user = _context?.Users?.ToList()?.SingleOrDefault(u => u?.ID == principal?.UserID);


            return new User
            {
                Username = user?.Username,
                Role = user?.Role,
                IsReviewed = user?.IsReviewed ?? false,
                Creation_date = user?.Creation_date??DateTime.MinValue,
                Email = user?.Email??"",
                ID = user?.ID??-1,
            };

        }

        public string Login(LoginRequest request)
        {
            var passwordHashed = Hash(request.Password.Trim());
            var user = _context?.Users?.ToList()?.SingleOrDefault(u => u?.Username?.ToLower() == request.Email.ToLower() && u?.Password?.Trim() == passwordHashed);

            if (user == null) return string.Empty;
            if (!user.IsReviewed) return string.Empty;

            string? pass = _configuration["Auth:HashPass"];
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.ID.ToString()),
                new Claim(ClaimTypes.Name, user.Username??""),
                new Claim(ClaimTypes.Email, user.Email??""),
                new Claim(ClaimTypes.Role,user.Role??""),
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(pass!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddHours(24), signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }



        public string Hash(string password)
        {
            string? pass = _configuration["Auth:HashPass"];
            if (string.IsNullOrEmpty(pass)) throw new InvalidOperationException("The Secret key is empty! Please first set a secret key!");
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(pass));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(hash);
        }


    }
}
