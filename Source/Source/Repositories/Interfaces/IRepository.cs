using Microsoft.EntityFrameworkCore.Storage;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Interface chung cho mọi repository.
    /// T là kiểu entity (Industry, Skill, Company, ...).
    /// Chỉ khai báo các thao tác cơ bản: lấy, thêm, sửa, xóa, lưu.
    /// </summary>
    public interface IRepository<T> where T : class
    {
        // Lấy một bản ghi theo khóa chính. Trả về null nếu không tìm thấy.
        // Kiểu object vì có bảng dùng khóa Guid, có bảng dùng khóa int (Province, Ward).
        Task<T?> GetByIdAsync(object id);

        // Lấy toàn bộ bản ghi của bảng (chỉ để đọc, không theo dõi thay đổi).
        Task<List<T>> GetAllAsync();

        // Trả về câu truy vấn chưa chạy, để repository con viết thêm điều kiện lọc.
        IQueryable<T> Query();

        // Đánh dấu một bản ghi mới cần thêm. Chưa ghi xuống DB cho đến khi gọi SaveChangesAsync.
        Task AddAsync(T entity);

        // Đánh dấu một bản ghi cần cập nhật. Chưa ghi xuống DB cho đến khi gọi SaveChangesAsync.
        void Update(T entity);

        // Đánh dấu một bản ghi cần xóa. Chưa ghi xuống DB cho đến khi gọi SaveChangesAsync.
        void Remove(T entity);

        // Ghi tất cả thay đổi đã đánh dấu xuống DB. Trả về số dòng bị ảnh hưởng.
        Task<int> SaveChangesAsync();

        // Mở transaction trên DbContext dùng chung của request.
        // Dùng khi một nghiệp vụ gọi SaveChangesAsync nhiều lần (nhiều service, UserManager...)
        // mà vẫn cần "tất cả hoặc không gì cả". Phải CommitAsync; dispose mà chưa Commit thì tự Rollback.
        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}
