using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Source.Data;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt chung của IRepository, dùng được cho mọi entity.
    /// Các repository riêng (IndustryRepository, ...) kế thừa lớp này
    /// nên không phải viết lại các hàm thêm / sửa / xóa.
    /// </summary>
    public class Repository<T> : IRepository<T> where T : class
    {
        // DbContext dùng để lưu thay đổi xuống DB.
        // protected để các lớp con (IndustryRepository, ...) cũng dùng được.
        protected readonly AppDbContext _context;

        // Bảng tương ứng với entity T (ví dụ T = Industry thì đây là bảng Industries).
        protected readonly DbSet<T> _dbSet;

        // Hàm khởi tạo: AppDbContext được Dependency Injection tự truyền vào.
        public Repository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        // Lấy một bản ghi theo khóa chính.
        public virtual async Task<T?> GetByIdAsync(object id)
        {
            // FindAsync tìm trong bộ nhớ trước; nếu chưa có mới truy vấn DB.
            // Bản ghi trả về được EF theo dõi, nên sửa xong chỉ cần gọi SaveChangesAsync.
            T? entity = await _dbSet.FindAsync(id);
            return entity;
        }

        // Lấy toàn bộ bản ghi của bảng.
        public virtual async Task<List<T>> GetAllAsync()
        {
            // AsNoTracking: chỉ đọc, EF không theo dõi thay đổi nên chạy nhanh hơn.
            // ToListAsync: thực thi truy vấn và đưa kết quả vào một List.
            List<T> entities = await _dbSet.AsNoTracking().ToListAsync();
            return entities;
        }

        // Trả về câu truy vấn chưa chạy để lọc tiếp.
        public IQueryable<T> Query()
        {
            // Truy vấn chỉ thực sự chạy khi gọi ToListAsync, FirstOrDefaultAsync, ...
            return _dbSet.AsQueryable();
        }

        // Đánh dấu một bản ghi mới cần thêm.
        public async Task AddAsync(T entity)
        {
            // Lúc này EF mới ghi nhớ "sẽ INSERT", chưa ghi xuống DB.
            await _dbSet.AddAsync(entity);
        }

        // Đánh dấu một bản ghi cần cập nhật.
        public void Update(T entity)
        {
            // Chỉ cần gọi khi entity KHÔNG được EF theo dõi (ví dụ lấy bằng AsNoTracking).
            // Entity lấy bằng GetByIdAsync đã được theo dõi, sửa thuộc tính rồi SaveChangesAsync là đủ.
            _dbSet.Update(entity);
        }

        // Đánh dấu một bản ghi cần xóa.
        public void Remove(T entity)
        {
            // EF ghi nhớ "sẽ DELETE", chưa ghi xuống DB.
            _dbSet.Remove(entity);
        }

        // Ghi tất cả thay đổi đã đánh dấu xuống DB.
        public async Task<int> SaveChangesAsync()
        {
            // EF sinh các câu INSERT / UPDATE / DELETE và chạy trong cùng một transaction.
            int affectedRows = await _context.SaveChangesAsync();
            return affectedRows;
        }

        // Mở transaction. Mọi repository và UserManager trong cùng request dùng chung AppDbContext
        // nên đều nằm trong transaction này.
        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync();
            return transaction;
        }
    }
}
