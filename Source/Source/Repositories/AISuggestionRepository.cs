using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IAISuggestionRepository.
    /// </summary>
    public class AISuggestionRepository : Repository<AISuggestion>, IAISuggestionRepository
    {
        public AISuggestionRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các gợi ý của một sinh viên.
        public async Task<List<AISuggestion>> GetByStudentAsync(Guid studentProfileId, int take)
        {
            IQueryable<AISuggestion> query =
                from suggestion in _dbSet
                where suggestion.StudentProfileId == studentProfileId
                orderby suggestion.CreatedAt descending
                select suggestion;

            List<AISuggestion> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
