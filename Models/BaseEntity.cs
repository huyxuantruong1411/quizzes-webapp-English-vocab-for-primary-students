using System;
using System.Linq;

namespace VocabCoursework.Models
{
    // THÊM: Class BaseEntity để TestHistory kế thừa
    public class BaseEntity
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// Base entity interface for soft delete support
    /// </summary>
    public interface ISoftDeletable
    {
        bool IsDeleted { get; set; }
        DateTime? DeletedAt { get; set; }
    }

    /// <summary>
    /// Extension methods for soft delete queries
    /// </summary>
    public static class SoftDeleteQueryExtensions
    {
        public static IQueryable<T> WhereNotDeleted<T>(this IQueryable<T> query)
            where T : ISoftDeletable
        {
            return query.Where(x => !x.IsDeleted);
        }

        public static IQueryable<T> WhereDeleted<T>(this IQueryable<T> query)
            where T : ISoftDeletable
        {
            return query.Where(x => x.IsDeleted);
        }

        public static void SoftDelete<T>(this T entity) where T : ISoftDeletable
        {
            entity.IsDeleted = true;
            entity.DeletedAt = DateTime.UtcNow;
        }

        public static void Restore<T>(this T entity) where T : ISoftDeletable
        {
            entity.IsDeleted = false;
            entity.DeletedAt = null;
        }
    }
}