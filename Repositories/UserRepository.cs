
using AquaDetect.Interfaces;
using AquaDetect.Data;
using Microsoft.EntityFrameworkCore;

namespace AquaDetect.Repositories
{
    public class UserRepository : Repository<ApplicationUser>, IUserRepository
    {
        private readonly ApplicationDbContext _context;

        public UserRepository(ApplicationDbContext context)
            : base(context)
        {
            _context = context;
        }
    }
}
