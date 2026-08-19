using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Drivephile_API.Common.Data;
namespace Drivephile_API.Modules.Keys
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class KeysController : ControllerBase
    {
        private readonly AppDbContext dbContext;
        public KeysController(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }
    }
}
