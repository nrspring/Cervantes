using System.Collections.Generic;
using System.Threading.Tasks;

namespace Cervantes.Data.Sqlite.Interfaces;

public interface IBaseCacheRepository<T> where T : class, ITimestamp
{
    void ClearCache();
    Task<List<T>> GetAllItems();
    Task InsertOrUpdate(T item, bool clearCache = true);
    Task InsertOrUpdate(List<T> items, bool clearCache = true);
    Task<T?> GetItem(int id);
    Task InsertBulk(List<T> items, bool clearCache = true);
    Task DeleteItems(List<T> items, bool clearCache = true);
    Task DeleteById(int id);
    Task DeleteByIds(List<int> ids);
}
