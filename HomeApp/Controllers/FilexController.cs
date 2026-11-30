using HomeApp.Common;
using HomeApp.Helpers;
using HomeApp.Interfaces;
using HomeApp.SqlModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeApp.Controllers
{
    [ApiController]
    [Route("/.well-knownljl")]
    public class FilexController : Controller
    {
        private HomeDbContext _context;
        public FilexController(HomeDbContext context)
        {
            _context = context;
        }

        [HttpGet("openid-configuration")]
        public void GetProvider() 
        {

        }
    }
}
